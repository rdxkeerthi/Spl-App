#pragma once

#include "Common.h"
#include "AdapterManager.h"

/**
 * @brief Local HTTP/HTTPS proxy server that binds outgoing connections to a specific adapter
 * 
 * This proxy is used to route WebView2 traffic through the selected adapter.
 * It listens on localhost and forwards all requests through sockets bound to the adapter.
 */
class ProxyServer {
public:
    /**
     * @brief Constructor
     * @param adapterInfo Adapter to bind all outgoing connections to
     * @param port Port to listen on (default: 8888)
     */
    explicit ProxyServer(const AdapterInfo& adapterInfo, int port = Constants::DEFAULT_PROXY_PORT);
    ~ProxyServer();

    /**
     * @brief Start the proxy server
     * @return Result indicating success or failure
     */
    Result<void> Start();

    /**
     * @brief Stop the proxy server
     */
    void Stop();

    /**
     * @brief Check if proxy is running
     * @return True if running
     */
    bool IsRunning() const { return m_running; }

    /**
     * @brief Get proxy URL for configuration
     * @return Proxy URL (e.g., "http://127.0.0.1:8888")
     */
    std::string GetProxyUrl() const;

    /**
     * @brief Get statistics
     */
    struct Statistics {
        uint64_t totalConnections;
        uint64_t activeConnections;
        uint64_t bytesReceived;
        uint64_t bytesSent;
        uint64_t errors;
    };
    
    Statistics GetStatistics() const;

private:
    /**
     * @brief Accept loop (runs in separate thread)
     */
    void AcceptLoop();

    /**
     * @brief Handle a client connection
     * @param clientSocket Client socket
     */
    void HandleClient(SOCKET clientSocket);

    /**
     * @brief Handle HTTP CONNECT method (for HTTPS tunneling)
     * @param clientSocket Client socket
     * @param request HTTP request
     * @return True if handled successfully
     */
    bool HandleConnect(SOCKET clientSocket, const std::string& request);

    /**
     * @brief Handle regular HTTP request
     * @param clientSocket Client socket
     * @param request HTTP request
     * @return True if handled successfully
     */
    bool HandleHttp(SOCKET clientSocket, const std::string& request);

    /**
     * @brief Parse HTTP request to extract host and port
     * @param request HTTP request
     * @return Pair of host and port
     */
    std::pair<std::string, int> ParseRequest(const std::string& request);

    /**
     * @brief Relay data between two sockets
     * @param sock1 First socket
     * @param sock2 Second socket
     */
    void RelayData(SOCKET sock1, SOCKET sock2);

    AdapterInfo m_adapterInfo;
    int m_port;
    SOCKET m_listenSocket;
    std::atomic<bool> m_running;
    std::thread m_acceptThread;
    
    // Statistics
    mutable std::mutex m_statsMutex;
    Statistics m_stats;
};
