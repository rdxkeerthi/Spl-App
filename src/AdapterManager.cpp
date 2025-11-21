#include "AdapterManager.h"
#include <initguid.h>
#include <devpkey.h>

AdapterManager::AdapterManager() {
    Utils::Log(Utils::LogLevel::Info, "AdapterManager initialized");
}

AdapterManager::~AdapterManager() {
    Utils::Log(Utils::LogLevel::Info, "AdapterManager destroyed");
}

Result<std::vector<AdapterInfo>> AdapterManager::EnumerateAdapters() {
    std::lock_guard<std::mutex> lock(m_mutex);
    
    Utils::Log(Utils::LogLevel::Info, "Enumerating network adapters...");
    
    std::vector<AdapterInfo> adapters;
    
    // Allocate buffer for adapter addresses
    ULONG bufferSize = 15000; // Initial buffer size
    std::unique_ptr<BYTE[]> buffer;
    PIP_ADAPTER_ADDRESSES adapterAddresses = nullptr;
    ULONG result = ERROR_BUFFER_OVERFLOW;
    
    // Retry with larger buffer if needed
    for (int attempts = 0; attempts < 3 && result == ERROR_BUFFER_OVERFLOW; ++attempts) {
        buffer = std::make_unique<BYTE[]>(bufferSize);
        adapterAddresses = reinterpret_cast<PIP_ADAPTER_ADDRESSES>(buffer.get());
        
        result = GetAdaptersAddresses(
            AF_UNSPEC,  // Both IPv4 and IPv6
            GAA_FLAG_INCLUDE_PREFIX | GAA_FLAG_INCLUDE_GATEWAYS,
            nullptr,
            adapterAddresses,
            &bufferSize
        );
    }
    
    if (result != NO_ERROR) {
        std::string errorMsg = "GetAdaptersAddresses failed with error: " + std::to_string(result);
        Utils::Log(Utils::LogLevel::Error, errorMsg);
        return Result<std::vector<AdapterInfo>>{
            ErrorCode::UnknownError,
            {},
            errorMsg
        };
    }
    
    // Iterate through adapters
    for (PIP_ADAPTER_ADDRESSES adapter = adapterAddresses; adapter != nullptr; adapter = adapter->Next) {
        // Skip loopback and tunnel adapters
        if (adapter->IfType == IF_TYPE_SOFTWARE_LOOPBACK || 
            adapter->IfType == IF_TYPE_TUNNEL) {
            continue;
        }
        
        AdapterInfo info = {};
        info.name = adapter->AdapterName;
        info.friendlyName = adapter->FriendlyName;
        info.description = adapter->Description;
        info.adapterIndex = adapter->IfIndex;
        info.ifType = adapter->IfType;
        info.speed = adapter->TransmitLinkSpeed;
        info.operStatus = adapter->OperStatus;
        
        // Get MAC address
        if (adapter->PhysicalAddressLength > 0) {
            info.macAddress = Utils::FormatMacAddress(
                adapter->PhysicalAddress,
                adapter->PhysicalAddressLength
            );
        }
        
        // Get IP addresses
        for (PIP_ADAPTER_UNICAST_ADDRESS unicast = adapter->FirstUnicastAddress;
             unicast != nullptr;
             unicast = unicast->Next) {
            
            if (unicast->Address.lpSockaddr->sa_family == AF_INET) {
                // IPv4
                if (info.ipv4Address.empty()) {
                    info.ipv4Address = Utils::FormatIpAddress(unicast->Address.lpSockaddr);
                }
            } else if (unicast->Address.lpSockaddr->sa_family == AF_INET6) {
                // IPv6
                if (info.ipv6Address.empty()) {
                    sockaddr_in6* addr6 = (sockaddr_in6*)unicast->Address.lpSockaddr;
                    // Skip link-local addresses
                    if (!IN6_IS_ADDR_LINKLOCAL(&addr6->sin6_addr)) {
                        info.ipv6Address = Utils::FormatIpAddress(unicast->Address.lpSockaddr);
                    }
                }
            }
        }
        
        // Check if adapter is active (has IP and is operational)
        info.isActive = !info.ipv4Address.empty() && 
                       (adapter->OperStatus == IfOperStatusUp);
        
        // Determine if USB adapter
        auto [pnpId, isUsb] = IsUsbAdapter(info.name);
        info.pnpDeviceId = pnpId;
        info.isUsb = isUsb;
        
        adapters.push_back(info);
        
        Utils::Log(Utils::LogLevel::Debug, 
            "Found adapter: " + Utils::WideToUtf8(info.friendlyName) + 
            " (USB: " + (isUsb ? "Yes" : "No") + 
            ", IP: " + info.ipv4Address + ")");
    }
    
    m_cachedAdapters = adapters;
    
    Utils::Log(Utils::LogLevel::Info, 
        "Enumeration complete. Found " + std::to_string(adapters.size()) + " adapters");
    
    return Result<std::vector<AdapterInfo>>{
        ErrorCode::Success,
        adapters,
        "Success"
    };
}

