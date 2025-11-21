#pragma once

#include "Common.h"
#include "AdapterManager.h"

/**
 * @brief Manages application configuration persistence
 * 
 * Stores configuration in Windows Registry under HKEY_CURRENT_USER.
 * No administrator privileges required.
 */
class ConfigManager {
public:
    ConfigManager();
    ~ConfigManager();

    /**
     * @brief Save selected adapter configuration
     * @param adapterInfo Adapter to save
     * @return Result indicating success or failure
     */
    Result<void> SaveSelectedAdapter(const AdapterInfo& adapterInfo);

    /**
     * @brief Load previously selected adapter configuration
     * @return Result containing adapter name and index
     */
    Result<std::pair<std::wstring, DWORD>> LoadSelectedAdapter();

    /**
     * @brief Clear saved configuration
     * @return Result indicating success or failure
     */
    Result<void> ClearConfiguration();

    /**
     * @brief Check if configuration exists
     * @return True if configuration is saved
     */
    bool HasConfiguration();

private:
    /**
     * @brief Open or create registry key
     * @param write True to open for writing
     * @return Registry key handle (caller must close)
     */
    HKEY OpenRegistryKey(bool write);
};
