#pragma once

#include "Common.h"

/**
 * @brief Information about a network adapter
 */
struct AdapterInfo {
    std::wstring name;              // Adapter GUID name (e.g., {GUID})
    std::wstring friendlyName;      // User-friendly display name
    std::wstring description;       // Adapter description
    std::string ipv4Address;        // Primary IPv4 address
    std::string ipv6Address;        // Primary IPv6 address (if available)
    std::string macAddress;         // MAC address (formatted as XX:XX:XX:XX:XX:XX)
    DWORD adapterIndex;             // Interface index (for IP_UNICAST_IF)
    DWORD ifType;                   // Interface type (IF_TYPE_*)
    bool isUsb;                     // True if USB adapter
    bool isActive;                  // True if adapter has valid IP and is operational
    std::wstring pnpDeviceId;       // PNP Device ID for hardware identification
    UINT64 speed;                   // Link speed in bits per second
    IF_OPER_STATUS operStatus;      // Operational status
};

/**
 * @brief Manages network adapter enumeration and detection
 * 
 * Uses Windows IP Helper API (GetAdaptersAddresses) and SetupAPI (SetupDi)
 * to enumerate network adapters and identify USB adapters.
 */
class AdapterManager {
public:
    AdapterManager();
    ~AdapterManager();

    /**
     * @brief Enumerate all network adapters on the system
     * @return Result containing vector of AdapterInfo
     */
    Result<std::vector<AdapterInfo>> EnumerateAdapters();

    /**
     * @brief Get detailed information about a specific adapter by name
     * @param adapterName Adapter GUID name
     * @return Result containing AdapterInfo
     */
    Result<AdapterInfo> GetAdapterByName(const std::wstring& adapterName);

    /**
     * @brief Get detailed information about a specific adapter by index
     * @param adapterIndex Interface index
     * @return Result containing AdapterInfo
     */
    Result<AdapterInfo> GetAdapterByIndex(DWORD adapterIndex);

    /**
     * @brief Validate that an adapter is active and has internet connectivity
     * @param adapterInfo Adapter to validate
     * @return Result indicating success or failure
     */
    Result<void> ValidateAdapter(const AdapterInfo& adapterInfo);

    /**
     * @brief Refresh adapter information (call when network changes detected)
     */
    void RefreshAdapters();

private:
    /**
     * @brief Determine if an adapter is a USB device
     * @param adapterName Adapter GUID name
     * @return PNP Device ID and USB status
     */
    std::pair<std::wstring, bool> IsUsbAdapter(const std::wstring& adapterName);

    /**
     * @brief Get PNP Device ID using SetupAPI
     * @param adapterName Adapter GUID name
     * @return PNP Device ID
     */
    std::wstring GetPnpDeviceId(const std::wstring& adapterName);

    /**
     * @brief Test internet connectivity through specific adapter
     * @param adapterInfo Adapter to test
     * @return True if internet is reachable
     */
    bool TestInternetConnectivity(const AdapterInfo& adapterInfo);

    std::vector<AdapterInfo> m_cachedAdapters;
    std::mutex m_mutex;
};
