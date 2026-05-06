using System;
using System.IO;
using System.Threading;

namespace AutoBot
{
    public enum LogLevel
    {
        Debug,
        Info,
        Warning,
        Error,
        Critical
    }

    public class Logger : IDisposable
    {
        private static Logger? _instance;
        public static Logger Instance => _instance ??= new Logger();

        private readonly string _logPath;
        private readonly StreamWriter _writer;
        private readonly SemaphoreSlim _semaphore = new(1, 1);
        private bool _disposed;

        private Logger()
        {
            string logDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AutoBot", "Logs");
            
            Directory.CreateDirectory(logDir);
            
            string date = DateTime.Now.ToString("yyyy-MM-dd");
            _logPath = Path.Combine(logDir, $"autobot_{date}.log");
            
            _writer = new StreamWriter(_logPath, append: true);
            _writer.AutoFlush = true;
        }

        public static void Log(string message, LogLevel level = LogLevel.Info)
        {
            Instance.WriteLog(message, level);
        }

        public static void Debug(string message) => Log(message, LogLevel.Debug);
        public static void Info(string message) => Log(message, LogLevel.Info);
        public static void Warning(string message) => Log(message, LogLevel.Warning);
        public static void Error(string message) => Log(message, LogLevel.Error);
        public static void Critical(string message) => Log(message, LogLevel.Critical);

        private void WriteLog(string message, LogLevel level)
        {
            try
            {
                _semaphore.Wait();
                string logLine = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level}] {message}";
                _writer.WriteLine(logLine);
            }
            finally
            {
                _semaphore.Release();
            }
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _writer?.Dispose();
                _semaphore?.Dispose();
                _disposed = true;
            }
        }
    }
}