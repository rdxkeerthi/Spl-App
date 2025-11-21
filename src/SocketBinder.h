#pragma once

#include "Common.h"
#include "AdapterManager.h"

/**
 * @brief Provides utilities for binding sockets to specific network adapters
 * 
 * Supports two methods:
 * 1. Bind socket to adapter's local IP before connect()
 * 2. Use IP_UNICAST_IF socket option to set outgoing interface
 */
class SocketBinder {
public:
    /**
     * @brief Create a socket bound to a specific adapter
     * @param adapterInfo Adapter to bind to
     * @param socketType Socket type (SOCK_STREAM or SOCK_DGRAM)
     * @param protocol Protocol (IPPROTO_TCP or IPPROTO_UDP)
     * @return Socket handle or INVALID_SOCKET on failure
     */
    static SOCKET CreateBoundSocket(
        const AdapterInfo& adapterInfo,
        int socketType = SOCK_STREAM,
        int protocol = IPPROTO_TCP
    );

    /**
     * @brief Bind an existing socket to a specific adapter using IP_UNICAST_IF
     * @param sock Socket to bind
     * @param adapterInfo Adapter to bind to
     * @return Result indicating success or failure
     */
    static Result<void> BindSocketToAdapter(SOCKET sock, const AdapterInfo& adapterInfo);

    /**
     * @brief Create and connect a socket through a specific adapter
     * @param adapterInfo Adapter to use
     * @param remoteHost Remote hostname or IP
     * @param remotePort Remote port
     * @return Socket handle or INVALID_SOCKET on failure
     */
    static SOCKET ConnectThroughAdapter(
        const AdapterInfo& adapterInfo,
        const std::string& remoteHost,
        int remotePort
    );

    /**
     * @brief Initialize Winsock (call once at startup)
     * @return Result indicating success or failure
     */
    static Result<void> InitializeWinsock();

    /**
     * @brief Cleanup Winsock (call at shutdown)
     */
    static void CleanupWinsock();

private:
    static bool s_winsockInitialized;
};
