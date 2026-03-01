using System;
using System.IO.Ports;
using clear_interface_YOLO.Utilities;

namespace StereoVisionYOLO.Utilities
{
    public sealed class ServoController : IDisposable
    {
        private SerialPort _serialPort;
        private readonly string _portName;
        private bool _disposed;
        private const int NeutralAngle = 90;
        private const float ServoSensitivity = 0.1f;
        private bool _isInitialized;

        public bool IsConnected => _serialPort != null && _serialPort.IsOpen;
        public bool IsInitialized => _isInitialized;

        public ServoController(string portName)
        {
            _portName = portName;
            LoggerService.LogInfo($"Контроллер сервопривода создан для порта {portName}");
        }

        public bool Initialize()
        {
            if (_isInitialized) return true;

            try
            {
                _serialPort = new SerialPort(_portName, 9600)
                {
                    DtrEnable = true,
                    ReadTimeout = 500,
                    WriteTimeout = 500
                };

                _serialPort.Open();
                _isInitialized = true;
                LoggerService.LogInfo($"Подключено к Arduino на порту {_portName}");
                ResetServo();
                return true;
            }
            catch (Exception ex)
            {
                LoggerService.LogWarning($"Не удалось подключиться к Arduino на порту {_portName}: {ex.Message}");
                _serialPort?.Dispose();
                _serialPort = null;
                return false;
            }
        }

        public void UpdateServoAngle(float centerX, int frameWidth)
        {
            if (_disposed) return;

            if (!_isInitialized)
            {
                LoggerService.LogInfo("Попытка инициализации сервопривода...");
                if (!Initialize())
                {
                    LoggerService.LogWarning("Сервопривод недоступен");
                    return;
                }
            }

            if (!_serialPort.IsOpen)
            {
                LoggerService.LogWarning("Порт не открыт");
                return;
            }

            try
            {
                float frameCenter = frameWidth / 2.0f;
                float deviation = centerX - frameCenter;
                float angleAdjustment = -deviation * ServoSensitivity;
                int currentAngle = NeutralAngle + (int)angleAdjustment;

                currentAngle = Math.Clamp(currentAngle, 0, 180);

                _serialPort.WriteLine(currentAngle.ToString());
                LoggerService.LogInfo($"Угол сервопривода установлен на {currentAngle}° (centerX: {centerX:F1}, отклонение: {deviation:F1})");
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, "Ошибка отправки угла сервопривода");
                _isInitialized = false;
                try { _serialPort?.Close(); } catch { }
            }
        }

        public void ResetServo()
        {
            if (_disposed || !_isInitialized || !_serialPort.IsOpen) return;

            try
            {
                _serialPort.WriteLine(NeutralAngle.ToString());
                LoggerService.LogInfo($"Сервопривод сброшен в нейтральное положение ({NeutralAngle}°)");
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, "Ошибка сброса сервопривода");
                _isInitialized = false;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;

            try
            {
                if (_serialPort != null && _serialPort.IsOpen)
                {
                    ResetServo();
                    _serialPort.Close();
                    LoggerService.LogInfo("Порт закрыт");
                }
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, "Ошибка закрытия порта");
            }
            finally
            {
                _serialPort?.Dispose();
                _disposed = true;
                GC.SuppressFinalize(this);
            }
        }
    }
}