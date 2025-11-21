#include "ConfigManager.h"

ConfigManager::ConfigManager() {
    Utils::Log(Utils::LogLevel::Info, "ConfigManager initialized");
}

ConfigManager::~ConfigManager() {
    Utils::Log(Utils::LogLevel::Info, "ConfigManager destroyed");
}

Result<void> ConfigManager::SaveSelectedAdapter(const AdapterInfo& adapterInfo) {
    Utils::Log(Utils::LogLevel::Info, 
        "Saving adapter configuration: " + Utils::WideToUtf8(adapterInfo.friendlyName));
    
    HKEY hKey = OpenRegistryKey(true);
    if (hKey == nullptr) {
        return Result<void>{
            ErrorCode::ConfigSaveFailed,
            "Failed to open registry key for writing"
        };
    }
    
    LONG result = ERROR_SUCCESS;
    
    // Save adapter name
    result = RegSetValueExW(
        hKey,
        Constants::REG_SELECTED_ADAPTER,
        0,
        REG_SZ,
        (const BYTE*)adapterInfo.name.c_str(),
        (DWORD)((adapterInfo.name.length() + 1) * sizeof(wchar_t))
    );
    
    if (result != ERROR_SUCCESS) {
        RegCloseKey(hKey);
        return Result<void>{
            ErrorCode::ConfigSaveFailed,
            "Failed to save adapter name"
        };
    }
    
    // Save adapter index
    result = RegSetValueExW(
        hKey,
        Constants::REG_ADAPTER_INDEX,
        0,
        REG_DWORD,
        (const BYTE*)&adapterInfo.adapterIndex,
        sizeof(DWORD)
    );
    
    if (result != ERROR_SUCCESS) {
        RegCloseKey(hKey);
        return Result<void>{
            ErrorCode::ConfigSaveFailed,
            "Failed to save adapter index"
        };
    }
    
    // Save last known IP
    std::wstring ipWide = Utils::Utf8ToWide(adapterInfo.ipv4Address);
    result = RegSetValueExW(
        hKey,
        Constants::REG_LAST_IP,
        0,
        REG_SZ,
        (const BYTE*)ipWide.c_str(),
        (DWORD)((ipWide.length() + 1) * sizeof(wchar_t))
    );
    
    RegCloseKey(hKey);
    
    if (result != ERROR_SUCCESS) {
        return Result<void>{
            ErrorCode::ConfigSaveFailed,
            "Failed to save last known IP"
        };
    }
    
    Utils::Log(Utils::LogLevel::Info, "Configuration saved successfully");
    return Result<void>{ErrorCode::Success, "Configuration saved"};
}

Result<std::pair<std::wstring, DWORD>> ConfigManager::LoadSelectedAdapter() {
    Utils::Log(Utils::LogLevel::Info, "Loading adapter configuration");
    
    HKEY hKey = OpenRegistryKey(false);
    if (hKey == nullptr) {
        return Result<std::pair<std::wstring, DWORD>>{
            ErrorCode::ConfigLoadFailed,
            {},
            "Failed to open registry key for reading"
        };
    }
    
    wchar_t adapterName[256] = {};
    DWORD nameSize = sizeof(adapterName);
    DWORD nameType = 0;
    
    LONG result = RegQueryValueExW(
        hKey,
        Constants::REG_SELECTED_ADAPTER,
        nullptr,
        &nameType,
        (LPBYTE)adapterName,
        &nameSize
    );
    
    if (result != ERROR_SUCCESS || nameType != REG_SZ) {
        RegCloseKey(hKey);
        return Result<std::pair<std::wstring, DWORD>>{
            ErrorCode::ConfigLoadFailed,
            {},
            "Failed to load adapter name"
        };
    }
    
    DWORD adapterIndex = 0;
    DWORD indexSize = sizeof(DWORD);
    DWORD indexType = 0;
    
    result = RegQueryValueExW(
        hKey,
        Constants::REG_ADAPTER_INDEX,
        nullptr,
        &indexType,
        (LPBYTE)&adapterIndex,
        &indexSize
    );
    
    RegCloseKey(hKey);
    
    if (result != ERROR_SUCCESS || indexType != REG_DWORD) {
        return Result<std::pair<std::wstring, DWORD>>{
            ErrorCode::ConfigLoadFailed,
            {},
            "Failed to load adapter index"
        };
    }
    
    Utils::Log(Utils::LogLevel::Info, 
        "Configuration loaded: " + Utils::WideToUtf8(adapterName) + 
        " (Index: " + std::to_string(adapterIndex) + ")");
    
    return Result<std::pair<std::wstring, DWORD>>{
        ErrorCode::Success,
        {adapterName, adapterIndex},
        "Configuration loaded"
    };
}

Result<void> ConfigManager::ClearConfiguration() {
    Utils::Log(Utils::LogLevel::Info, "Clearing configuration");
    
    LONG result = RegDeleteKeyW(HKEY_CURRENT_USER, Constants::REGISTRY_KEY);
    
    if (result != ERROR_SUCCESS && result != ERROR_FILE_NOT_FOUND) {
        return Result<void>{
            ErrorCode::ConfigSaveFailed,
            "Failed to clear configuration"
        };
    }
    
    Utils::Log(Utils::LogLevel::Info, "Configuration cleared");
    return Result<void>{ErrorCode::Success, "Configuration cleared"};
}

bool ConfigManager::HasConfiguration() {
    HKEY hKey = OpenRegistryKey(false);
    if (hKey == nullptr) {
        return false;
    }
    
    RegCloseKey(hKey);
    return true;
}

HKEY ConfigManager::OpenRegistryKey(bool write) {
    HKEY hKey = nullptr;
    LONG result;
    
    if (write) {
        result = RegCreateKeyExW(
            HKEY_CURRENT_USER,
            Constants::REGISTRY_KEY,
            0,
            nullptr,
            REG_OPTION_NON_VOLATILE,
            KEY_WRITE,
            nullptr,
            &hKey,
            nullptr
        );
    } else {
        result = RegOpenKeyExW(
            HKEY_CURRENT_USER,
            Constants::REGISTRY_KEY,
            0,
            KEY_READ,
            &hKey
        );
    }
    
    if (result != ERROR_SUCCESS) {
        return nullptr;
    }
    
    return hKey;
}
