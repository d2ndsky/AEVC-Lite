using System;
using System.IO;

namespace AEVC.Core.Services
{
    public static class Logger
    {
        private static string _logPath;

        static Logger()
        {
            try
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string logDir = Path.Combine(appData, "AEVC", "logs");
                if (!Directory.Exists(logDir)) Directory.CreateDirectory(logDir);
                _logPath = Path.Combine(logDir, "aevc_core.log");
            }
            catch
            {
                // Fallback to a temp file if AppData is inaccessible for some reason
                _logPath = Path.Combine(Path.GetTempPath(), "aevc_core_fallback.log");
            }
        }

        public static void Log(string message)
        {
            try
            {
                string log = $"[{DateTime.Now:HH:mm:ss.fff}] {message}{Environment.NewLine}";
                File.AppendAllText(_logPath, log);
            }
            catch { }
        }
    }
}
