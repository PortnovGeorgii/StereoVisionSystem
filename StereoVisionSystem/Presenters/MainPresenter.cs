using clear_interface_YOLO.Utilities;
using StereoVisionYOLO.Models;
using StereoVisionYOLO.Views;
using System.Runtime.InteropServices;
using System.Text;
using OpenCvSharp;
using StereoVisionYOLO.Utilities;

namespace StereoVisionYOLO.Presenters
{
    public sealed class MainPresenter : IDisposable
    {
        private readonly IMainView _view;
        private CameraManager _cameraManager;
        private YoloProcessor _yoloProcessor;
        private ServoController _servoController;
        private CameraCalibrationData _calibrationData;
        private readonly object _processingLock = new object();
        private bool _isProcessing;
        private bool _disposed;
        private Bitmap _logo;
        private bool _modelLoaded;

        public MainPresenter(IMainView view)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));

            try
            {
                _cameraManager = new CameraManager();
                _servoController = new ServoController(AppConfig.ServoPort);
                _logo = LoadLogoImage();
                using (var logoCopyLeft = new Bitmap(_logo))
                using (var logoCopyRight = new Bitmap(_logo))
                {
                    _view.DisplayFrame(logoCopyLeft, logoCopyRight);
                }
                _view.DisplayStatus("Система готова. Подключите камеры и настройте параметры.");
                SubscribeEvents();
                _view.SetCameraControlsState(false);
                _view.SetAutoFocusEnabled(false);
                _view.SetInitializeCamerasButtonState(true);
                InitializeSettings();
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, "Ошибка при создании презентера");
                throw;
            }
        }

        private void InitializeSettings()
        {
            try
            {
                if (!string.IsNullOrEmpty(AppConfig.CalibrationPath) && File.Exists(AppConfig.CalibrationPath))
                {
                    _calibrationData = CameraCalibrationData.LoadFromFile(AppConfig.CalibrationPath);
                    LoggerService.LogInfo("Данные калибровки загружены при инициализации");
                }

                if (!string.IsNullOrEmpty(AppConfig.YoloModelPath) && File.Exists(AppConfig.YoloModelPath))
                {
                    _yoloProcessor = new YoloProcessor(AppConfig.YoloModelPath);
                    _modelLoaded = true;
                    LoggerService.LogInfo("Модель YOLO загружена при инициализации");
                }

                UpdateControlsState();
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, "Ошибка инициализации настроек");
                _view.ShowMessage($"Ошибка инициализации настроек:\n{ex.Message}");
            }
        }

        private void UpdateControlsState()
        {
            bool canStart = _calibrationData != null && _modelLoaded && _cameraManager.IsInitialized;
            _view.SetCameraControlsState(canStart);

            if (_cameraManager.IsInitialized)
            {
                _view.SetAutoFocusEnabled(_cameraManager.SupportsAutoFocus);
            }
        }

        public bool InitializeCameras()
        {
            try
            {
                bool result = _cameraManager.InitializeCameras();
                if (result)
                {
                    _view.ShowMessage("Камеры успешно инициализированы");
                    UpdateControlsState();
                }
                else
                {
                    _view.ShowMessage("Не удалось инициализировать камеры. Проверьте подключение.");
                }
                return result;
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, "Ошибка инициализации камер");
                _view.ShowMessage($"Ошибка инициализации камер: {ex.Message}");
                return false;
            }
        }

        public string VerifySystemState()
        {
            var sb = new StringBuilder();

            try
            {
                if (_cameraManager.IsInitialized)
                {
                    var (left, right) = _cameraManager.CaptureFramesAsync().GetAwaiter().GetResult();
                    sb.AppendLine($"Камеры: {(left != null && right != null ? "Работают" : "Ошибка")}");
                    left?.Dispose();
                    right?.Dispose();
                }
                else
                {
                    sb.AppendLine("Камеры: Не инициализированы");
                }
            }
            catch (Exception ex)
            {
                sb.AppendLine($"Ошибка камер: {ex.Message}");
            }

            sb.AppendLine($"Модель YOLO: {(_yoloProcessor != null ? "Загружена" : "Не загружена")}");
            sb.AppendLine($"Сервопривод: {(_servoController.IsInitialized ? "Подключен" : "Не подключен")}");
            sb.AppendLine($"Автофокус поддерживается: {(_cameraManager.IsInitialized ? _cameraManager.SupportsAutoFocus.ToString() : "Н/Д")}");
            sb.AppendLine($"Регулировка экспозиции поддерживается: {(_cameraManager.IsInitialized ? _cameraManager.SupportsExposure.ToString() : "Н/Д")}");

            if (_calibrationData == null)
            {
                sb.AppendLine("Калибровка: Не загружена");
            }
            else
            {
                sb.AppendLine($"Калибровка: Загружена (база {_calibrationData.Baseline:F3} м)");
                sb.AppendLine($"Разрешение: {_calibrationData.ResolutionWidth}x{_calibrationData.ResolutionHeight}");
                sb.AppendLine($"Матрица Q: {(_calibrationData.Q.IsEmpty ? "Недействительна" : "Действительна")}");
            }

            return sb.ToString();
        }

        public void TestDistanceCalculation()
        {
            if (_calibrationData == null)
            {
                _view.ShowMessage("Данные калибровки не загружены");
                return;
            }

            PointF leftTest1 = new PointF(320.0f, 240.0f);
            PointF rightTest1 = new PointF(300.0f, 240.0f);
            var distance1 = CalculatePreciseDistance(leftTest1, rightTest1);

            PointF leftTest2 = new PointF(320.0f, 240.0f);
            PointF rightTest2 = new PointF(220.0f, 240.0f);
            var distance2 = CalculatePreciseDistance(leftTest2, rightTest2);

            PointF leftTest3 = new PointF(320.0f, 240.0f);
            PointF rightTest3 = new PointF(300.0f, 260.0f);
            var distance3 = CalculatePreciseDistance(leftTest3, rightTest3);

            var result = new StringBuilder();
            result.AppendLine("=== Тест расчета расстояния ===");
            result.AppendLine($"Тест 1 (диспаратность 20px): {distance1?.ToString("F3") ?? "Ошибка"} м");
            result.AppendLine($"Тест 2 (диспаратность 100px): {distance2?.ToString("F3") ?? "Ошибка"} м");
            result.AppendLine($"Тест 3 (вертикальное смещение 20px): {distance3?.ToString("F3") ?? "Ошибка"} м");
            result.AppendLine();
            result.AppendLine(_calibrationData.GetCalibrationInfo());

            _view.ShowMessage(result.ToString());
        }

        public double? CalculatePreciseDistance(PointF leftPoint, PointF rightPoint)
        {
            lock (_processingLock)
            {
                if (_calibrationData == null || _calibrationData.Q.IsEmpty)
                    return null;
            }

            try
            {
                double[] q = new double[16];
                Marshal.Copy(_calibrationData.Q.DataPointer, q, 0, 16);

                double cx = -q[3];
                double cy = -q[7];
                double f = q[11];
                double baseline = 1.0 / q[14];

                double xLeft = leftPoint.X - cx;
                double xRight = rightPoint.X - cx;
                double yLeft = leftPoint.Y - cy;
                double yRight = rightPoint.Y - cy;

                if (Math.Abs(yLeft - yRight) > 40.0)
                {
                    LoggerService.LogWarning($"Вертикальное смещение: {Math.Abs(yLeft - yRight)}px");
                    return null;
                }

                double subpixelDisparity = Math.Abs(xLeft - xRight);
                double distance = (f * baseline) / subpixelDisparity;

                LoggerService.LogInfo($"Субпиксельный расчет: " +
                    $"f={f:F2}px, база={baseline:F4}м, " +
                    $"диспаратность={subpixelDisparity:F2}px, расстояние={distance:F3}м");

                return distance;
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, "Ошибка расчета точного расстояния");
                return null;
            }
        }

        private async Task ProcessStereoFrame()
        {
            try
            {
                LoggerService.LogInfo("Обработка стереокадра");
                var (leftFrame, rightFrame) = await _cameraManager.CaptureFramesAsync();
                if (leftFrame == null || rightFrame == null)
                {
                    LoggerService.LogWarning("Не удалось захватить кадры");
                    return;
                }

                using (leftFrame)
                using (rightFrame)
                {
                    var (leftOutput, leftDetections, leftCenter) = _yoloProcessor.ProcessFrame(leftFrame);
                    var (rightOutput, rightDetections, rightCenter) = _yoloProcessor.ProcessFrame(rightFrame);

                    using (leftOutput)
                    using (rightOutput)
                    {
                        if (leftOutput == null || rightOutput == null) return;

                        double? distance = null;
                        string status = "Ожидание объекта...";
                        string debugInfo = "";

                        if (leftDetections.Count > 0 && rightDetections.Count > 0)
                        {
                            debugInfo = $"Левая камера: {leftDetections[0].Label.Name} ({leftDetections[0].Confidence:P1})\n" +
                                       $"Правая камера: {rightDetections[0].Label.Name} ({rightDetections[0].Confidence:P1})";

                            if (leftDetections[0].Label.Name == rightDetections[0].Label.Name)
                            {
                                if (leftCenter.HasValue && rightCenter.HasValue)
                                {
                                    PointF leftCenterF = new PointF((float)leftCenter.Value.X, (float)leftCenter.Value.Y);
                                    PointF rightCenterF = new PointF((float)rightCenter.Value.X, (float)rightCenter.Value.Y);
                                    distance = CalculatePreciseDistance(leftCenterF, rightCenterF);
                                    status = distance.HasValue
                                        ? $"{leftDetections[0].Label.Name}: {distance.Value:F2} м"
                                        : "Ошибка расчета расстояния";

                                    if (leftCenter.HasValue && _servoController.IsInitialized)
                                    {
                                        _servoController.UpdateServoAngle(leftCenter.Value.X, _calibrationData.ResolutionWidth);
                                    }
                                }
                            }
                            else
                            {
                                status = "Обнаружены разные объекты";
                            }
                        }
                        else if (leftDetections.Count > 0 || rightDetections.Count > 0)
                        {
                            status = "Объект обнаружен только на одной камере";
                        }

                        _view.DisplayFrame(leftOutput, rightOutput);
                        _view.DisplayStatus(status);
                        _view.DisplayDistance(distance);
                        _view.ShowDebugInfo(debugInfo);
                    }
                }
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, "Ошибка обработки стереокадра");
                _view.ShowMessage($"Ошибка: {ex.Message}");
            }
        }

        private Bitmap LoadLogoImage()
        {
            try
            {
                var logoPath = AppConfig.logoImage;
                if (!string.IsNullOrEmpty(logoPath) && File.Exists(logoPath))
                    return new Bitmap(logoPath);

                var bmp = new Bitmap(640, 480);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Black);
                    using (var font = new Font("Arial", 24))
                    {
                        g.DrawString("СтереоЗрение YOLO", font, Brushes.White, 50, 200);
                    }
                }
                return bmp;
            }
            catch
            {
                return new Bitmap(640, 480);
            }
        }

        private void SubscribeEvents()
        {
            _view.OpenSettings += OnOpenSettings;
            _view.LoadCalibration += OnLoadCalibration;
            _view.ProcessFrame += OnProcessFrame;
            _view.StopProcessing += OnStopProcessing;
            _view.ExposureChanged += OnExposureChanged;
            _view.AutoFocusChanged += OnAutoFocusChanged;
            _view.RunDiagnostics += OnRunDiagnostics;
            _view.SelectModel += OnSelectModel;
            _view.InitializeCameras += OnInitializeCameras;
        }

        private void UnsubscribeEvents()
        {
            _view.OpenSettings -= OnOpenSettings;
            _view.LoadCalibration -= OnLoadCalibration;
            _view.ProcessFrame -= OnProcessFrame;
            _view.StopProcessing -= OnStopProcessing;
            _view.ExposureChanged -= OnExposureChanged;
            _view.AutoFocusChanged -= OnAutoFocusChanged;
            _view.RunDiagnostics -= OnRunDiagnostics;
            _view.SelectModel -= OnSelectModel;
            _view.InitializeCameras -= OnInitializeCameras;
        }

        private void OnOpenSettings(object sender, EventArgs e)
        {
            if (_disposed) return;

            using var settingsForm = new SettingsForm();
            settingsForm.SettingsChanged += (s, settings) =>
            {
                try
                {
                    lock (_processingLock) _isProcessing = false;

                    AppConfig.SetCalibrationPath(settings.calibrationPath);
                    AppConfig.SetYoloModelPath(settings.modelPath);
                    AppConfig.SetLogoImage(settings.logoPath);
                    AppConfig.SetServoPort(settings.comPort);

                    var resolutionParts = settings.resolution.Split('x');
                    int width = int.Parse(resolutionParts[0]);
                    int height = int.Parse(resolutionParts[1]);
                    AppConfig.SetCameraResolution(width, height);

                    _calibrationData?.Dispose();
                    _yoloProcessor?.Dispose();
                    _cameraManager?.Dispose();
                    _servoController?.Dispose();
                    _logo?.Dispose();

                    _cameraManager = new CameraManager();
                    _servoController = new ServoController(AppConfig.ServoPort);
                    _logo = LoadLogoImage();

                    if (!string.IsNullOrEmpty(AppConfig.CalibrationPath) && File.Exists(AppConfig.CalibrationPath))
                    {
                        _calibrationData = CameraCalibrationData.LoadFromFile(AppConfig.CalibrationPath);
                        LoggerService.LogInfo("Данные калибровки загружены");
                        _view.ShowMessage($"Калибровка загружена!\nБаза: {_calibrationData.Baseline:F3} м");
                    }

                    if (!string.IsNullOrEmpty(AppConfig.YoloModelPath) && File.Exists(AppConfig.YoloModelPath))
                    {
                        _yoloProcessor = new YoloProcessor(AppConfig.YoloModelPath);
                        _modelLoaded = true;
                        LoggerService.LogInfo("Модель YOLO загружена");
                        _view.ShowMessage($"Модель загружена: {Path.GetFileName(AppConfig.YoloModelPath)}");
                    }

                    UpdateControlsState();
                    _view.SetInitializeCamerasButtonState(true);

                    using (var logoCopyLeft = new Bitmap(_logo))
                    using (var logoCopyRight = new Bitmap(_logo))
                    {
                        _view.DisplayFrame(logoCopyLeft, logoCopyRight);
                    }
                    _view.DisplayStatus("Настройки обновлены");
                }
                catch (Exception ex)
                {
                    LoggerService.LogError(ex, "Ошибка применения настроек");
                    _view.ShowMessage($"Ошибка применения настроек:\n{ex.Message}");
                    _view.SetCameraControlsState(false);
                }
            };
            settingsForm.ShowDialog();
        }

        private void OnInitializeCameras(object sender, EventArgs e)
        {
            InitializeCameras();
        }

        private void OnSelectModel(object sender, string modelPath)
        {
            if (_disposed) return;

            try
            {
                LoggerService.LogInfo($"Попытка загрузки модели YOLO: {modelPath}");

                _yoloProcessor?.Dispose();
                AppConfig.SetYoloModelPath(modelPath);
                _yoloProcessor = new YoloProcessor(modelPath);
                _modelLoaded = true;

                LoggerService.LogInfo("Модель YOLO успешно загружена");
                _view.ShowMessage($"Модель загружена: {Path.GetFileName(modelPath)}");

                UpdateControlsState();
            }
            catch (Exception ex)
            {
                _modelLoaded = false;
                _yoloProcessor?.Dispose();
                _yoloProcessor = null;
                LoggerService.LogError(ex, "Ошибка загрузки модели YOLO");
                _view.ShowMessage($"Ошибка загрузки модели:\n{ex.Message}");
                _view.SetCameraControlsState(false);
            }
        }

        private void OnRunDiagnostics(object sender, EventArgs e)
        {
            _view.ShowDebugInfo(VerifySystemState());
            TestDistanceCalculation();
        }

        private void OnAutoFocusChanged(object sender, bool enabled)
        {
            if (_disposed) return;
            try
            {
                _cameraManager.SetAutoFocus(enabled);
                _view.ShowMessage($"Автофокус {(enabled ? "включен" : "выключен")}");
            }
            catch (Exception ex)
            {
                _view.ShowMessage($"Ошибка автофокуса: {ex.Message}");
            }
        }

        private void OnExposureChanged(object sender, int exposure)
        {
            if (_disposed) return;
            try
            {
                _cameraManager.SetExposure(exposure);
            }
            catch (Exception ex)
            {
                _view.ShowMessage($"Ошибка установки экспозиции: {ex.Message}");
            }
        }

        private void OnLoadCalibration(object sender, EventArgs e)
        {
            if (_disposed) return;

            try
            {
                using var dialog = new OpenFileDialog
                {
                    Filter = "Файлы калибровки (*.yaml;*.yml)|*.yaml;*.yml|Все файлы (*.*)|*.*",
                    Title = "Выберите файл калибровки",
                    CheckFileExists = true,
                    CheckPathExists = true,
                    RestoreDirectory = true
                };

                LoggerService.LogInfo("Открытие диалога выбора файла калибровки");

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    LoggerService.LogInfo($"Выбран файл: {dialog.FileName}");

                    _calibrationData?.Dispose();

                    try
                    {
                        _calibrationData = CameraCalibrationData.LoadFromFile(dialog.FileName);
                        LoggerService.LogInfo("Данные калибровки успешно загружены");
                        LoggerService.LogInfo(_calibrationData.GetCalibrationInfo());

                        _view.ShowMessage($"Калибровка загружена!\nБаза: {_calibrationData.Baseline:F3} м");

                        UpdateControlsState();

                        TestDistanceCalculation();
                    }
                    catch (Exception ex)
                    {
                        _calibrationData = null;
                        LoggerService.LogError(ex, "Ошибка загрузки калибровки");
                        _view.ShowMessage($"Ошибка загрузки калибровки:\n{ex.Message}");
                        _view.SetCameraControlsState(false);
                    }
                }
                else
                {
                    LoggerService.LogInfo("Выбор файла калибровки отменен");
                }
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, "Ошибка в диалоге калибровки");
                _view.ShowMessage($"Непредвиденная ошибка:\n{ex.Message}");
            }
        }

        private void OnProcessFrame(object sender, EventArgs e)
        {
            lock (_processingLock)
            {
                if (_isProcessing || _disposed || _calibrationData == null || !_modelLoaded)
                {
                    if (_calibrationData == null)
                        _view.ShowMessage("Сначала загрузите калибровку");
                    else if (!_modelLoaded)
                        _view.ShowMessage("Сначала загрузите модель YOLO");
                    return;
                }

                if (!_cameraManager.IsInitialized)
                {
                    _view.ShowMessage("Камеры не подключены или не инициализированы");
                    return;
                }

                _isProcessing = true;
            }

            _view.SetProcessingState(true);

            Task.Run(async () =>
            {
                try
                {
                    while (true)
                    {
                        lock (_processingLock)
                        {
                            if (!_isProcessing || _disposed) break;
                        }

                        await ProcessStereoFrame();
                        await Task.Delay(30);
                    }
                }
                finally
                {
                    lock (_processingLock) _isProcessing = false;
                    _view.SetProcessingState(false);
                }
            });
        }

        private void OnStopProcessing(object sender, EventArgs e)
        {
            lock (_processingLock) _isProcessing = false;
            using (var logoCopyLeft = new Bitmap(_logo))
            using (var logoCopyRight = new Bitmap(_logo))
            {
                _view.DisplayFrame(logoCopyLeft, logoCopyRight);
            }
            _view.DisplayStatus("Система остановлена");
            _view.DisplayDistance(null);
            if (_servoController.IsInitialized)
            {
                _servoController.ResetServo();
            }
        }

        public void Dispose()
        {
            if (_disposed) return;

            lock (_processingLock)
            {
                _isProcessing = false;
                UnsubscribeEvents();
                _calibrationData?.Dispose();
                _cameraManager?.Dispose();
                _yoloProcessor?.Dispose();
                _servoController?.Dispose();
                _logo?.Dispose();
                _disposed = true;
            }
            GC.SuppressFinalize(this);
        }
    }
}