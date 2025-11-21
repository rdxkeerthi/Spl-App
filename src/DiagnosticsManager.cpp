#include "DiagnosticsManager.h"

DiagnosticsManager::DiagnosticsManager(const AdapterInfo& adapterInfo)
    : m_adapterInfo(adapterInfo)
    , m_httpClient(std::make_unique<HttpClient>(adapterInfo)) {
    
    Utils::Log(Utils::LogLevel::Info, "DiagnosticsManager initialized");
}

DiagnosticsManager::~DiagnosticsManager() {
}

Result<std::string> DiagnosticsManager::TestConnection() {
    Utils::Log(Utils::LogLevel::Info, "Testing connection through adapter");
    
    // Verify adapter first
    auto verifyResult = VerifyAdapter();
    if (!verifyResult.IsSuccess()) {
        return Result<std::string>{
            verifyResult.error,
            "",
            "Adapter verification failed: " + verifyResult.message
        };
    }
    
    // Fetch public IP
    return m_httpClient->GetPublicIp();
}

Result<void> DiagnosticsManager::VerifyAdapter() {
    Utils::Log(Utils::LogLevel::Debug, "Verifying adapter status");
    
    // Check if adapter still has IP address
    if (m_adapterInfo.ipv4Address.empty()) {
        return Result<void>{
            ErrorCode::AdapterNotActive,
            "Adapter has no IP address"
        };
    }
    
    // Check if adapter is still active
    if (!m_adapterInfo.isActive) {
        return Result<void>{
            ErrorCode::AdapterNotActive,
            "Adapter is not active"
        };
    }
    
    return Result<void>{ErrorCode::Success, "Adapter is active"};
}

std::string DiagnosticsManager::GetDiagnosticInfo() {
    std::ostringstream oss;
    
    oss << "=== Network Adapter Diagnostics ===" << std::endl;
    oss << "Adapter: " << Utils::WideToUtf8(m_adapterInfo.friendlyName) << std::endl;
    oss << "Description: " << Utils::WideToUtf8(m_adapterInfo.description) << std::endl;
    oss << "IPv4 Address: " << m_adapterInfo.ipv4Address << std::endl;
    oss << "IPv6 Address: " << (m_adapterInfo.ipv6Address.empty() ? "N/A" : m_adapterInfo.ipv6Address) << std::endl;
    oss << "MAC Address: " << m_adapterInfo.macAddress << std::endl;
    oss << "Interface Index: " << m_adapterInfo.adapterIndex << std::endl;
    oss << "Interface Type: " << m_adapterInfo.ifType << std::endl;
    oss << "USB Adapter: " << (m_adapterInfo.isUsb ? "Yes" : "No") << std::endl;
    oss << "Status: " << (m_adapterInfo.isActive ? "Active" : "Inactive") << std::endl;
    oss << "Link Speed: " << (m_adapterInfo.speed / 1000000) << " Mbps" << std::endl;
    
    // Test connection
    auto publicIpResult = m_httpClient->GetPublicIp();
    if (publicIpResult.IsSuccess()) {
        oss << "Public IP: " << publicIpResult.value << std::endl;
        oss << "Internet: Connected" << std::endl;
    } else {
        oss << "Public IP: Failed to retrieve" << std::endl;
        oss << "Internet: " << publicIpResult.message << std::endl;
    }
    
    return oss.str();
}

Result<std::string> DiagnosticsManager::TestEndpoint(const std::string& url) {
    Utils::Log(Utils::LogLevel::Info, "Testing endpoint: " + url);
    
    return m_httpClient->Get(url);
}
