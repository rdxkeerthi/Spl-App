#include "MainWindow.h"
#include "resource.h"

MainWindow::MainWindow()
    : m_hwnd(nullptr)
    , m_adapterList(nullptr)
    , m_selectButton(nullptr)
    , m_testButton(nullptr)
    , m_diagnosticsText(nullptr)
    , m_webviewContainer(nullptr)
    , m_adapterSelected(false) {
    
    m_adapterManager = std::make_unique<AdapterManager>();
    m_configManager = std::make_unique<ConfigManager>();
}

MainWindow::~MainWindow() {
    if (m_proxyServer) {
        m_proxyServer->Stop();
    }
}

Result<void> MainWindow::Create(HINSTANCE hInstance) {
    Utils::Log(Utils::LogLevel::Info, "Creating main window");
    
    // Register window class
    const wchar_t CLASS_NAME[] = L"NetworkAdapterRouterWindow";
    
    WNDCLASSW wc = {};
    wc.lpfnWndProc = WindowProc;
    wc.hInstance = hInstance;
    wc.lpszClassName = CLASS_NAME;
    wc.hCursor = LoadCursor(nullptr, IDC_ARROW);
    wc.hbrBackground = (HBRUSH)(COLOR_WINDOW + 1);
    
    RegisterClassW(&wc);
    
    // Create window
    m_hwnd = CreateWindowExW(
        0,
        CLASS_NAME,
        L"Network Adapter Router - AI Chat Browser",
        WS_OVERLAPPEDWINDOW,
        CW_USEDEFAULT, CW_USEDEFAULT, 1200, 800,
        nullptr,
        nullptr,
        hInstance,
        this  // Pass 'this' pointer to WM_CREATE
    );
    
    if (!m_hwnd) {
        std::string errorMsg = "Failed to create window: " + 
                              Utils::WideToUtf8(Utils::GetLastErrorString());
        Utils::Log(Utils::LogLevel::Error, errorMsg);
        return Result<void>{ErrorCode::UnknownError, errorMsg};
    }
    
    ShowWindow(m_hwnd, SW_SHOW);
    UpdateWindow(m_hwnd);
    
    Utils::Log(Utils::LogLevel::Info, "Main window created successfully");
    return Result<void>{ErrorCode::Success, "Window created"};
}

int MainWindow::Run() {
    MSG msg = {};
    while (GetMessage(&msg, nullptr, 0, 0)) {
        TranslateMessage(&msg);
        DispatchMessage(&msg);
    }
    return (int)msg.wParam;
}

LRESULT CALLBACK MainWindow::WindowProc(HWND hwnd, UINT uMsg, WPARAM wParam, LPARAM lParam) {
    MainWindow* pThis = nullptr;
    
    if (uMsg == WM_CREATE) {
        CREATESTRUCT* pCreate = (CREATESTRUCT*)lParam;
        pThis = (MainWindow*)pCreate->lpCreateParams;
        SetWindowLongPtr(hwnd, GWLP_USERDATA, (LONG_PTR)pThis);
    } else {
        pThis = (MainWindow*)GetWindowLongPtr(hwnd, GWLP_USERDATA);
    }
    
    if (pThis) {
        return pThis->HandleMessage(uMsg, wParam, lParam);
    }
    
    return DefWindowProc(hwnd, uMsg, wParam, lParam);
}

LRESULT MainWindow::HandleMessage(UINT uMsg, WPARAM wParam, LPARAM lParam) {
    switch (uMsg) {
        case WM_CREATE:
            CreateControls();
            PopulateAdapterList();
            return 0;
        
        case WM_COMMAND:
            if (LOWORD(wParam) == ID_SELECT_BUTTON) {
                OnAdapterSelected();
            } else if (LOWORD(wParam) == ID_TEST_BUTTON) {
                OnTestConnection();
            }
            return 0;
        
        case WM_SIZE:
            if (m_webviewManager) {
                m_webviewManager->Resize();
            }
            return 0;
        
        case WM_DESTROY:
            PostQuitMessage(0);
            return 0;
    }
    
    return DefWindowProc(m_hwnd, uMsg, wParam, lParam);
}

