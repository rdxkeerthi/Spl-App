#include "ProxyServer.h"
#include "SocketBinder.h"
#include <sstream>

ProxyServer::ProxyServer(const AdapterInfo& adapterInfo, int port)
    : m_adapterInfo(adapterInfo)
    , m_port(port)
    , m_listenSocket(INVALID_SOCKET)
    , m_running(false)
    , m_stats{} {
    
    Utils::Log(Utils::LogLevel::Info, 
        "ProxyServer created for adapter: " + Utils::WideToUtf8(adapterInfo.friendlyName) +
        " on port " + std::to_string(port));
}

ProxyServer::~ProxyServer() {
    Stop();
}

Result<void> ProxyServer::Start() {
    if (m_running) {
        return Result<void>{ErrorCode::Success, "Proxy already running"};
    }
    
    Utils::Log(Utils::LogLevel::Info, "Starting proxy server on port " + std::to_string(m_port));
    
    // Create listen socket
    m_listenSocket = socket(AF_INET, SOCK_STREAM, IPPROTO_TCP);
    if (m_listenSocket == INVALID_SOCKET) {
        std::string errorMsg = "Failed to create listen socket: " + std::to_string(WSAGetLastError());
        Utils::Log(Utils::LogLevel::Error, errorMsg);
        return Result<void>{ErrorCode::ProxyStartFailed, errorMsg};
    }
    
    // Set socket options
    int reuseAddr = 1;
    setsockopt(m_listenSocket, SOL_SOCKET, SO_REUSEADDR, (char*)&reuseAddr, sizeof(reuseAddr));
    
    // Bind to localhost
    sockaddr_in serverAddr = {};
    serverAddr.sin_family = AF_INET;
    serverAddr.sin_addr.s_addr = htonl(INADDR_LOOPBACK);  // 127.0.0.1
    serverAddr.sin_port = htons(m_port);
    
    if (bind(m_listenSocket, (sockaddr*)&serverAddr, sizeof(serverAddr)) == SOCKET_ERROR) {
        std::string errorMsg = "Failed to bind to port " + std::to_string(m_port) + 
                              ": " + std::to_string(WSAGetLastError());
        Utils::Log(Utils::LogLevel::Error, errorMsg);
        closesocket(m_listenSocket);
        m_listenSocket = INVALID_SOCKET;
        return Result<void>{ErrorCode::ProxyStartFailed, errorMsg};
    }
    
    // Listen
    if (listen(m_listenSocket, SOMAXCONN) == SOCKET_ERROR) {
        std::string errorMsg = "Failed to listen: " + std::to_string(WSAGetLastError());
        Utils::Log(Utils::LogLevel::Error, errorMsg);
        closesocket(m_listenSocket);
        m_listenSocket = INVALID_SOCKET;
        return Result<void>{ErrorCode::ProxyStartFailed, errorMsg};
    }
    
    // Start accept thread
    m_running = true;
    m_acceptThread = std::thread(&ProxyServer::AcceptLoop, this);
    
    Utils::Log(Utils::LogLevel::Info, "Proxy server started successfully");
    return Result<void>{ErrorCode::Success, "Proxy server started"};
}

void ProxyServer::Stop() {
    if (!m_running) {
        return;
    }
    
    Utils::Log(Utils::LogLevel::Info, "Stopping proxy server");
    
    m_running = false;
    
    // Close listen socket to unblock accept()
    if (m_listenSocket != INVALID_SOCKET) {
        closesocket(m_listenSocket);
        m_listenSocket = INVALID_SOCKET;
    }
    
    // Wait for accept thread
    if (m_acceptThread.joinable()) {
        m_acceptThread.join();
    }
    
    Utils::Log(Utils::LogLevel::Info, "Proxy server stopped");
}

std::string ProxyServer::GetProxyUrl() const {
    return "http://127.0.0.1:" + std::to_string(m_port);
}

ProxyServer::Statistics ProxyServer::GetStatistics() const {
    std::lock_guard<std::mutex> lock(m_statsMutex);
    return m_stats;
}

