using Emgu.CV;
using Emgu.CV.CvEnum;
using System.Drawing.Imaging;
using clear_interface_YOLO.Utilities;
using System.Threading.Tasks;
using System.Diagnostics;

namespace StereoVisionYOLO.Models
{
    public sealed class CameraManager : IDisposable
    {
        private class CameraContext : IDisposable
        {
            public VideoCapture Capture { get; private set; }
            public Mat FrameBuffer { get; } = new Mat();
            public bool SupportsAutoFocus { get; private set; }
            public bool SupportsExposure { get; private set; }
            public int DeviceIndex { get; }
            public bool IsInitialized { get; private set; }
            private readonly object _lock = new object();

            public CameraContext(int index)
            {
                DeviceIndex = index;
            }

            public bool Initialize()
            {
                lock (_lock)
                {
                    if (IsInitialized) return true;

                    try
                    {
                        Capture = new VideoCapture(DeviceIndex, VideoCapture.API.DShow);
                        if (!Capture.IsOpened)
                        {
                            LoggerService.LogWarning($"Не удалось открыть камеру {DeviceIndex}");
                            return false;
                        }

                        SupportsAutoFocus = CheckPropertySupport(Capture, CapProp.Autofocus);
                        SupportsExposure = CheckPropertySupport(Capture, CapProp.Exposure);
                        IsInitialized = true;
                        LoggerService.LogInfo($"Камера {DeviceIndex} успешно инициализирована");
                        return true;
                    }
                    catch (Exception ex)
                    {
                        LoggerService.LogError(ex, $"Ошибка инициализации камеры {DeviceIndex}");
                        Capture?.Dispose();
                        Capture = null;
                        return false;
                    }
                }
            }

            private bool CheckPropertySupport(VideoCapture capture, CapProp prop)
            {
                try
                {
                    double value = capture.Get(prop);
                    return !double.IsNaN(value) && !double.IsInfinity(value);
                }
                catch
                {
                    return false;
                }
            }

            public async Task<bool> ReadFrameAsync()
            {
                if (!IsInitialized && !Initialize())
                    return false;

                lock (_lock)
                {
                    try
                    {
                        return Capture.Read(FrameBuffer);
                    }
                    catch (Exception ex)
                    {
                        LoggerService.LogError(ex, $"Ошибка чтения кадра с камеры {DeviceIndex}");
                        return false;
                    }
                }
            }

            public void Dispose()
            {
                lock (_lock)
                {
                    Capture?.Dispose();
                    FrameBuffer?.Dispose();
                    IsInitialized = false;
                }
            }
        }

        private readonly CameraContext _leftCamera;
        private readonly CameraContext _rightCamera;
        private bool _disposed;
        private Mat _leftFrameCache;
        private Mat _rightFrameCache;
        private readonly Stopwatch _captureTimer = new Stopwatch();

        public bool SupportsAutoFocus => _leftCamera.IsInitialized && _rightCamera.IsInitialized &&
                                         _leftCamera.SupportsAutoFocus && _rightCamera.SupportsAutoFocus;
        public bool SupportsExposure => _leftCamera.IsInitialized && _rightCamera.IsInitialized &&
                                        _leftCamera.SupportsExposure && _rightCamera.SupportsExposure;
        public bool IsInitialized => _leftCamera.IsInitialized && _rightCamera.IsInitialized;

        public CameraManager()
        {
            try
            {
                _leftCamera = new CameraContext(0);
                _rightCamera = new CameraContext(1);
                _leftFrameCache = new Mat();
                _rightFrameCache = new Mat();

                LoggerService.LogInfo($"Менеджер камер создан. Статус инициализации: {IsInitialized}");
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, "Ошибка при создании менеджера камер");
            }
        }

