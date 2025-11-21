#include "SocketBinder.h"

bool SocketBinder::s_winsockInitialized = false;

SOCKET SocketBinder::CreateBoundSocket(
    const AdapterInfo& adapterInfo,
    int socketType,
    int protocol) {
    
    if (!s_winsockInitialized) {
        Utils::Log(Utils::LogLevel::Error, "Winsock not initialized");
        return INVALID_SOCKET;
    }
    
    Utils::Log(Utils::LogLevel::Debug, 
        "Creating bound socket for adapter: " + Utils::WideToUtf8(adapterInfo.friendlyName));
    
    // Create socket
    SOCKET sock = socket(AF_INET, socketType, protocol);
    if (sock == INVALID_SOCKET) {
        Utils::Log(Utils::LogLevel::Error, 
            "Failed to create socket: " + std::to_string(WSAGetLastError()));
        return INVALID_SOCKET;
    }
    
    // Bind to adapter's local IP
    sockaddr_in localAddr = {};
    localAddr.sin_family = AF_INET;
    localAddr.sin_port = 0; // Let system choose port
    
    if (inet_pton(AF_INET, adapterInfo.ipv4Address.c_str(), &localAddr.sin_addr) != 1) {
        Utils::Log(Utils::LogLevel::Error, "Invalid IP address format");
        closesocket(sock);
        return INVALID_SOCKET;
    }
    
    if (bind(sock, (sockaddr*)&localAddr, sizeof(localAddr)) == SOCKET_ERROR) {
        Utils::Log(Utils::LogLevel::Error, 
            "Failed to bind socket: " + std::to_string(WSAGetLastError()));
        closesocket(sock);
        return INVALID_SOCKET;
    }
    
    Utils::Log(Utils::LogLevel::Debug, 
        "Socket bound to " + adapterInfo.ipv4Address);
    
    return sock;
}

Result<void> SocketBinder::BindSocketToAdapter(SOCKET sock, const AdapterInfo& adapterInfo) {
    if (sock == INVALID_SOCKET) {
        return Result<void>{
            ErrorCode::InvalidParameter,
            "Invalid socket"
        };
    }
    
    Utils::Log(Utils::LogLevel::Debug, 
        "Binding socket to adapter using IP_UNICAST_IF");
    
    // Use IP_UNICAST_IF to set outgoing interface
    DWORD ifIndex = adapterInfo.adapterIndex;
    if (setsockopt(sock, IPPROTO_IP, IP_UNICAST_IF, 
                   (char*)&ifIndex, sizeof(ifIndex)) == SOCKET_ERROR) {
        std::string errorMsg = "Failed to set IP_UNICAST_IF: " + 
                              std::to_string(WSAGetLastError());
        Utils::Log(Utils::LogLevel::Error, errorMsg);
        return Result<void>{ErrorCode::BindFailed, errorMsg};
    }
    
    Utils::Log(Utils::LogLevel::Debug, "Socket bound to interface index " + 
        std::to_string(ifIndex));
    
    return Result<void>{ErrorCode::Success, "Socket bound to adapter"};
}

SOCKET SocketBinder::ConnectThroughAdapter(
    const AdapterInfo& adapterInfo,
    const std::string& remoteHost,
    int remotePort) {
    
    Utils::Log(Utils::LogLevel::Info, 
        "Connecting to " + remoteHost + ":" + std::to_string(remotePort) + 
        " through " + Utils::WideToUtf8(adapterInfo.friendlyName));
    
    // Create bound socket
    SOCKET sock = CreateBoundSocket(adapterInfo, SOCK_STREAM, IPPROTO_TCP);
    if (sock == INVALID_SOCKET) {
        return INVALID_SOCKET;
    }
    
    // Resolve hostname
    addrinfo hints = {};
    hints.ai_family = AF_INET;
    hints.ai_socktype = SOCK_STREAM;
    hints.ai_protocol = IPPROTO_TCP;
    
    addrinfo* result = nullptr;
    int ret = getaddrinfo(remoteHost.c_str(), std::to_string(remotePort).c_str(), 
                         &hints, &result);
    
    if (ret != 0) {
        Utils::Log(Utils::LogLevel::Error, 
            "Failed to resolve hostname: " + std::string(gai_strerror(ret)));
        closesocket(sock);
        return INVALID_SOCKET;
    }
    
    // Try to connect
    bool connected = false;
    for (addrinfo* ptr = result; ptr != nullptr; ptr = ptr->ai_next) {
        if (connect(sock, ptr->ai_addr, (int)ptr->ai_addrlen) == 0) {
            connected = true;
            Utils::Log(Utils::LogLevel::Info, "Connected successfully");
            break;
        }
    }
    
    freeaddrinfo(result);
    
    if (!connected) {
        Utils::Log(Utils::LogLevel::Error, 
            "Failed to connect: " + std::to_string(WSAGetLastError()));
        closesocket(sock);
        return INVALID_SOCKET;
    }
    
    return sock;
}

Result<void> SocketBinder::InitializeWinsock() {
    if (s_winsockInitialized) {
        return Result<void>{ErrorCode::Success, "Winsock already initialized"};
    }
    
    Utils::Log(Utils::LogLevel::Info, "Initializing Winsock");
    
    WSADATA wsaData;
    int result = WSAStartup(MAKEWORD(2, 2), &wsaData);
    
    if (result != 0) {
        std::string errorMsg = "WSAStartup failed: " + std::to_string(result);
        Utils::Log(Utils::LogLevel::Error, errorMsg);
        return Result<void>{ErrorCode::UnknownError, errorMsg};
    }
    
    s_winsockInitialized = true;
    Utils::Log(Utils::LogLevel::Info, "Winsock initialized successfully");
    
    return Result<void>{ErrorCode::Success, "Winsock initialized"};
}

void SocketBinder::CleanupWinsock() {
    if (s_winsockInitialized) {
        Utils::Log(Utils::LogLevel::Info, "Cleaning up Winsock");
        WSACleanup();
        s_winsockInitialized = false;
    }
}