void ProxyServer::AcceptLoop() {
    Utils::Log(Utils::LogLevel::Debug, "Accept loop started");
    
    while (m_running) {
        sockaddr_in clientAddr = {};
        int clientAddrLen = sizeof(clientAddr);
        
        SOCKET clientSocket = accept(m_listenSocket, (sockaddr*)&clientAddr, &clientAddrLen);
        
        if (clientSocket == INVALID_SOCKET) {
            if (m_running) {
                Utils::Log(Utils::LogLevel::Warning, 
                    "Accept failed: " + std::to_string(WSAGetLastError()));
            }
            continue;
        }
        
        // Update statistics
        {
            std::lock_guard<std::mutex> lock(m_statsMutex);
            m_stats.totalConnections++;
            m_stats.activeConnections++;
        }
        
        // Handle client in separate thread
        std::thread([this, clientSocket]() {
            HandleClient(clientSocket);
            
            // Update statistics
            std::lock_guard<std::mutex> lock(m_statsMutex);
            m_stats.activeConnections--;
        }).detach();
    }
    
    Utils::Log(Utils::LogLevel::Debug, "Accept loop ended");
}

void ProxyServer::HandleClient(SOCKET clientSocket) {
    // Read initial request
    char buffer[Constants::BUFFER_SIZE];
    int bytesRead = recv(clientSocket, buffer, sizeof(buffer) - 1, 0);
    
    if (bytesRead <= 0) {
        closesocket(clientSocket);
        return;
    }
    
    buffer[bytesRead] = '\0';
    std::string request(buffer, bytesRead);
    
    Utils::Log(Utils::LogLevel::Debug, "Received request: " + request.substr(0, 100));
    
    // Check if CONNECT method (HTTPS tunneling)
    if (request.substr(0, 7) == "CONNECT") {
        HandleConnect(clientSocket, request);
    } else {
        HandleHttp(clientSocket, request);
    }
    
    closesocket(clientSocket);
}

bool ProxyServer::HandleConnect(SOCKET clientSocket, const std::string& request) {
    // Parse CONNECT request
    auto [host, port] = ParseRequest(request);
    
    if (host.empty()) {
        Utils::Log(Utils::LogLevel::Error, "Failed to parse CONNECT request");
        std::lock_guard<std::mutex> lock(m_statsMutex);
        m_stats.errors++;
        return false;
    }
    
    Utils::Log(Utils::LogLevel::Debug, 
        "CONNECT to " + host + ":" + std::to_string(port));
    
    // Create socket bound to adapter and connect to destination
    SOCKET remoteSocket = SocketBinder::ConnectThroughAdapter(m_adapterInfo, host, port);
    
    if (remoteSocket == INVALID_SOCKET) {
        Utils::Log(Utils::LogLevel::Error, "Failed to connect to " + host);
        const char* errorResponse = "HTTP/1.1 502 Bad Gateway\r\n\r\n";
        send(clientSocket, errorResponse, (int)strlen(errorResponse), 0);
        std::lock_guard<std::mutex> lock(m_statsMutex);
        m_stats.errors++;
        return false;
    }
    
    // Send success response
    const char* successResponse = "HTTP/1.1 200 Connection Established\r\n\r\n";
    send(clientSocket, successResponse, (int)strlen(successResponse), 0);
    
    // Relay data bidirectionally
    RelayData(clientSocket, remoteSocket);
    
    closesocket(remoteSocket);
    return true;
}