Result<AdapterInfo> AdapterManager::GetAdapterByName(const std::wstring& adapterName) {
    auto result = EnumerateAdapters();
    if (!result.IsSuccess()) {
        return Result<AdapterInfo>{result.error, {}, result.message};
    }
    
    for (const auto& adapter : result.value) {
        if (adapter.name == adapterName) {
            return Result<AdapterInfo>{ErrorCode::Success, adapter, "Success"};
        }
    }
    
    return Result<AdapterInfo>{
        ErrorCode::AdapterNotFound,
        {},
        "Adapter not found: " + Utils::WideToUtf8(adapterName)
    };
}

Result<AdapterInfo> AdapterManager::GetAdapterByIndex(DWORD adapterIndex) {
    auto result = EnumerateAdapters();
    if (!result.IsSuccess()) {
        return Result<AdapterInfo>{result.error, {}, result.message};
    }
    
    for (const auto& adapter : result.value) {
        if (adapter.adapterIndex == adapterIndex) {
            return Result<AdapterInfo>{ErrorCode::Success, adapter, "Success"};
        }
    }
    
    return Result<AdapterInfo>{
        ErrorCode::AdapterNotFound,
        {},
        "Adapter not found with index: " + std::to_string(adapterIndex)
    };
}

Result<void> AdapterManager::ValidateAdapter(const AdapterInfo& adapterInfo) {
    Utils::Log(Utils::LogLevel::Info, 
        "Validating adapter: " + Utils::WideToUtf8(adapterInfo.friendlyName));
    
    // Check if adapter is active
    if (!adapterInfo.isActive) {
        return Result<void>{
            ErrorCode::AdapterNotActive,
            "Adapter is not active or has no IP address"
        };
    }
    
    // Check if adapter has IPv4 address
    if (adapterInfo.ipv4Address.empty()) {
        return Result<void>{
            ErrorCode::AdapterNotActive,
            "Adapter has no IPv4 address"
        };
    }
    
    // Test internet connectivity
    if (!TestInternetConnectivity(adapterInfo)) {
        return Result<void>{
            ErrorCode::ConnectionFailed,
            "Adapter has no internet connectivity"
        };
    }
    
    Utils::Log(Utils::LogLevel::Info, "Adapter validation successful");
    return Result<void>{ErrorCode::Success, "Adapter is valid and has internet connectivity"};
}

void AdapterManager::RefreshAdapters() {
    Utils::Log(Utils::LogLevel::Info, "Refreshing adapter list");
    EnumerateAdapters();
}

std::pair<std::wstring, bool> AdapterManager::IsUsbAdapter(const std::wstring& adapterName) {
    std::wstring pnpId = GetPnpDeviceId(adapterName);
    
    if (pnpId.empty()) {
        return {L"", false};
    }
    
    // Check if PNP Device ID contains "USB"
    // USB devices typically have IDs like: USB\VID_xxxx&PID_xxxx\...
    bool isUsb = pnpId.find(L"USB\\") != std::wstring::npos ||
                 pnpId.find(L"\\USB") != std::wstring::npos;
    
    return {pnpId, isUsb};
}

