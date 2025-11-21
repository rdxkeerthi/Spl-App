#pragma once

#include "Common.h"
#include "AdapterManager.h"

/**
 * @brief HTTP/HTTPS client using libcurl with interface binding
 * 
 * Provides methods to perform HTTP requests bound to a specific network adapter.
 */
class HttpClient {
public:
    /**
     * @brief Constructor
     * @param adapterInfo Adapter to bind all requests to
     */
    explicit HttpClient(const AdapterInfo& adapterInfo);
    ~HttpClient();

    /**
     * @brief Perform HTTP GET request
     * @param url URL to request
     * @param headers Optional headers (key-value pairs)
     * @return Result containing response body
     */
    Result<std::string> Get(
        const std::string& url,
        const std::map<std::string, std::string>& headers = {}
    );

    /**
     * @brief Perform HTTP POST request
     * @param url URL to request
     * @param body Request body
     * @param headers Optional headers (key-value pairs)
     * @return Result containing response body
     */
    Result<std::string> Post(
        const std::string& url,
        const std::string& body,
        const std::map<std::string, std::string>& headers = {}
    );

    /**
     * @brief Get public IP address using bound interface
     * @return Result containing public IP address
     */
    Result<std::string> GetPublicIp();

    /**
     * @brief Initialize libcurl (call once at startup)
     * @return Result indicating success or failure
     */
    static Result<void> InitializeCurl();

    /**
     * @brief Cleanup libcurl (call at shutdown)
     */
    static void CleanupCurl();

private:
    /**
     * @brief Perform HTTP request
     * @param url URL to request
     * @param method HTTP method (GET, POST, etc.)
     * @param body Request body (optional)
     * @param headers Request headers
     * @return Result containing response body
     */
    Result<std::string> PerformRequest(
        const std::string& url,
        const std::string& method,
        const std::string& body,
        const std::map<std::string, std::string>& headers
    );

    /**
     * @brief libcurl write callback
     */
    static size_t WriteCallback(void* contents, size_t size, size_t nmemb, void* userp);

    AdapterInfo m_adapterInfo;
    static bool s_curlInitialized;
};