void MainWindow::CreateControls() {
    // Initialize common controls
    INITCOMMONCONTROLSEX icex = {};
    icex.dwSize = sizeof(INITCOMMONCONTROLSEX);
    icex.dwICC = ICC_LISTVIEW_CLASSES;
    InitCommonControlsEx(&icex);
    
    // Adapter list (ListView)
    m_adapterList = CreateWindowExW(
        0,
        WC_LISTVIEW,
        L"",
        WS_CHILD | WS_VISIBLE | WS_BORDER | LVS_REPORT | LVS_SINGLESEL,
        10, 10, 580, 200,
        m_hwnd,
        (HMENU)ID_ADAPTER_LIST,
        nullptr,
        nullptr
    );
    
    // Setup ListView columns
    LVCOLUMNW col = {};
    col.mask = LVCF_TEXT | LVCF_WIDTH;
    
    col.pszText = (LPWSTR)L"Adapter Name";
    col.cx = 200;
    ListView_InsertColumn(m_adapterList, 0, &col);
    
    col.pszText = (LPWSTR)L"IP Address";
    col.cx = 120;
    ListView_InsertColumn(m_adapterList, 1, &col);
    
    col.pszText = (LPWSTR)L"MAC Address";
    col.cx = 130;
    ListView_InsertColumn(m_adapterList, 2, &col);
    
    col.pszText = (LPWSTR)L"Type";
    col.cx = 80;
    ListView_InsertColumn(m_adapterList, 3, &col);
    
    // Select button
    m_selectButton = CreateWindowW(
        L"BUTTON",
        L"Use This Adapter",
        WS_CHILD | WS_VISIBLE | BS_PUSHBUTTON,
        600, 10, 150, 30,
        m_hwnd,
        (HMENU)ID_SELECT_BUTTON,
        nullptr,
        nullptr
    );
    
    // Test button
    m_testButton = CreateWindowW(
        L"BUTTON",
        L"Test Connection",
        WS_CHILD | WS_VISIBLE | BS_PUSHBUTTON,
        600, 50, 150, 30,
        m_hwnd,
        (HMENU)ID_TEST_BUTTON,
        nullptr,
        nullptr
    );
    
    // Diagnostics text
    m_diagnosticsText = CreateWindowExW(
        WS_EX_CLIENTEDGE,
        L"EDIT",
        L"",
        WS_CHILD | WS_VISIBLE | ES_MULTILINE | ES_READONLY | WS_VSCROLL,
        10, 220, 740, 150,
        m_hwnd,
        (HMENU)ID_DIAGNOSTICS_TEXT,
        nullptr,
        nullptr
    );
    
    // WebView2 container
    m_webviewContainer = CreateWindowW(
        L"STATIC",
        L"",
        WS_CHILD | WS_VISIBLE,
        10, 380, 1160, 380,
        m_hwnd,
        nullptr,
        nullptr,
        nullptr
    );
}

