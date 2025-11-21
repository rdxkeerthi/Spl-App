#pragma once

// Windows headers
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <winsock2.h>
#include <ws2tcpip.h>
#include <iphlpapi.h>
#include <setupapi.h>
#include <cfgmgr32.h>
#include <devguid.h>
#include <wincrypt.h>
#include <shlwapi.h>
#include <commctrl.h>

// C++ Standard Library
#include <string>
#include <vector>
#include <memory>
#include <functional>
#include <thread>
#include <mutex>
#include <atomic>
#include <chrono>
#include <sstream>
#include <fstream>
#include <iomanip>
#include <algorithm>
#include <map>
#include <queue>

// Third-party libraries
#include <curl/curl.h>
#include <nlohmann/json.hpp>

// Link required libraries
#pragma comment(lib, "ws2_32.lib")
#pragma comment(lib, "iphlpapi.lib")
#pragma comment(lib, "setupapi.lib")
#pragma comment(lib, "cfgmgr32.lib")
#pragma comment(lib, "advapi32.lib")
#pragma comment(lib, "crypt32.lib")
#pragma comment(lib, "shlwapi.lib")
#pragma comment(lib, "comctl32.lib")

// Common constants
namespace Constants {
    constexpr int DEFAULT_PROXY_PORT = 8888;
    constexpr int MAX_ADAPTER_NAME_LENGTH = 256;
    constexpr int MAX_ADAPTER_DESCRIPTION_LENGTH = 128;
    constexpr int BUFFER_SIZE = 8192;
    constexpr int MAX_PROXY_CONNECTIONS = 50;
    
    // Registry paths
    const wchar_t* const REGISTRY_KEY = L"Software\\NetworkAdapterRouter";
    const wchar_t* const REG_SELECTED_ADAPTER = L"SelectedAdapterName";
    const wchar_t* const REG_ADAPTER_INDEX = L"SelectedAdapterIndex";
    const wchar_t* const REG_LAST_IP = L"LastKnownIP";
}

// Utility functions
namespace Utils {
    // Convert wide string to UTF-8
    inline std::string WideToUtf8(const std::wstring& wstr) {
        if (wstr.empty()) return std::string();
        int size = WideCharToMultiByte(CP_UTF8, 0, wstr.c_str(), -1, nullptr, 0, nullptr, nullptr);
        std::string result(size - 1, 0);
        WideCharToMultiByte(CP_UTF8, 0, wstr.c_str(), -1, &result[0], size, nullptr, nullptr);
        return result;
    }

    // Convert UTF-8 to wide string
    inline std::wstring Utf8ToWide(const std::string& str) {
        if (str.empty()) return std::wstring();
        int size = MultiByteToWideChar(CP_UTF8, 0, str.c_str(), -1, nullptr, 0);
        std::wstring result(size - 1, 0);
        MultiByteToWideChar(CP_UTF8, 0, str.c_str(), -1, &result[0], size);
        return result;
    }

    // Get last Windows error as string
    inline std::wstring GetLastErrorString() {
        DWORD error = GetLastError();
        if (error == 0) return L"No error";

        LPWSTR buffer = nullptr;
        FormatMessageW(
            FORMAT_MESSAGE_ALLOCATE_BUFFER | FORMAT_MESSAGE_FROM_SYSTEM | FORMAT_MESSAGE_IGNORE_INSERTS,
            nullptr, error, MAKELANGID(LANG_NEUTRAL, SUBLANG_DEFAULT),
            (LPWSTR)&buffer, 0, nullptr);

        std::wstring message = buffer ? buffer : L"Unknown error";
        LocalFree(buffer);
        return message;
    }

    // Format MAC address
    inline std::string FormatMacAddress(const BYTE* mac, size_t length) {
        std::ostringstream oss;
        for (size_t i = 0; i < length; ++i) {
            if (i > 0) oss << ":";
            oss << std::hex << std::setw(2) << std::setfill('0') << (int)mac[i];
        }
        return oss.str();
    }

    // Format IP address from sockaddr
    inline std::string FormatIpAddress(const sockaddr* addr) {
        char buffer[INET6_ADDRSTRLEN] = {};
        if (addr->sa_family == AF_INET) {
            inet_ntop(AF_INET, &((sockaddr_in*)addr)->sin_addr, buffer, sizeof(buffer));
        } else if (addr->sa_family == AF_INET6) {
            inet_ntop(AF_INET6, &((sockaddr_in6*)addr)->sin6_addr, buffer, sizeof(buffer));
        }
        return std::string(buffer);
    }

    // Logging utility
    enum class LogLevel {
        Info,
        Warning,
        Error,
        Debug
    };

    inline void Log(LogLevel level, const std::string& message) {
        const char* levelStr = "";
        switch (level) {
            case LogLevel::Info: levelStr = "INFO"; break;
            case LogLevel::Warning: levelStr = "WARN"; break;
            case LogLevel::Error: levelStr = "ERROR"; break;
            case LogLevel::Debug: levelStr = "DEBUG"; break;
        }

        auto now = std::chrono::system_clock::now();
        auto time = std::chrono::system_clock::to_time_t(now);
        
        char timeStr[32];
        struct tm timeInfo;
        localtime_s(&timeInfo, &time);
        strftime(timeStr, sizeof(timeStr), "%Y-%m-%d %H:%M:%S", &timeInfo);

        std::ostringstream oss;
        oss << "[" << timeStr << "] [" << levelStr << "] " << message << std::endl;
        
        OutputDebugStringA(oss.str().c_str());
        
        // Also write to file
        static std::mutex logMutex;
        std::lock_guard<std::mutex> lock(logMutex);
        std::ofstream logFile("NetworkAdapterRouter.log", std::ios::app);
        if (logFile.is_open()) {
            logFile << oss.str();
        }
    }

    // Secure zero memory
    inline void SecureZeroMemory(void* ptr, size_t size) {
        volatile char* p = static_cast<volatile char*>(ptr);
        while (size--) {
            *p++ = 0;
        }
    }
}

// Error codes
enum class ErrorCode {
    Success = 0,
    AdapterNotFound,
    AdapterNotActive,
    BindFailed,
    ConnectionFailed,
    ProxyStartFailed,
    ConfigLoadFailed,
    ConfigSaveFailed,
    EncryptionFailed,
    DecryptionFailed,
    WebView2InitFailed,
    InvalidParameter,
    UnknownError
};

// Result type for operations
template<typename T>
struct Result {
    ErrorCode error;
    T value;
    std::string message;

    bool IsSuccess() const { return error == ErrorCode::Success; }
    operator bool() const { return IsSuccess(); }
};

// Specialization for void operations
template<>
struct Result<void> {
    ErrorCode error;
    std::string message;

    bool IsSuccess() const { return error == ErrorCode::Success; }
    operator bool() const { return IsSuccess(); }
};
