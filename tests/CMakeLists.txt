# Test executables

# Test adapter enumeration
add_executable(test_adapter_enum
    test_adapter_enum.cpp
    ../src/AdapterManager.cpp
)

target_link_libraries(test_adapter_enum PRIVATE
    iphlpapi
    setupapi
    cfgmgr32
    ws2_32
)

# Test socket binding
add_executable(test_socket_binding
    test_socket_binding.cpp
    ../src/AdapterManager.cpp
    ../src/SocketBinder.cpp
)

target_link_libraries(test_socket_binding PRIVATE
    iphlpapi
    setupapi
    cfgmgr32
    ws2_32
)

# Test HTTP client
add_executable(test_http_client
    test_http_client.cpp
    ../src/AdapterManager.cpp
    ../src/HttpClient.cpp
)

target_link_libraries(test_http_client PRIVATE
    CURL::libcurl
    OpenSSL::SSL
    OpenSSL::Crypto
    iphlpapi
    setupapi
    cfgmgr32
    ws2_32
)

# Test proxy server
add_executable(test_proxy
    test_proxy.cpp
    ../src/AdapterManager.cpp
    ../src/SocketBinder.cpp
    ../src/ProxyServer.cpp
)

target_link_libraries(test_proxy PRIVATE
    iphlpapi
    setupapi
    cfgmgr32
    ws2_32
)

# Copy tests to bin directory
install(TARGETS 
    test_adapter_enum
    test_socket_binding
    test_http_client
    test_proxy
    RUNTIME DESTINATION bin
)