void MainWindow::PopulateAdapterList() {
    Utils::Log(Utils::LogLevel::Info, "Populating adapter list");
    
    auto result = m_adapterManager->EnumerateAdapters();
    if (!result.IsSuccess()) {
        ShowError("Failed to enumerate adapters: " + result.message);
        return;
    }
    
    m_adapters = result.value;
    
    // Clear existing items
    ListView_DeleteAllItems(m_adapterList);
    
    // Add adapters to list
    for (size_t i = 0; i < m_adapters.size(); ++i) {
        const auto& adapter = m_adapters[i];
        
        LVITEMW item = {};
        item.mask = LVIF_TEXT;
        item.iItem = (int)i;
        
        // Name
        item.pszText = (LPWSTR)adapter.friendlyName.c_str();
        ListView_InsertItem(m_adapterList, &item);
        
        // IP Address
        std::wstring ipWide = Utils::Utf8ToWide(adapter.ipv4Address);
        ListView_SetItemText(m_adapterList, (int)i, 1, (LPWSTR)ipWide.c_str());
        
        // MAC Address
        std::wstring macWide = Utils::Utf8ToWide(adapter.macAddress);
        ListView_SetItemText(m_adapterList, (int)i, 2, (LPWSTR)macWide.c_str());
        
        // Type
        std::wstring type = adapter.isUsb ? L"USB" : L"Internal";
        ListView_SetItemText(m_adapterList, (int)i, 3, (LPWSTR)type.c_str());
    }
    
    Utils::Log(Utils::LogLevel::Info, 
        "Added " + std::to_string(m_adapters.size()) + " adapters to list");
}

void MainWindow::OnAdapterSelected() {
    // Get selected item
    int selectedIndex = ListView_GetNextItem(m_adapterList, -1, LVNI_SELECTED);
    
    if (selectedIndex < 0 || selectedIndex >= (int)m_adapters.size()) {
        ShowError("Please select an adapter from the list");
        return;
    }
    
    m_selectedAdapter = m_adapters[selectedIndex];
    m_adapterSelected = true;
    
    Utils::Log(Utils::LogLevel::Info, 
        "Selected adapter: " + Utils::WideToUtf8(m_selectedAdapter.friendlyName));
    
    // Save configuration
    auto saveResult = m_configManager->SaveSelectedAdapter(m_selectedAdapter);
    if (!saveResult.IsSuccess()) {
        ShowError("Failed to save configuration: " + saveResult.message);
    }
    
    // Start proxy server
    m_proxyServer = std::make_unique<ProxyServer>(m_selectedAdapter);
    auto startResult = m_proxyServer->Start();
    
    if (!startResult.IsSuccess()) {
        ShowError("Failed to start proxy server: " + startResult.message);
        return;
    }
    
    // Initialize diagnostics
    m_diagnosticsManager = std::make_unique<DiagnosticsManager>(m_selectedAdapter);
    UpdateDiagnostics();
    
    // Initialize WebView2
    m_webviewManager = std::make_unique<WebView2Manager>();
    m_webviewManager->Initialize(m_webviewContainer, m_proxyServer->GetProxyUrl());
    
    MessageBoxW(m_hwnd, L"Adapter selected and proxy started!", L"Success", MB_OK | MB_ICONINFORMATION);
}

void MainWindow::OnTestConnection() {
    if (!m_adapterSelected || !m_diagnosticsManager) {
        ShowError("Please select an adapter first");
        return;
    }
    
    Utils::Log(Utils::LogLevel::Info, "Testing connection");
    
    auto result = m_diagnosticsManager->TestConnection();
    
    if (result.IsSuccess()) {
        std::wstring message = L"Connection successful!\nPublic IP: " + 
                              Utils::Utf8ToWide(result.value);
        MessageBoxW(m_hwnd, message.c_str(), L"Test Result", MB_OK | MB_ICONINFORMATION);
    } else {
        ShowError("Connection test failed: " + result.message);
    }
    
    UpdateDiagnostics();
}

void MainWindow::UpdateDiagnostics() {
    if (!m_diagnosticsManager) {
        return;
    }
    
    std::string diagnosticInfo = m_diagnosticsManager->GetDiagnosticInfo();
    std::wstring diagnosticInfoWide = Utils::Utf8ToWide(diagnosticInfo);
    
    SetWindowTextW(m_diagnosticsText, diagnosticInfoWide.c_str());
}

void MainWindow::ShowError(const std::string& message) {
    Utils::Log(Utils::LogLevel::Error, message);
    std::wstring messageWide = Utils::Utf8ToWide(message);
    MessageBoxW(m_hwnd, messageWide.c_str(), L"Error", MB_OK | MB_ICONERROR);
}
