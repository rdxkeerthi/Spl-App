using System;
using System.IO;
using System.Text;

namespace UsbOnlyAIBrowser.Services
{
    public static class Logging
    {
        private static readonly object _lock = new();
        public static string LogRoot { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UsbOnlyAIBrowser", "logs");
        public static string LogFile { get; } = Path.Combine(LogRoot, $"log_{DateTime.Now:yyyyMMdd}.txt");

        public static void Info(string message) => Write("INFO", message);
        public static void Error(string message, Exception? ex = null) => Write("ERROR", message + (ex != null ? "\n" + ex : string.Empty));

        private static void Write(string level, string message)
        {
            try
            {
                Directory.CreateDirectory(LogRoot);
                var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}\n";
                lock (_lock)
                {
                    File.AppendAllText(LogFile, line, Encoding.UTF8);
                }
            }
            catch { }
        }
    }
}
