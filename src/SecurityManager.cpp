#include "SecurityManager.h"

Result<void> SecurityManager::StoreApiKey(const std::string& keyName, const std::string& apiKey) {
    Utils::Log(Utils::LogLevel::Info, "Storing API key: " + keyName);
    
    if (apiKey.empty()) {
        return Result<void>{ErrorCode::InvalidParameter, "API key cannot be empty"};
    }
    
    // Encrypt the API key using DPAPI
    std::vector<BYTE> encryptedData = EncryptData(apiKey);
    
    if (encryptedData.empty()) {
        return Result<void>{ErrorCode::EncryptionFailed, "Failed to encrypt API key"};
    }
    
    // Store encrypted data in registry
    std::wstring regPath = GetApiKeyRegistryPath();
    HKEY hKey = nullptr;
    
    LONG result = RegCreateKeyExW(
        HKEY_CURRENT_USER,
        regPath.c_str(),
        0,
        nullptr,
        REG_OPTION_NON_VOLATILE,
        KEY_WRITE,
        nullptr,
        &hKey,
        nullptr
    );
    
    if (result != ERROR_SUCCESS) {
        return Result<void>{
            ErrorCode::ConfigSaveFailed,
            "Failed to create registry key"
        };
    }
    
    std::wstring keyNameWide = Utils::Utf8ToWide(keyName);
    result = RegSetValueExW(
        hKey,
        keyNameWide.c_str(),
        0,
        REG_BINARY,
        encryptedData.data(),
        (DWORD)encryptedData.size()
    );
    
    RegCloseKey(hKey);
    
    if (result != ERROR_SUCCESS) {
        return Result<void>{
            ErrorCode::ConfigSaveFailed,
            "Failed to save encrypted API key"
        };
    }
    
    Utils::Log(Utils::LogLevel::Info, "API key stored successfully");
    return Result<void>{ErrorCode::Success, "API key stored"};
}

Result<std::string> SecurityManager::RetrieveApiKey(const std::string& keyName) {
    Utils::Log(Utils::LogLevel::Info, "Retrieving API key: " + keyName);
    
    // Open registry key
    std::wstring regPath = GetApiKeyRegistryPath();
    HKEY hKey = nullptr;
    
    LONG result = RegOpenKeyExW(
        HKEY_CURRENT_USER,
        regPath.c_str(),
        0,
        KEY_READ,
        &hKey
    );
    
    if (result != ERROR_SUCCESS) {
        return Result<std::string>{
            ErrorCode::ConfigLoadFailed,
            "",
            "Failed to open registry key"
        };
    }
    
    // Get encrypted data size
    std::wstring keyNameWide = Utils::Utf8ToWide(keyName);
    DWORD dataSize = 0;
    DWORD dataType = 0;
    
    result = RegQueryValueExW(
        hKey,
        keyNameWide.c_str(),
        nullptr,
        &dataType,
        nullptr,
        &dataSize
    );
    
    if (result != ERROR_SUCCESS || dataType != REG_BINARY) {
        RegCloseKey(hKey);
        return Result<std::string>{
            ErrorCode::ConfigLoadFailed,
            "",
            "API key not found"
        };
    }
    
    // Read encrypted data
    std::vector<BYTE> encryptedData(dataSize);
    result = RegQueryValueExW(
        hKey,
        keyNameWide.c_str(),
        nullptr,
        &dataType,
        encryptedData.data(),
        &dataSize
    );
    
    RegCloseKey(hKey);
    
    if (result != ERROR_SUCCESS) {
        return Result<std::string>{
            ErrorCode::ConfigLoadFailed,
            "",
            "Failed to read encrypted API key"
        };
    }
    
    // Decrypt the data
    std::string decryptedKey = DecryptData(encryptedData);
    
    if (decryptedKey.empty()) {
        return Result<std::string>{
            ErrorCode::DecryptionFailed,
            "",
            "Failed to decrypt API key"
        };
    }
    
    Utils::Log(Utils::LogLevel::Info, "API key retrieved successfully");
    return Result<std::string>{ErrorCode::Success, decryptedKey, "Success"};
}

