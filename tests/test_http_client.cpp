/**
 * @file test_http_client.cpp
 * @brief Test program for HTTP client with interface binding
 * 
 * Usage: test_http_client.exe <adapter_ip>
 * Example: test_http_client.exe 192.168.1.100
 */

#include "../src/AdapterManager.h"
#include "../src/HttpClient.h"
#include <iostream>

int main(int argc, char* argv[]) {
    if (argc < 2) {
        std::cerr << "Usage: " << argv[0] << " <adapter_ip>" << std::endl;
        std::cerr << "Example: " << argv[0] << " 192.168.1.100" << std::endl;
        return 1;
    }
    
    std::string adapterIp = argv[1];
    
    std::cout << "=== HTTP Client Test ===" << std::endl;
    std::cout << "Adapter IP: " << adapterIp << std::endl << std::endl;
    
    // Initialize
    WSADATA wsaData;
    WSAStartup(MAKEWORD(2, 2), &wsaData);
    
    auto curlResult = HttpClient::InitializeCurl();
    if (!curlResult.IsSuccess()) {
        std::cerr << "Failed to initialize libcurl: " << curlResult.message << std::endl;
        WSACleanup();
        return 1;
    }
    
    // Find adapter
    AdapterManager manager;
    auto enumResult = manager.EnumerateAdapters();
    
    if (!enumResult.IsSuccess()) {
        std::cerr << "Failed to enumerate adapters: " << enumResult.message << std::endl;
        HttpClient::CleanupCurl();
        WSACleanup();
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
        HttpClient::CleanupCurl();
        WSACleanup();
        return 1;
    }
    
    std::cout << "Found adapter: " << Utils::WideToUtf8(selectedAdapter.friendlyName) << std::endl;
    std::cout << "Creating HTTP client..." << std::endl << std::endl;
    
    // Create HTTP client
    HttpClient client(selectedAdapter);
    
    // Test 1: Get public IP
    std::cout << "Test 1: Fetching public IP..." << std::endl;
    auto ipResult = client.GetPublicIp();
    
    if (ipResult.IsSuccess()) {
        std::cout << "✓ Success!" << std::endl;
        std::cout << "  Public IP: " << ipResult.value << std::endl;
    } else {
        std::cout << "✗ Failed: " << ipResult.message << std::endl;
    }
    
    std::cout << std::endl;
    
    // Test 2: HTTP GET request
    std::cout << "Test 2: HTTP GET request to httpbin.org..." << std::endl;
    auto getResult = client.Get("https://httpbin.org/get");
    
    if (getResult.IsSuccess()) {
        std::cout << "✓ Success!" << std::endl;
        std::cout << "  Response (first 200 chars):" << std::endl;
        std::cout << "  " << getResult.value.substr(0, 200) << "..." << std::endl;
    } else {
        std::cout << "✗ Failed: " << getResult.message << std::endl;
    }
    
    std::cout << std::endl;
    
    // Test 3: HTTPS request to verify SSL
    std::cout << "Test 3: HTTPS request to verify SSL..." << std::endl;
    auto sslResult = client.Get("https://www.google.com");
    
    if (sslResult.IsSuccess()) {
        std::cout << "✓ Success! SSL verification working" << std::endl;
        std::cout << "  Response size: " << sslResult.value.size() << " bytes" << std::endl;
    } else {
        std::cout << "✗ Failed: " << sslResult.message << std::endl;
    }
    
    // Cleanup
    HttpClient::CleanupCurl();
    WSACleanup();
    
    std::cout << std::endl << "Test completed!" << std::endl;
    return 0;
}
