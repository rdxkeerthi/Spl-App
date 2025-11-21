/**
 * @file test_socket_binding.cpp
 * @brief Test program for socket binding to specific adapter
 * 
 * Usage: test_socket_binding.exe <adapter_ip>
 * Example: test_socket_binding.exe 192.168.1.100
 */

#include "../src/AdapterManager.h"
#include "../src/SocketBinder.h"
#include <iostream>

int main(int argc, char* argv[]) {
    if (argc < 2) {
        std::cerr << "Usage: " << argv[0] << " <adapter_ip>" << std::endl;
        std::cerr << "Example: " << argv[0] << " 192.168.1.100" << std::endl;
        return 1;
    }
    
    std::string adapterIp = argv[1];
    
    std::cout << "=== Socket Binding Test ===" << std::endl;
    std::cout << "Adapter IP: " << adapterIp << std::endl << std::endl;
    
    // Initialize Winsock
    auto initResult = SocketBinder::InitializeWinsock();
    if (!initResult.IsSuccess()) {
        std::cerr << "Failed to initialize Winsock: " << initResult.message << std::endl;
        return 1;
    }
    
    // Find adapter by IP
    AdapterManager manager;
    auto enumResult = manager.EnumerateAdapters();
    
    if (!enumResult.IsSuccess()) {
        std::cerr << "Failed to enumerate adapters: " << enumResult.message << std::endl;
        SocketBinder::CleanupWinsock();
        return 1;
    }
    
    AdapterInfo selectedAdapter;
    bool found = false;
    
    for (const auto& adapter : enumResult.value) {
        if (adapter.ipv4Address == adapterIp) {
            selectedAdapter = adapter;
            found = true;
            break;
        }
    }
    
    if (!found) {
        std::cerr << "Adapter with IP " << adapterIp << " not found" << std::endl;
        SocketBinder::CleanupWinsock();
        return 1;
    }
    
    std::cout << "Found adapter: " << Utils::WideToUtf8(selectedAdapter.friendlyName) << std::endl;
    std::cout << "Creating bound socket..." << std::endl;
    
    // Create bound socket
    SOCKET sock = SocketBinder::CreateBoundSocket(selectedAdapter, SOCK_STREAM, IPPROTO_TCP);
    
    if (sock == INVALID_SOCKET) {
        std::cerr << "Failed to create bound socket" << std::endl;
        SocketBinder::CleanupWinsock();
        return 1;
    }
    
    std::cout << "Socket created and bound successfully!" << std::endl;
    
    // Try to connect to a test server (Google DNS)
    std::cout << "Testing connection to 8.8.8.8:53..." << std::endl;
    
    sockaddr_in serverAddr = {};
    serverAddr.sin_family = AF_INET;
    serverAddr.sin_port = htons(53);
    inet_pton(AF_INET, "8.8.8.8", &serverAddr.sin_addr);
    
    if (connect(sock, (sockaddr*)&serverAddr, sizeof(serverAddr)) == 0) {
        std::cout << "Connection successful!" << std::endl;
        
        // Get local address to verify binding
        sockaddr_in localAddr = {};
        int addrLen = sizeof(localAddr);
        getsockname(sock, (sockaddr*)&localAddr, &addrLen);
        
        char localIp[INET_ADDRSTRLEN];
        inet_ntop(AF_INET, &localAddr.sin_addr, localIp, sizeof(localIp));
        
        std::cout << "Local IP used: " << localIp << std::endl;
        
        if (std::string(localIp) == adapterIp) {
            std::cout << "✓ Verified: Socket is bound to correct adapter!" << std::endl;
        } else {
            std::cout << "✗ Warning: Socket bound to different IP" << std::endl;
        }
    } else {
        std::cerr << "Connection failed: " << WSAGetLastError() << std::endl;
    }
    
    closesocket(sock);
    SocketBinder::CleanupWinsock();
    
    std::cout << std::endl << "Test completed!" << std::endl;
    return 0;
}
