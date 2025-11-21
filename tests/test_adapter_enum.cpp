/**
 * @file test_adapter_enum.cpp
 * @brief Test program for adapter enumeration and USB detection
 * 
 * Usage: test_adapter_enum.exe
 */

#include "../src/AdapterManager.h"
#include <iostream>
#include <iomanip>

int main() {
    std::cout << "=== Network Adapter Enumeration Test ===" << std::endl << std::endl;
    
    // Initialize Winsock
    WSADATA wsaData;
    if (WSAStartup(MAKEWORD(2, 2), &wsaData) != 0) {
        std::cerr << "Failed to initialize Winsock" << std::endl;
        return 1;
    }
    
    AdapterManager manager;
    auto result = manager.EnumerateAdapters();
    
    if (!result.IsSuccess()) {
        std::cerr << "Failed to enumerate adapters: " << result.message << std::endl;
        WSACleanup();
        return 1;
    }
    
    const auto& adapters = result.value;
    
    std::cout << "Found " << adapters.size() << " network adapters:" << std::endl << std::endl;
    
    for (size_t i = 0; i < adapters.size(); ++i) {
        const auto& adapter = adapters[i];
        
        std::cout << "Adapter #" << (i + 1) << std::endl;
        std::cout << "  Name: " << Utils::WideToUtf8(adapter.friendlyName) << std::endl;
        std::cout << "  Description: " << Utils::WideToUtf8(adapter.description) << std::endl;
        std::cout << "  IPv4: " << adapter.ipv4Address << std::endl;
        std::cout << "  IPv6: " << (adapter.ipv6Address.empty() ? "N/A" : adapter.ipv6Address) << std::endl;
        std::cout << "  MAC: " << adapter.macAddress << std::endl;
        std::cout << "  Index: " << adapter.adapterIndex << std::endl;
        std::cout << "  Type: " << adapter.ifType << std::endl;
        std::cout << "  USB: " << (adapter.isUsb ? "Yes" : "No") << std::endl;
        std::cout << "  Active: " << (adapter.isActive ? "Yes" : "No") << std::endl;
        std::cout << "  Speed: " << (adapter.speed / 1000000) << " Mbps" << std::endl;
        std::cout << "  PNP ID: " << Utils::WideToUtf8(adapter.pnpDeviceId) << std::endl;
        std::cout << std::endl;
    }
    
    // Count USB adapters
    int usbCount = 0;
    for (const auto& adapter : adapters) {
        if (adapter.isUsb) {
            usbCount++;
        }
    }
    
    std::cout << "USB Adapters: " << usbCount << std::endl;
    std::cout << "Internal Adapters: " << (adapters.size() - usbCount) << std::endl;
    
    WSACleanup();
    
    std::cout << std::endl << "Test completed successfully!" << std::endl;
    return 0;
}