std::wstring AdapterManager::GetPnpDeviceId(const std::wstring& adapterName) {
    // Get device information set for network adapters
    HDEVINFO deviceInfoSet = SetupDiGetClassDevsW(
        &GUID_DEVCLASS_NET,
        nullptr,
        nullptr,
        DIGCF_PRESENT
    );
    
    if (deviceInfoSet == INVALID_HANDLE_VALUE) {
        Utils::Log(Utils::LogLevel::Error, "SetupDiGetClassDevs failed");
        return L"";
    }
    
    std::wstring pnpDeviceId;
    SP_DEVINFO_DATA deviceInfoData = {};
    deviceInfoData.cbSize = sizeof(SP_DEVINFO_DATA);
    
    // Enumerate devices
    for (DWORD i = 0; SetupDiEnumDeviceInfo(deviceInfoSet, i, &deviceInfoData); ++i) {
        // Get NetCfgInstanceId (adapter GUID)
        HKEY hKey = SetupDiOpenDevRegKey(
            deviceInfoSet,
            &deviceInfoData,
            DICS_FLAG_GLOBAL,
            0,
            DIREG_DRV,
            KEY_READ
        );
        
        if (hKey == INVALID_HANDLE_VALUE) {
            continue;
        }
        
        wchar_t netCfgInstanceId[256] = {};
        DWORD dataSize = sizeof(netCfgInstanceId);
        DWORD dataType = 0;
        
        LONG regResult = RegQueryValueExW(
            hKey,
            L"NetCfgInstanceId",
            nullptr,
            &dataType,
            (LPBYTE)netCfgInstanceId,
            &dataSize
        );
        
        RegCloseKey(hKey);
        
        if (regResult == ERROR_SUCCESS) {
            // Check if this matches our adapter
            if (_wcsicmp(netCfgInstanceId, adapterName.c_str()) == 0) {
                // Get PNP Device ID
                wchar_t deviceId[MAX_DEVICE_ID_LEN] = {};
                if (CM_Get_Device_IDW(deviceInfoData.DevInst, deviceId, MAX_DEVICE_ID_LEN, 0) == CR_SUCCESS) {
                    pnpDeviceId = deviceId;
                    break;
                }
            }
        }
    }
    
    SetupDiDestroyDeviceInfoList(deviceInfoSet);
    
    return pnpDeviceId;
}

bool AdapterManager::TestInternetConnectivity(const AdapterInfo& adapterInfo) {
    Utils::Log(Utils::LogLevel::Debug, "Testing internet connectivity for adapter");
    
    // Initialize Winsock
    WSADATA wsaData;
    if (WSAStartup(MAKEWORD(2, 2), &wsaData) != 0) {
        return false;
    }
    
    bool hasConnectivity = false;
    
    // Try to connect to a well-known DNS server (Google DNS: 8.8.8.8:53)
    SOCKET sock = socket(AF_INET, SOCK_DGRAM, IPPROTO_UDP);
    if (sock != INVALID_SOCKET) {
        // Bind to adapter's IP
        sockaddr_in localAddr = {};
        localAddr.sin_family = AF_INET;
        inet_pton(AF_INET, adapterInfo.ipv4Address.c_str(), &localAddr.sin_addr);
        
        if (bind(sock, (sockaddr*)&localAddr, sizeof(localAddr)) == 0) {
            // Try to connect to Google DNS
            sockaddr_in remoteAddr = {};
            remoteAddr.sin_family = AF_INET;
            remoteAddr.sin_port = htons(53);
            inet_pton(AF_INET, "8.8.8.8", &remoteAddr.sin_addr);
            
            // Set timeout
            DWORD timeout = 2000; // 2 seconds
            setsockopt(sock, SOL_SOCKET, SO_RCVTIMEO, (char*)&timeout, sizeof(timeout));
            
            // Connect (for UDP, this just sets the default destination)
            if (connect(sock, (sockaddr*)&remoteAddr, sizeof(remoteAddr)) == 0) {
                hasConnectivity = true;
            }
        }
        
        closesocket(sock);
    }
    
    WSACleanup();
    
    Utils::Log(Utils::LogLevel::Debug, 
        "Connectivity test result: " + std::string(hasConnectivity ? "Success" : "Failed"));
    
    return hasConnectivity;
}
