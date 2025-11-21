#pragma once

#include "Common.h"
#include "ProxyServer.h"
#include <wrl.h>
#include "WebView2.h"

using namespace Microsoft::WRL;

/**
 * @brief Manages WebView2 initialization and configuration
 * 
 * Configures WebView2 to use the local proxy server for routing traffic
 * through the selected network adapter.
 */
class WebView2Manager {
public:
    WebView2Manager();
    ~WebView2Manager();

    /**
     * @brief Initialize WebView2 with proxy configuration
     * @param hwnd Parent window handle
     * @param proxyUrl Proxy URL (e.g., "http://127.0.0.1:8888")
     * @return Result indicating success or failure
     */
    Result<void> Initialize(HWND hwnd, const std::string& proxyUrl);

    /**
     * @brief Navigate to URL
     * @param url URL to navigate to
     */
    void Navigate(const std::string& url);

    /**
     * @brief Get WebView2 controller
     */
    ICoreWebView2Controller* GetController() { return m_controller.Get(); }

    /**
     * @brief Resize WebView2 to fit parent window
     */
    void Resize();

private:
    /**
     * @brief Callback for WebView2 environment creation
     */
    HRESULT OnCreateEnvironmentCompleted(HRESULT result, ICoreWebView2Environment* environment);

    /**
     * @brief Callback for WebView2 controller creation
     */
    HRESULT OnCreateControllerCompleted(HRESULT result, ICoreWebView2Controller* controller);

    HWND m_hwnd;
    std::string m_proxyUrl;
    ComPtr<ICoreWebView2Environment> m_environment;
    ComPtr<ICoreWebView2Controller> m_controller;
    ComPtr<ICoreWebView2> m_webview;
    bool m_initialized;
};
