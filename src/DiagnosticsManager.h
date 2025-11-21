#pragma once

#include "Common.h"
#include "AdapterManager.h"
#include "HttpClient.h"

/**
 * @brief Manages network diagnostics and validation
 */
class DiagnosticsManager {
public:
    explicit DiagnosticsManager(const AdapterInfo& adapterInfo);
    ~DiagnosticsManager();

    /**
     * @brief Test internet connectivity and fetch public IP
     * @return Result containing public IP address
     */
    Result<std::string> TestConnection();

    /**
     * @brief Verify adapter is still active and has valid IP
     * @return Result indicating success or failure
     */
    Result<void> VerifyAdapter();

    /**
     * @brief Get diagnostic information as formatted string
     * @return Diagnostic information
     */
    std::string GetDiagnosticInfo();

    /**
     * @brief Test specific endpoint through adapter
     * @param url URL to test
     * @return Result containing response
     */
    Result<std::string> TestEndpoint(const std::string& url);

private:
    AdapterInfo m_adapterInfo;
    std::unique_ptr<HttpClient> m_httpClient;
};
