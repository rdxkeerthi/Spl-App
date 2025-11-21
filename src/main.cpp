#include "Common.h"
#include "MainWindow.h"
#include "SocketBinder.h"
#include "HttpClient.h"

/**
 * @brief Application entry point
 */
int WINAPI wWinMain(
    _In_ HINSTANCE hInstance,
    _In_opt_ HINSTANCE hPrevInstance,
    _In_ LPWSTR lpCmdLine,
    _In_ int nCmdShow) {
    
    UNREFERENCED_PARAMETER(hPrevInstance);
    UNREFERENCED_PARAMETER(lpCmdLine);
    UNREFERENCED_PARAMETER(nCmdShow);
    
    // Initialize COM
    HRESULT hr = CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED);
    if (FAILED(hr)) {
        MessageBoxW(nullptr, L"Failed to initialize COM", L"Error", MB_OK | MB_ICONERROR);
        return 1;
    }
    
    Utils::Log(Utils::LogLevel::Info, "=== Network Adapter Router Starting ===");
    
    // Initialize Winsock
    auto winsockResult = SocketBinder::InitializeWinsock();
    if (!winsockResult.IsSuccess()) {
        MessageBoxW(nullptr, L"Failed to initialize Winsock", L"Error", MB_OK | MB_ICONERROR);
        CoUninitialize();
        return 1;
    }
    
    // Initialize libcurl
    auto curlResult = HttpClient::InitializeCurl();
    if (!curlResult.IsSuccess()) {
        MessageBoxW(nullptr, L"Failed to initialize libcurl", L"Error", MB_OK | MB_ICONERROR);
        SocketBinder::CleanupWinsock();
        CoUninitialize();
        return 1;
    }
    
    int exitCode = 0;
    
    {
        // Create and show main window
        MainWindow mainWindow;
        auto createResult = mainWindow.Create(hInstance);
        
        if (!createResult.IsSuccess()) {
            std::wstring errorMsg = L"Failed to create main window: " + 
                                   Utils::Utf8ToWide(createResult.message);
            MessageBoxW(nullptr, errorMsg.c_str(), L"Error", MB_OK | MB_ICONERROR);
            exitCode = 1;
        } else {
            // Run message loop
            exitCode = mainWindow.Run();
        }
    }
    
    // Cleanup
    Utils::Log(Utils::LogLevel::Info, "=== Network Adapter Router Shutting Down ===");
    
    HttpClient::CleanupCurl();
    SocketBinder::CleanupWinsock();
    CoUninitialize();
    
    return exitCode;
}
