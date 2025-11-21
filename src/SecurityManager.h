#pragma once

#include "Common.h"

/**
 * @brief Manages secure storage of sensitive data using Windows DPAPI
 * 
 * Uses CryptProtectData/CryptUnprotectData for user-specific encryption.
 * No administrator privileges required.
 */
class SecurityManager {
public:
    /**
     * @brief Encrypt and store an API key
     * @param keyName Name/identifier for the key
     * @param apiKey API key to store
     * @return Result indicating success or failure
     */
    static Result<void> StoreApiKey(const std::string& keyName, const std::string& apiKey);

    /**
     * @brief Retrieve and decrypt an API key
     * @param keyName Name/identifier for the key
     * @return Result containing decrypted API key
     */
    static Result<std::string> RetrieveApiKey(const std::string& keyName);

    /**
     * @brief Delete a stored API key
     * @param keyName Name/identifier for the key
     * @return Result indicating success or failure
     */
    static Result<void> DeleteApiKey(const std::string& keyName);

    /**
     * @brief Check if an API key exists
     * @param keyName Name/identifier for the key
     * @return True if key exists
     */
    static bool HasApiKey(const std::string& keyName);

private:
    /**
     * @brief Encrypt data using DPAPI
     * @param plaintext Data to encrypt
     * @return Encrypted data
     */
    static std::vector<BYTE> EncryptData(const std::string& plaintext);

    /**
     * @brief Decrypt data using DPAPI
     * @param ciphertext Encrypted data
     * @return Decrypted data
     */
    static std::string DecryptData(const std::vector<BYTE>& ciphertext);

    /**
     * @brief Get registry path for storing encrypted keys
     */
    static std::wstring GetApiKeyRegistryPath();
};