Result<void> SecurityManager::DeleteApiKey(const std::string& keyName) {
    Utils::Log(Utils::LogLevel::Info, "Deleting API key: " + keyName);
    
    std::wstring regPath = GetApiKeyRegistryPath();
    HKEY hKey = nullptr;
    
    LONG result = RegOpenKeyExW(
        HKEY_CURRENT_USER,
        regPath.c_str(),
        0,
        KEY_WRITE,
        &hKey
    );
    
    if (result != ERROR_SUCCESS) {
        return Result<void>{
            ErrorCode::ConfigLoadFailed,
            "Failed to open registry key"
        };
    }
    
    std::wstring keyNameWide = Utils::Utf8ToWide(keyName);
    result = RegDeleteValueW(hKey, keyNameWide.c_str());
    
    RegCloseKey(hKey);
    
    if (result != ERROR_SUCCESS && result != ERROR_FILE_NOT_FOUND) {
        return Result<void>{
            ErrorCode::ConfigSaveFailed,
            "Failed to delete API key"
        };
    }
    
    Utils::Log(Utils::LogLevel::Info, "API key deleted");
    return Result<void>{ErrorCode::Success, "API key deleted"};
}

bool SecurityManager::HasApiKey(const std::string& keyName) {
    std::wstring regPath = GetApiKeyRegistryPath();
    HKEY hKey = nullptr;
    
    LONG result = RegOpenKeyExW(
        HKEY_CURRENT_USER,
        regPath.c_str(),
        0,
        KEY_READ,
        &hKey
    );
    
    if (result != ERROR_SUCCESS) {
        return false;
    }
    
    std::wstring keyNameWide = Utils::Utf8ToWide(keyName);
    DWORD dataSize = 0;
    
    result = RegQueryValueExW(
        hKey,
        keyNameWide.c_str(),
        nullptr,
        nullptr,
        nullptr,
        &dataSize
    );
    
    RegCloseKey(hKey);
    
    return result == ERROR_SUCCESS;
}

std::vector<BYTE> SecurityManager::EncryptData(const std::string& plaintext) {
    DATA_BLOB plaintextBlob = {};
    plaintextBlob.pbData = (BYTE*)plaintext.data();
    plaintextBlob.cbData = (DWORD)plaintext.size();
    
    DATA_BLOB ciphertextBlob = {};
    
    // Encrypt using DPAPI (user-specific, no password needed)
    BOOL success = CryptProtectData(
        &plaintextBlob,
        L"NetworkAdapterRouter API Key",  // Description
        nullptr,                           // Optional entropy
        nullptr,                           // Reserved
        nullptr,                           // Prompt struct
        0,                                 // Flags
        &ciphertextBlob
    );
    
    if (!success) {
        Utils::Log(Utils::LogLevel::Error, 
            "CryptProtectData failed: " + Utils::WideToUtf8(Utils::GetLastErrorString()));
        return {};
    }
    
    // Copy encrypted data
    std::vector<BYTE> result(ciphertextBlob.pbData, 
                            ciphertextBlob.pbData + ciphertextBlob.cbData);
    
    // Free memory allocated by CryptProtectData
    LocalFree(ciphertextBlob.pbData);
    
    return result;
}

std::string SecurityManager::DecryptData(const std::vector<BYTE>& ciphertext) {
    DATA_BLOB ciphertextBlob = {};
    ciphertextBlob.pbData = const_cast<BYTE*>(ciphertext.data());
    ciphertextBlob.cbData = (DWORD)ciphertext.size();
    
    DATA_BLOB plaintextBlob = {};
    
    // Decrypt using DPAPI
    BOOL success = CryptUnprotectData(
        &ciphertextBlob,
        nullptr,      // Description (output)
        nullptr,      // Optional entropy
        nullptr,      // Reserved
        nullptr,      // Prompt struct
        0,            // Flags
        &plaintextBlob
    );
    
    if (!success) {
        Utils::Log(Utils::LogLevel::Error, 
            "CryptUnprotectData failed: " + Utils::WideToUtf8(Utils::GetLastErrorString()));
        return "";
    }
    
    // Copy decrypted data
    std::string result((char*)plaintextBlob.pbData, plaintextBlob.cbData);
    
    // Securely zero memory before freeing
    Utils::SecureZeroMemory(plaintextBlob.pbData, plaintextBlob.cbData);
    LocalFree(plaintextBlob.pbData);
    
    return result;
}

std::wstring SecurityManager::GetApiKeyRegistryPath() {
    return std::wstring(Constants::REGISTRY_KEY) + L"\\ApiKeys";
}