bool ProxyServer::HandleHttp(SOCKET clientSocket, const std::string& request) {
    // Parse HTTP request
    auto [host, port] = ParseRequest(request);
    
    if (host.empty()) {
        Utils::Log(Utils::LogLevel::Error, "Failed to parse HTTP request");
        std::lock_guard<std::mutex> lock(m_statsMutex);
        m_stats.errors++;
        return false;
    }
    
    Utils::Log(Utils::LogLevel::Debug, 
        "HTTP request to " + host + ":" + std::to_string(port));
    
    // Create socket bound to adapter and connect to destination
    SOCKET remoteSocket = SocketBinder::ConnectThroughAdapter(m_adapterInfo, host, port);
    
    if (remoteSocket == INVALID_SOCKET) {
        Utils::Log(Utils::LogLevel::Error, "Failed to connect to " + host);
        const char* errorResponse = "HTTP/1.1 502 Bad Gateway\r\n\r\n";
        send(clientSocket, errorResponse, (int)strlen(errorResponse), 0);
        std::lock_guard<std::mutex> lock(m_statsMutex);
        m_stats.errors++;
        return false;
    }
    
    // Forward request to remote server
    send(remoteSocket, request.c_str(), (int)request.length(), 0);
    
    // Relay response back to client
    RelayData(remoteSocket, clientSocket);
    
    closesocket(remoteSocket);
    return true;
}

std::pair<std::string, int> ProxyServer::ParseRequest(const std::string& request) {
    std::istringstream iss(request);
    std::string method, url, version;
    iss >> method >> url >> version;
    
    std::string host;
    int port = 80;
    
    if (method == "CONNECT") {
        // CONNECT format: "CONNECT host:port HTTP/1.1"
        size_t colonPos = url.find(':');
        if (colonPos != std::string::npos) {
            host = url.substr(0, colonPos);
            port = std::stoi(url.substr(colonPos + 1));
        } else {
            host = url;
            port = 443;  // Default HTTPS port
        }
    } else {
        // Regular HTTP request - parse Host header
        size_t hostPos = request.find("Host: ");
        if (hostPos != std::string::npos) {
            size_t hostStart = hostPos + 6;
            size_t hostEnd = request.find("\r\n", hostStart);
            std::string hostHeader = request.substr(hostStart, hostEnd - hostStart);
            
            size_t colonPos = hostHeader.find(':');
            if (colonPos != std::string::npos) {
                host = hostHeader.substr(0, colonPos);
                port = std::stoi(hostHeader.substr(colonPos + 1));
            } else {
                host = hostHeader;
                port = 80;
            }
        }
    }
    
    return {host, port};
}

void ProxyServer::RelayData(SOCKET sock1, SOCKET sock2) {
    // Set non-blocking mode
    u_long mode = 1;
    ioctlsocket(sock1, FIONBIO, &mode);
    ioctlsocket(sock2, FIONBIO, &mode);
    
    fd_set readSet;
    char buffer[Constants::BUFFER_SIZE];
    
    while (m_running) {
        FD_ZERO(&readSet);
        FD_SET(sock1, &readSet);
        FD_SET(sock2, &readSet);
        
        timeval timeout = {1, 0};  // 1 second timeout
        int selectResult = select(0, &readSet, nullptr, nullptr, &timeout);
        
        if (selectResult <= 0) {
            continue;
        }
        
        // Data from sock1 to sock2
        if (FD_ISSET(sock1, &readSet)) {
            int bytesRead = recv(sock1, buffer, sizeof(buffer), 0);
            if (bytesRead <= 0) {
                break;
            }
            
            int bytesSent = send(sock2, buffer, bytesRead, 0);
            if (bytesSent <= 0) {
                break;
            }
            
            std::lock_guard<std::mutex> lock(m_statsMutex);
            m_stats.bytesReceived += bytesRead;
            m_stats.bytesSent += bytesSent;
        }
        
        // Data from sock2 to sock1
        if (FD_ISSET(sock2, &readSet)) {
            int bytesRead = recv(sock2, buffer, sizeof(buffer), 0);
            if (bytesRead <= 0) {
                break;
            }
            
            int bytesSent = send(sock1, buffer, bytesRead, 0);
            if (bytesSent <= 0) {
                break;
            }
            
            std::lock_guard<std::mutex> lock(m_statsMutex);
            m_stats.bytesReceived += bytesRead;
            m_stats.bytesSent += bytesSent;
        }
    }
}