        public bool InitializeCameras()
        {
            bool leftSuccess = _leftCamera.Initialize();
            bool rightSuccess = _rightCamera.Initialize();

            if (leftSuccess && rightSuccess)
            {
                ConfigureCameras();
                LoggerService.LogInfo("Обе камеры успешно инициализированы");
                return true;
            }
            else
            {
                LoggerService.LogWarning($"Камеры инициализированы частично. Левая: {leftSuccess}, Правая: {rightSuccess}");
                return false;
            }
        }

        private void ConfigureCameras()
        {
            if (!_leftCamera.IsInitialized || !_rightCamera.IsInitialized)
                return;

            SetCameraProperty(_leftCamera.Capture, CapProp.FrameWidth, AppConfig.CameraWidth);
            SetCameraProperty(_rightCamera.Capture, CapProp.FrameWidth, AppConfig.CameraWidth);
            SetCameraProperty(_leftCamera.Capture, CapProp.FrameHeight, AppConfig.CameraHeight);
            SetCameraProperty(_rightCamera.Capture, CapProp.FrameHeight, AppConfig.CameraHeight);

            if (SupportsAutoFocus)
            {
                SetCameraProperty(_leftCamera.Capture, CapProp.Autofocus, 1);
                SetCameraProperty(_rightCamera.Capture, CapProp.Autofocus, 1);
            }
            if (SupportsExposure)
            {
                SetCameraProperty(_leftCamera.Capture, CapProp.AutoExposure, 0);
                SetCameraProperty(_rightCamera.Capture, CapProp.AutoExposure, 0);
            }
        }

