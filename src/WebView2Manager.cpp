#include "WebView2Manager.h"

WebView2Manager::WebView2Manager()
    : m_hwnd(nullptr)
    , m_initialized(false) {
    
    Utils::Log(Utils::LogLevel::Info, "WebView2Manager created");
}

WebView2Manager::~WebView2Manager() {
    if (m_controller) {
        m_controller->Close();
    }
}

Result<void> WebView2Manager::Initialize(HWND hwnd, const std::string& proxyUrl) {
    Utils::Log(Utils::LogLevel::Info, "Initializing WebView2 with proxy: " + proxyUrl);
    
    m_hwnd = hwnd;
    m_proxyUrl = proxyUrl;
    
    // Create WebView2 environment options
    auto options = Make<CoreWebView2EnvironmentOptions>();
    
    // Set proxy configuration via command-line arguments
    // This tells Chromium (WebView2's engine) to use our local proxy
    std::wstring proxyArg = L"--proxy-server=" + Utils::Utf8ToWide(proxyUrl);
    options->put_AdditionalBrowserArguments(proxyArg.c_str());
    
    // Get user data folder
    wchar_t appDataPath[MAX_PATH];
    SHGetFolderPathW(nullptr, CSIDL_LOCAL_APPDATA, nullptr, 0, appDataPath);
    std::wstring userDataFolder = std::wstring(appDataPath) + L"\\NetworkAdapterRouter\\WebView2";
    
    // Create WebView2 environment
    HRESULT hr = CreateCoreWebView2EnvironmentWithOptions(
        nullptr,  // Use installed WebView2 Runtime
        userDataFolder.c_str(),
        options.Get(),
        Callback<ICoreWebView2CreateCoreWebView2EnvironmentCompletedHandler>(
            [this](HRESULT result, ICoreWebView2Environment* environment) -> HRESULT {
                return OnCreateEnvironmentCompleted(result, environment);
            }
        ).Get()
    );
    
    if (FAILED(hr)) {
        std::string errorMsg = "Failed to create WebView2 environment: " + std::to_string(hr);
        Utils::Log(Utils::LogLevel::Error, errorMsg);
        return Result<void>{ErrorCode::WebView2InitFailed, errorMsg};
    }
    
    Utils::Log(Utils::LogLevel::Info, "WebView2 initialization started");
    return Result<void>{ErrorCode::Success, "WebView2 initialization in progress"};
}

void WebView2Manager::Navigate(const std::string& url) {
    if (!m_webview) {
        Utils::Log(Utils::LogLevel::Warning, "WebView2 not initialized");
        return;
    }
    
    Utils::Log(Utils::LogLevel::Info, "Navigating to: " + url);
    std::wstring urlWide = Utils::Utf8ToWide(url);
    m_webview->Navigate(urlWide.c_str());
}

void WebView2Manager::Resize() {
    if (!m_controller) {
        return;
    }
    
    RECT bounds;
    GetClientRect(m_hwnd, &bounds);
    m_controller->put_Bounds(bounds);
}

HRESULT WebView2Manager::OnCreateEnvironmentCompleted(
    HRESULT result,
    ICoreWebView2Environment* environment) {
    
    if (FAILED(result)) {
        Utils::Log(Utils::LogLevel::Error, 
            "WebView2 environment creation failed: " + std::to_string(result));
        return result;
    }
    
    m_environment = environment;
    
    // Create WebView2 controller
    environment->CreateCoreWebView2Controller(
        m_hwnd,
        Callback<ICoreWebView2CreateCoreWebView2ControllerCompletedHandler>(
            [this](HRESULT result, ICoreWebView2Controller* controller) -> HRESULT {
                return OnCreateControllerCompleted(result, controller);
            }
        ).Get()
    );
    
    return S_OK;
}

HRESULT WebView2Manager::OnCreateControllerCompleted(
    HRESULT result,
    ICoreWebView2Controller* controller) {
    
    if (FAILED(result)) {
        Utils::Log(Utils::LogLevel::Error, 
            "WebView2 controller creation failed: " + std::to_string(result));
        return result;
    }
    
    m_controller = controller;
    m_controller->get_CoreWebView2(&m_webview);
    
    // Resize to fit window
    Resize();
    
    // Make visible
    m_controller->put_IsVisible(TRUE);
    
    m_initialized = true;
    
    Utils::Log(Utils::LogLevel::Info, "WebView2 initialized successfully");
    
    // Navigate to default page
    Navigate("https://chat.openai.com");
    
    return S_OK;
}
