cmake_minimum_required(VERSION 3.20)
project(NetworkAdapterRouter VERSION 1.0.0 LANGUAGES CXX)

# Set C++ standard
set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)

# Set output directories
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY ${CMAKE_BINARY_DIR}/bin)
set(CMAKE_LIBRARY_OUTPUT_DIRECTORY ${CMAKE_BINARY_DIR}/lib)
set(CMAKE_ARCHIVE_OUTPUT_DIRECTORY ${CMAKE_BINARY_DIR}/lib)

# Platform check
if(NOT WIN32)
    message(FATAL_ERROR "This project is Windows-only")
endif()

# Architecture check
if(NOT CMAKE_SIZEOF_VOID_P EQUAL 8)
    message(WARNING "This project is designed for x64. You are building for a different architecture.")
endif()

# Find dependencies via vcpkg
find_package(CURL REQUIRED)
find_package(OpenSSL REQUIRED)
find_package(nlohmann_json REQUIRED)

# WebView2 SDK - must be installed separately or via NuGet
# Download from: https://www.nuget.org/packages/Microsoft.Web.WebView2
set(WEBVIEW2_INCLUDE_DIR "${CMAKE_SOURCE_DIR}/packages/Microsoft.Web.WebView2/build/native/include" 
    CACHE PATH "Path to WebView2 include directory")
set(WEBVIEW2_LIB_DIR "${CMAKE_SOURCE_DIR}/packages/Microsoft.Web.WebView2/build/native/${CMAKE_VS_PLATFORM_NAME}" 
    CACHE PATH "Path to WebView2 library directory")

# Include directories
include_directories(
    ${CMAKE_SOURCE_DIR}/src
    ${WEBVIEW2_INCLUDE_DIR}
)

# Source files
set(SOURCES
    src/main.cpp
    src/AdapterManager.cpp
    src/ConfigManager.cpp
    src/SocketBinder.cpp
    src/HttpClient.cpp
    src/ProxyServer.cpp
    src/SecurityManager.cpp
    src/MainWindow.cpp
    src/WebView2Manager.cpp
    src/DiagnosticsManager.cpp
)

set(HEADERS
    src/AdapterManager.h
    src/ConfigManager.h
    src/SocketBinder.h
    src/HttpClient.h
    src/ProxyServer.h
    src/SecurityManager.h
    src/MainWindow.h
    src/WebView2Manager.h
    src/DiagnosticsManager.h
    src/Common.h
)

# Main executable
add_executable(NetworkAdapterRouter WIN32 ${SOURCES} ${HEADERS})

# Link libraries
target_link_libraries(NetworkAdapterRouter PRIVATE
    CURL::libcurl
    OpenSSL::SSL
    OpenSSL::Crypto
    nlohmann_json::nlohmann_json
    iphlpapi      # IP Helper API
    ws2_32        # Winsock
    setupapi      # SetupAPI for device enumeration
    cfgmgr32      # Configuration Manager
    advapi32      # Registry and DPAPI
    crypt32       # Cryptography API
    comctl32      # Common Controls
    ole32         # COM
    oleaut32      # COM Automation
    shlwapi       # Shell API
    "${WEBVIEW2_LIB_DIR}/WebView2LoaderStatic.lib"
)

# Compiler flags
if(MSVC)
    target_compile_options(NetworkAdapterRouter PRIVATE
        /W4           # Warning level 4
        /WX-          # Don't treat warnings as errors (WebView2 headers may have warnings)
        /permissive-  # Standards conformance
        /Zc:__cplusplus  # Enable __cplusplus macro
        /MP           # Multi-processor compilation
        /EHsc         # Exception handling
        /utf-8        # UTF-8 source and execution charset
    )
    
    # Define Windows version (Windows 10+)
    target_compile_definitions(NetworkAdapterRouter PRIVATE
        _WIN32_WINNT=0x0A00
        WINVER=0x0A00
        NTDDI_VERSION=0x0A000000
        UNICODE
        _UNICODE
        WIN32_LEAN_AND_MEAN
        NOMINMAX
    )
    
    # Runtime library
    set_property(TARGET NetworkAdapterRouter PROPERTY
        MSVC_RUNTIME_LIBRARY "MultiThreaded$<$<CONFIG:Debug>:Debug>DLL")
endif()

# Tests subdirectory
add_subdirectory(tests)

# Installation
install(TARGETS NetworkAdapterRouter
    RUNTIME DESTINATION bin
)

# Copy WebView2Loader.dll if using dynamic linking
if(EXISTS "${WEBVIEW2_LIB_DIR}/WebView2Loader.dll")
    install(FILES "${WEBVIEW2_LIB_DIR}/WebView2Loader.dll"
        DESTINATION bin
    )
endif()
