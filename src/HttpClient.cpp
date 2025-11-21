#include "HttpClient.h"

bool HttpClient::s_curlInitialized = false;

HttpClient::HttpClient(const AdapterInfo& adapterInfo)
    : m_adapterInfo(adapterInfo) {
    
    if (!s_curlInitialized) {
        Utils::Log(Utils::LogLevel::Warning, "libcurl not initialized, initializing now");
        InitializeCurl();
    }
    
    Utils::Log(Utils::LogLevel::Info, 
        "HttpClient created for adapter: " + Utils::WideToUtf8(adapterInfo.friendlyName));
}

HttpClient::~HttpClient() {
}

Result<std::string> HttpClient::Get(
    const std::string& url,
    const std::map<std::string, std::string>& headers) {
    
    return PerformRequest(url, "GET", "", headers);
}

Result<std::string> HttpClient::Post(
    const std::string& url,
    const std::string& body,
    const std::map<std::string, std::string>& headers) {
    
    return PerformRequest(url, "POST", body, headers);
}

Result<std::string> HttpClient::GetPublicIp() {
    Utils::Log(Utils::LogLevel::Info, "Fetching public IP address");
    
    // Try multiple services for reliability
    std::vector<std::string> services = {
        "https://api.ipify.org",
        "https://ifconfig.me/ip",
        "https://icanhazip.com"
    };
    
    for (const auto& service : services) {
        auto result = Get(service);
        if (result.IsSuccess() && !result.value.empty()) {
            // Trim whitespace
            std::string ip = result.value;
            ip.erase(ip.find_last_not_of(" \n\r\t") + 1);
            
            Utils::Log(Utils::LogLevel::Info, "Public IP: " + ip);
            return Result<std::string>{ErrorCode::Success, ip, "Success"};
        }
    }
    
    return Result<std::string>{
        ErrorCode::ConnectionFailed,
        "",
        "Failed to fetch public IP from all services"
    };
}

Result<std::string> HttpClient::PerformRequest(
    const std::string& url,
    const std::string& method,
    const std::string& body,
    const std::map<std::string, std::string>& headers) {
    
    Utils::Log(Utils::LogLevel::Debug, method + " " + url);
    
    CURL* curl = curl_easy_init();
    if (!curl) {
        return Result<std::string>{
            ErrorCode::UnknownError,
            "",
            "Failed to initialize CURL handle"
        };
    }
    
    std::string responseBody;
    CURLcode res;
    
    // Set URL
    curl_easy_setopt(curl, CURLOPT_URL, url.c_str());
    
    // CRITICAL: Bind to specific interface using adapter's IP address
    // This is the key to routing traffic through the selected adapter
    curl_easy_setopt(curl, CURLOPT_INTERFACE, m_adapterInfo.ipv4Address.c_str());
    
    // Set method
    if (method == "POST") {
        curl_easy_setopt(curl, CURLOPT_POST, 1L);
        curl_easy_setopt(curl, CURLOPT_POSTFIELDS, body.c_str());
    } else if (method == "GET") {
        curl_easy_setopt(curl, CURLOPT_HTTPGET, 1L);
    }
    
    // Set headers
    struct curl_slist* headerList = nullptr;
    for (const auto& [key, value] : headers) {
        std::string header = key + ": " + value;
        headerList = curl_slist_append(headerList, header.c_str());
    }
    if (headerList) {
        curl_easy_setopt(curl, CURLOPT_HTTPHEADER, headerList);
    }
    
    // Set write callback
    curl_easy_setopt(curl, CURLOPT_WRITEFUNCTION, WriteCallback);
    curl_easy_setopt(curl, CURLOPT_WRITEDATA, &responseBody);
    
    // SSL verification
    curl_easy_setopt(curl, CURLOPT_SSL_VERIFYPEER, 1L);
    curl_easy_setopt(curl, CURLOPT_SSL_VERIFYHOST, 2L);
    
    // Follow redirects
    curl_easy_setopt(curl, CURLOPT_FOLLOWLOCATION, 1L);
    curl_easy_setopt(curl, CURLOPT_MAXREDIRS, 5L);
    
    // Timeout
    curl_easy_setopt(curl, CURLOPT_TIMEOUT, 30L);
    curl_easy_setopt(curl, CURLOPT_CONNECTTIMEOUT, 10L);
    
    // User agent
    curl_easy_setopt(curl, CURLOPT_USERAGENT, "NetworkAdapterRouter/1.0");
    
    // Perform request
    res = curl_easy_perform(curl);
    
    // Check for errors
    if (res != CURLE_OK) {
        std::string errorMsg = "CURL error: " + std::string(curl_easy_strerror(res));
        Utils::Log(Utils::LogLevel::Error, errorMsg);
        
        if (headerList) {
            curl_slist_free_all(headerList);
        }
        curl_easy_cleanup(curl);
        
        return Result<std::string>{
            ErrorCode::ConnectionFailed,
            "",
            errorMsg
        };
    }
    
    // Get HTTP response code
    long httpCode = 0;
    curl_easy_getinfo(curl, CURLINFO_RESPONSE_CODE, &httpCode);
    
    Utils::Log(Utils::LogLevel::Debug, 
        "HTTP " + std::to_string(httpCode) + " - " + 
        std::to_string(responseBody.size()) + " bytes");
    
    // Cleanup
    if (headerList) {
        curl_slist_free_all(headerList);
    }
    curl_easy_cleanup(curl);
    
    // Check HTTP status
    if (httpCode < 200 || httpCode >= 300) {
        return Result<std::string>{
            ErrorCode::ConnectionFailed,
            responseBody,
            "HTTP error: " + std::to_string(httpCode)
        };
    }
    
    return Result<std::string>{
        ErrorCode::Success,
        responseBody,
        "Success"
    };
}

size_t HttpClient::WriteCallback(void* contents, size_t size, size_t nmemb, void* userp) {
    size_t totalSize = size * nmemb;
    std::string* response = static_cast<std::string*>(userp);
    response->append(static_cast<char*>(contents), totalSize);
    return totalSize;
}

Result<void> HttpClient::InitializeCurl() {
    if (s_curlInitialized) {
        return Result<void>{ErrorCode::Success, "libcurl already initialized"};
    }
    
    Utils::Log(Utils::LogLevel::Info, "Initializing libcurl");
    
    CURLcode res = curl_global_init(CURL_GLOBAL_ALL);
    if (res != CURLE_OK) {
        std::string errorMsg = "curl_global_init failed: " + 
                              std::string(curl_easy_strerror(res));
        Utils::Log(Utils::LogLevel::Error, errorMsg);
        return Result<void>{ErrorCode::UnknownError, errorMsg};
    }
    
    s_curlInitialized = true;
    Utils::Log(Utils::LogLevel::Info, "libcurl initialized successfully");
    
    return Result<void>{ErrorCode::Success, "libcurl initialized"};
}

void HttpClient::CleanupCurl() {
    if (s_curlInitialized) {
        Utils::Log(Utils::LogLevel::Info, "Cleaning up libcurl");
        curl_global_cleanup();
        s_curlInitialized = false;
    }
}
