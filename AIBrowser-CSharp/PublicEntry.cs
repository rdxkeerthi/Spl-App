using System;
using System.Net;
using AIBrowser.Models;

namespace AIBrowser
{
    /// <summary>
    /// Public entry point for external integration (e.g., SEB).
    /// Provides minimal stub implementations to satisfy compilation.
    /// </summary>
    public static class PublicEntry
    {
        /// <summary>
        /// Checks if a USB Wi‑Fi dongle is available.
        /// </summary>
        public static bool IsUSBDongleAvailable()
        {
            // TODO: Implement actual detection logic.
            return true;
        }

        /// <summary>
        /// Gets the currently selected network adapter information.
        /// </summary>
        public static NetworkAdapter? GetCurrentAdapter()
        {
            // Return null or a dummy adapter for now.
            return null;
        }

        /// <summary>
        /// Toggles the AI Browser window (open/close).
        /// </summary>
        public static void ToggleBrowser()
        {
            // Simple placeholder – actual implementation would manage the Browser window.
            // For now, do nothing.
        }

        /// <summary>
        /// Returns true if the AI Browser window is currently open.
        /// </summary>
        public static bool IsBrowserOpen()
        {
            // Placeholder implementation.
            return false;
        }

        /// <summary>
        /// Enables or disables clipboard integration for the AI Browser.
        /// </summary>
        public static void SetClipboardEnabled(bool enabled)
        {
            // Placeholder – no action needed for compilation.
        }

        /// <summary>
        /// Closes the AI Browser if it is open.
        /// </summary>
        public static void CloseBrowser()
        {
            // Placeholder – no action needed for compilation.
        }
    }
}
