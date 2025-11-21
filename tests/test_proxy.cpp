/**
 * @file test_proxy.cpp
 * @brief Test program for local proxy server
 * 
 * Usage: test_proxy.exe <adapter_ip>
 * Example: test_proxy.exe 192.168.1.100
 */

#include "../src/AdapterManager.h"
#include "../src/SocketBinder.h"
#include "../src/ProxyServer.h"
#include <iostream>
#include <thread>
#include <chrono>

int main(int argc, char* argv[]) {
    if (argc < 2) {
        std::cerr << "Usage: " << argv[0] << " <adapter_ip>" << std::endl;
        std::cerr << "Example: " << argv[0] << " 192.168.1.100" << std::endl;
        return 1;
    }
    
    std::string adapterIp = argv[1];
    
    std::cout << "=== Proxy Server Test ===" << std::endl;
    std::cout << "Adapter IP: " << adapterIp << std::endl << std::endl;
    
    // Initialize
    auto initResult = SocketBinder::InitializeWinsock();
    if (!initResult.IsSuccess()) {
        std::cerr << "Failed to initialize Winsock: " << initResult.message << std::endl;
        return 1;
    }
    
    // Find adapter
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
    std::cout << "Starting proxy server..." << std::endl;
    
    // Create and start proxy
    ProxyServer proxy(selectedAdapter, 8888);
    auto startResult = proxy.Start();
    
    if (!startResult.IsSuccess()) {
        std::cerr << "Failed to start proxy: " << startResult.message << std::endl;
        SocketBinder::CleanupWinsock();
        return 1;
    }
    
    std::cout << "✓ Proxy server started on " << proxy.GetProxyUrl() << std::endl;
    std::cout << std::endl;
    
    std::cout << "Proxy is running. You can now:" << std::endl;
    std::cout << "1. Configure your browser to use proxy: 127.0.0.1:8888" << std::endl;
    std::cout << "2. Visit https://api.ipify.org to see your public IP" << std::endl;
    std::cout << "3. Verify it matches your adapter's external IP" << std::endl;
    std::cout << std::endl;
    
    std::cout << "Press Enter to view statistics, or Ctrl+C to exit..." << std::endl;
    std::cin.get();
    
    // Display statistics
    auto stats = proxy.GetStatistics();
    std::cout << std::endl << "=== Proxy Statistics ===" << std::endl;
    std::cout << "Total Connections: " << stats.totalConnections << std::endl;
    std::cout << "Active Connections: " << stats.activeConnections << std::endl;
    std::cout << "Bytes Received: " << stats.bytesReceived << std::endl;
    std::cout << "Bytes Sent: " << stats.bytesSent << std::endl;
    std::cout << "Errors: " << stats.errors << std::endl;
    
    std::cout << std::endl << "Stopping proxy..." << std::endl;
    proxy.Stop();
    
    SocketBinder::CleanupWinsock();
    
    std::cout << "Test completed!" << std::endl;
    return 0;
}
