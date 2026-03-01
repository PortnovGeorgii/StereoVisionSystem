using System.Configuration;
using System.IO;
using clear_interface_YOLO.Utilities;

namespace clear_interface_YOLO.Utilities
{
    public static class AppConfig
    {
        private static string _yoloModelPath;
        private static string _calibrationPath;
        private static string _logoImage;

        public static void SetYoloModelPath(string path)
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                _yoloModelPath = path;
                UpdateConfig("YoloModelPath", path);
                LoggerService.LogInfo($"Путь к модели YOLO установлен: {path}");
            }
            else
            {
                LoggerService.LogWarning($"Недействительный путь к модели YOLO: {path}");
                _yoloModelPath = null;
            }
        }

        public static void SetCalibrationPath(string path)
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                _calibrationPath = path;
                UpdateConfig("CalibrationPath", path);
                LoggerService.LogInfo($"Путь к файлу калибровки установлен: {path}");
            }
            else
            {
                LoggerService.LogWarning($"Недействительный путь к файлу калибровки: {path}");
                _calibrationPath = null;
            }
        }

        public static void SetLogoImage(string path)
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                _logoImage = path;
                UpdateConfig("LogoImage", path);
                LoggerService.LogInfo($"Путь к логотипу установлен: {path}");
            }
            else
            {
                LoggerService.LogWarning($"Недействительный путь к логотипу: {path}");
                _logoImage = null;
            }
        }

        public static void SetCameraResolution(int width, int height)
        {
            UpdateConfig("CameraWidth", width.ToString());
            UpdateConfig("CameraHeight", height.ToString());
            LoggerService.LogInfo($"Разрешение камер установлено: {width}x{height}");
        }

        public static void SetServoPort(string port)
        {
            UpdateConfig("ServoPort", port);
            LoggerService.LogInfo($"Порт сервопривода установлен: {port}");
        }

        private static void UpdateConfig(string key, string value)
        {
            try
            {
                var config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                if (config.AppSettings.Settings[key] == null)
                    config.AppSettings.Settings.Add(key, value);
                else
                    config.AppSettings.Settings[key].Value = value;
                config.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection("appSettings");
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, $"Ошибка сохранения конфигурации для ключа {key}");
            }
        }

        public static string CalibrationPath
        {
            get
            {
                if (!string.IsNullOrEmpty(_calibrationPath) && File.Exists(_calibrationPath))
                    return _calibrationPath;

                string defaultPath = ConfigurationManager.AppSettings["CalibrationPath"];
                if (!string.IsNullOrEmpty(defaultPath) && File.Exists(defaultPath))
                {
                    LoggerService.LogInfo($"Используется путь к файлу калибровки: {defaultPath}");
                    return defaultPath;
                }
                return null;
            }
        }

        public static string YoloModelPath
        {
            get
            {
                if (!string.IsNullOrEmpty(_yoloModelPath) && File.Exists(_yoloModelPath))
                    return _yoloModelPath;

                string defaultPath = ConfigurationManager.AppSettings["YoloModelPath"];
                if (!string.IsNullOrEmpty(defaultPath) && File.Exists(defaultPath))
                {
                    LoggerService.LogInfo($"Используется путь к модели YOLO: {defaultPath}");
                    return defaultPath;
                }
                return null;
            }
        }

        public static string logoImage
        {
            get
            {
                if (!string.IsNullOrEmpty(_logoImage) && File.Exists(_logoImage))
                    return _logoImage;

                string defaultPath = ConfigurationManager.AppSettings["LogoImage"];
                if (!string.IsNullOrEmpty(defaultPath) && File.Exists(defaultPath))
                {
                    LoggerService.LogInfo($"Используется путь к логотипу: {defaultPath}");
                    return defaultPath;
                }
                return null;
            }
        }

        public static string ServoPort
        {
            get
            {
                string port = ConfigurationManager.AppSettings["ServoPort"] ?? "COM5";
                LoggerService.LogInfo($"Используется порт сервопривода: {port}");
                return port;
            }
        }

        public static int CameraWidth
        {
            get
            {
                string width = ConfigurationManager.AppSettings["CameraWidth"];
                return int.TryParse(width, out int result) ? result : 1280;
            }
        }

        public static int CameraHeight
        {
            get
            {
                string height = ConfigurationManager.AppSettings["CameraHeight"];
                return int.TryParse(height, out int result) ? result : 720;
            }
        }

        public static int ExposureMin =>
            int.Parse(ConfigurationManager.AppSettings["ExposureMin"] ?? "-100");

        public static int ExposureMax =>
            int.Parse(ConfigurationManager.AppSettings["ExposureMax"] ?? "100");

        public static bool UseCuda =>
            bool.Parse(ConfigurationManager.AppSettings["UseCuda"] ?? "true");

        public static int MaxFps =>
            int.Parse(ConfigurationManager.AppSettings["MaxFps"] ?? "60");
    }
}