using NLog;
using NLog.Config;
using NLog.Targets;
using StereoVisionYOLO.Views;

namespace clear_interface_YOLO.Utilities
{
    public static class LoggerService
    {
        private static readonly Logger _logger = LogManager.GetCurrentClassLogger();
        private static IMainView _view;

        public static void Configure(IMainView view = null)
        {
            _view = view;
            var config = new LoggingConfiguration();

            var fileTarget = new FileTarget("logfile")
            {
                FileName = "${basedir}/logs/stereovision.log",
                Layout = "${longdate}|${level:uppercase=true}|${message}${exception:format=ToString}",
                ArchiveAboveSize = 10485760,
                MaxArchiveFiles = 5
            };

            config.AddRule(LogLevel.Debug, LogLevel.Fatal, fileTarget);
            LogManager.Configuration = config;
        }

        public static void LogError(Exception ex, string message)
        {
            _logger.Error(ex, message);
            if (_view != null)
            {
                string logMessage = $"[ОШИБКА] {DateTime.Now:yyyy-MM-dd HH:mm:ss} | {message}: {ex.Message}";
                _view.ShowDebugInfo(logMessage);
            }
        }

        public static void LogWarning(string message)
        {
            _logger.Warn(message);
            if (_view != null)
            {
                string logMessage = $"[ПРЕДУПРЕЖДЕНИЕ] {DateTime.Now:yyyy-MM-dd HH:mm:ss} | {message}";
                _view.ShowDebugInfo(logMessage);
            }
        }

        public static void LogInfo(string message)
        {
            _logger.Info(message);
            if (_view != null)
            {
                string logMessage = $"[ИНФО] {DateTime.Now:yyyy-MM-dd HH:mm:ss} | {message}";
                _view.ShowDebugInfo(logMessage);
            }
        }
    }
}