        public void SetExposure(int exposure)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(CameraManager));
            if (!_leftCamera.IsInitialized || !_rightCamera.IsInitialized)
            {
                LoggerService.LogWarning("Камеры не инициализированы");
                return;
            }
            if (!SupportsExposure)
            {
                LoggerService.LogWarning("Регулировка экспозиции не поддерживается камерами");
                return;
            }

            double exposureValue = exposure / 5.0;
            SetCameraProperty(_leftCamera.Capture, CapProp.AutoExposure, 0);
            SetCameraProperty(_rightCamera.Capture, CapProp.AutoExposure, 0);
            bool leftSuccess = SetCameraProperty(_leftCamera.Capture, CapProp.Exposure, exposureValue);
            bool rightSuccess = SetCameraProperty(_rightCamera.Capture, CapProp.Exposure, exposureValue);

            if (leftSuccess && rightSuccess)
                LoggerService.LogInfo($"Экспозиция установлена на {exposureValue:F2} для обеих камер");
            else
                LoggerService.LogWarning("Не удалось установить экспозицию для одной или обеих камер");
        }

        public void SetAutoFocus(bool enabled)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(CameraManager));
            if (!_leftCamera.IsInitialized || !_rightCamera.IsInitialized)
            {
                LoggerService.LogWarning("Камеры не инициализированы");
                return;
            }
            if (!SupportsAutoFocus)
            {
                LoggerService.LogWarning("Автофокус не поддерживается камерами");
                return;
            }

            bool leftSuccess = SetCameraProperty(_leftCamera.Capture, CapProp.Autofocus, enabled ? 1 : 0);
            bool rightSuccess = SetCameraProperty(_rightCamera.Capture, CapProp.Autofocus, enabled ? 1 : 0);

            if (leftSuccess && rightSuccess)
                LoggerService.LogInfo($"Автофокус {(enabled ? "включен" : "выключен")} для обеих камер");
            else
                LoggerService.LogWarning("Не удалось установить автофокус для одной или обеих камер");
        }

        private bool SetCameraProperty(VideoCapture camera, CapProp property, double value)
        {
            try
            {
                bool success = camera.Set(property, value);
                if (!success)
                    LoggerService.LogWarning($"Не удалось установить свойство камеры {property} на {value}");
                return success;
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, $"Ошибка установки свойства камеры {property} на {value}");
                return false;
            }
        }

        public async Task<(Bitmap left, Bitmap right)> CaptureFramesAsync()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(CameraManager));

            if (!_leftCamera.IsInitialized || !_rightCamera.IsInitialized)
            {
                LoggerService.LogWarning("Камеры не инициализированы. Попытка инициализации...");
                if (!InitializeCameras())
                {
                    return (null, null);
                }
            }

            _captureTimer.Restart();

            var leftTask = _leftCamera.ReadFrameAsync();
            var rightTask = _rightCamera.ReadFrameAsync();
            await Task.WhenAll(leftTask, rightTask);

            bool leftSuccess = leftTask.Result;
            bool rightSuccess = rightTask.Result;

            if (!leftSuccess || _leftCamera.FrameBuffer.IsEmpty || !rightSuccess || _rightCamera.FrameBuffer.IsEmpty)
            {
                LoggerService.LogWarning($"Не удалось захватить кадры. Левая: {leftSuccess}, Правая: {rightSuccess}");
                return (null, null);
            }

            _captureTimer.Stop();
            LoggerService.LogInfo($"Время захвата кадров: {_captureTimer.ElapsedMilliseconds} мс");

            Bitmap leftBmp = null;
            Bitmap rightBmp = null;
            try
            {
                Ensure3ChannelFormat(_leftCamera.FrameBuffer, _leftFrameCache);
                Ensure3ChannelFormat(_rightCamera.FrameBuffer, _rightFrameCache);

                leftBmp = MatToBitmap(_leftFrameCache);
                rightBmp = MatToBitmap(_rightFrameCache);

                if (leftBmp == null || rightBmp == null)
                {
                    leftBmp?.Dispose();
                    rightBmp?.Dispose();
                    LoggerService.LogWarning("Ошибка преобразования кадров в Bitmap");
                    return (null, null);
                }

                return (leftBmp, rightBmp);
            }
            catch (Exception ex)
            {
                leftBmp?.Dispose();
                rightBmp?.Dispose();
                LoggerService.LogError(ex, "Ошибка обработки захваченных кадров");
                return (null, null);
            }
        }

        private void Ensure3ChannelFormat(Mat source, Mat destination)
        {
            if (source.IsEmpty) return;

            try
            {
                switch (source.NumberOfChannels)
                {
                    case 1:
                        CvInvoke.CvtColor(source, destination, ColorConversion.Gray2Bgr);
                        break;
                    case 3:
                        source.CopyTo(destination);
                        break;
                    case 4:
                        CvInvoke.CvtColor(source, destination, ColorConversion.Bgra2Bgr);
                        break;
                    default:
                        source.CopyTo(destination);
                        break;
                }

                if (destination.Depth != DepthType.Cv8U)
                    destination.ConvertTo(destination, DepthType.Cv8U);
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, "Ошибка преобразования формата изображения");
                throw;
            }
        }

        private Bitmap MatToBitmap(Mat mat)
        {
            if (mat.IsEmpty || mat.Width <= 0 || mat.Height <= 0)
                return null;

            Bitmap bitmap = null;
            try
            {
                bitmap = new Bitmap(mat.Width, mat.Height, PixelFormat.Format24bppRgb);
                BitmapData bmpData = bitmap.LockBits(
                    new Rectangle(0, 0, bitmap.Width, bitmap.Height),
                    ImageLockMode.WriteOnly,
                    PixelFormat.Format24bppRgb);

                using (Mat outputMat = new Mat(mat.Height, mat.Width, DepthType.Cv8U, 3, bmpData.Scan0, bmpData.Stride))
                {
                    mat.CopyTo(outputMat);
                }

                bitmap.UnlockBits(bmpData);
                return bitmap;
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, "Ошибка преобразования Mat в Bitmap");
                bitmap?.Dispose();
                return null;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;

            _leftCamera?.Dispose();
            _rightCamera?.Dispose();
            _leftFrameCache?.Dispose();
            _rightFrameCache?.Dispose();
            _disposed = true;
            GC.SuppressFinalize(this);
            LoggerService.LogInfo("Менеджер камер освобожден");
        }
    }
}