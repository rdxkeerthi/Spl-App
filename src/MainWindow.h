#pragma once

#include "Common.h"
#include "AdapterManager.h"
#include "ConfigManager.h"
#include "ProxyServer.h"
#include "WebView2Manager.h"
#include "DiagnosticsManager.h"

/**
 * @brief Main application window
 * 
 * Provides UI for adapter selection, diagnostics, and WebView2 browser.
 */
class MainWindow {
public:
    MainWindow();
    ~MainWindow();

    /**
     * @brief Create and show the main window
     * @param hInstance Application instance handle
     * @return Result indicating success or failure
     */
    Result<void> Create(HINSTANCE hInstance);

    /**
     * @brief Run the message loop
     * @return Exit code
     */
    int Run();

    /**
     * @brief Get window handle
     */
    HWND GetHwnd() const { return m_hwnd; }

private:
    /**
     * @brief Window procedure
     */
    static LRESULT CALLBACK WindowProc(HWND hwnd, UINT uMsg, WPARAM wParam, LPARAM lParam);

    /**
     * @brief Handle window messages
     */
    LRESULT HandleMessage(UINT uMsg, WPARAM wParam, LPARAM lParam);

    /**
     * @brief Create child controls
     */
    void CreateControls();

    /**
     * @brief Populate adapter list
     */
    void PopulateAdapterList();

    /**
     * @brief Handle adapter selection
     */
    void OnAdapterSelected();

    /**
     * @brief Handle test connection button
     */
    void OnTestConnection();

    /**
     * @brief Update diagnostics display
     */
    void UpdateDiagnostics();

    /**
     * @brief Show error message
     */
    void ShowError(const std::string& message);

    // Window handles
    HWND m_hwnd;
    HWND m_adapterList;
    HWND m_selectButton;
    HWND m_testButton;
    HWND m_diagnosticsText;
    HWND m_webviewContainer;

    // Managers
    std::unique_ptr<AdapterManager> m_adapterManager;
    std::unique_ptr<ConfigManager> m_configManager;
    std::unique_ptr<ProxyServer> m_proxyServer;
    std::unique_ptr<WebView2Manager> m_webviewManager;
    std::unique_ptr<DiagnosticsManager> m_diagnosticsManager;

    // State
    std::vector<AdapterInfo> m_adapters;
    AdapterInfo m_selectedAdapter;
    bool m_adapterSelected;

    // Constants
    static constexpr int ID_ADAPTER_LIST = 1001;
    static constexpr int ID_SELECT_BUTTON = 1002;
    static constexpr int ID_TEST_BUTTON = 1003;
    static constexpr int ID_DIAGNOSTICS_TEXT = 1004;
};
