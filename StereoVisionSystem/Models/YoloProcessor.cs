using clear_interface_YOLO.Utilities;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using OpenCvSharp;
using SkiaSharp;
using System.Drawing.Imaging;
using YoloDotNet;
using YoloDotNet.Enums;
using YoloDotNet.Models;

namespace StereoVisionYOLO.Models
{
    public sealed class YoloProcessor : IDisposable
    {
        private readonly Yolo _yolo;
        private readonly SessionOptions _sessionOptions;
        private readonly bool _useCuda;
        private const float ConfidenceThreshold = 0.3f;
        private bool _disposed;

        public YoloProcessor(string modelPath)
        {
            if (string.IsNullOrWhiteSpace(modelPath))
                throw new ArgumentException("Путь к модели не может быть пустым");

            try
            {
                _useCuda = AppConfig.UseCuda && IsCudaAvailable();
                LoggerService.LogInfo($"Инициализация YOLO с CUDA: {_useCuda}");

                _sessionOptions = new SessionOptions
                {
                    GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL
                };

                if (_useCuda)
                {
                    try
                    {
                        _sessionOptions.AppendExecutionProvider_CUDA(0);
                        _sessionOptions.EnableMemoryPattern = true;
                        _sessionOptions.EnableProfiling = false;
                        LoggerService.LogInfo("Провайдер CUDA успешно инициализирован");
                    }
                    catch (Exception ex)
                    {
                        LoggerService.LogWarning($"Не удалось инициализировать CUDA: {ex.Message}. Переход на CPU.");
                        _useCuda = false;
                    }
                }

                if (!_useCuda)
                {
                    _sessionOptions.AppendExecutionProvider_CPU(0);
                    LoggerService.LogInfo("Используется провайдер CPU");
                }

                _yolo = new Yolo(new YoloOptions
                {
                    OnnxModel = modelPath,
                    Cuda = _useCuda,
                    GpuId = 0,
                    PrimeGpu = _useCuda
                });

                LoggerService.LogInfo("Процессор YOLO успешно инициализирован");
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, "Не удалось инициализировать процессор YOLO");
                Dispose();
                throw;
            }
        }

        private bool IsCudaAvailable()
        {
            try
            {
                var sessionOptions = new SessionOptions();
                sessionOptions.AppendExecutionProvider_CUDA(0);
                sessionOptions.Dispose();
                LoggerService.LogInfo("CUDA доступен на этой системе");
                return true;
            }
            catch (Exception ex)
            {
                LoggerService.LogWarning($"CUDA недоступен: {ex.Message}");
                return false;
            }
        }

        public (Bitmap image, List<ObjectDetection> detections, PointF? center) ProcessFrame(Bitmap image)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(YoloProcessor));
            if (image == null) return (null, new List<ObjectDetection>(), null);

            Bitmap formattedImage = null;
            SKBitmap skBitmap = null;
            try
            {
                formattedImage = EnsurePixelFormat(image);
                skBitmap = ConvertToSKBitmap(formattedImage);
                using var skImage = SKImage.FromBitmap(skBitmap);

                var results = _yolo.RunObjectDetection(skImage, confidence: ConfidenceThreshold);
                var (resultImage, center) = DrawDetectionsWithCenter(formattedImage, results.ToList());

                return (resultImage, results.ToList(), center);
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, "Ошибка обработки кадра с YOLO");
                return (null, new List<ObjectDetection>(), null);
            }
            finally
            {
                skBitmap?.Dispose();
                if (!ReferenceEquals(formattedImage, image))
                    formattedImage?.Dispose();
            }
        }

        private (Bitmap image, PointF? center) DrawDetectionsWithCenter(Bitmap source, List<ObjectDetection> detections)
        {
            PointF? center = null;
            if (source == null) return (null, null);

            var output = (Bitmap)source.Clone();
            try
            {
                using (var g = Graphics.FromImage(output))
                using (var pen = new Pen(Color.Red, 2))
                using (var font = new Font("Arial", 12))
                {
                    if (detections?.Count > 0)
                    {
                        var detection = detections[0];
                        var rect = new RectangleF(
                            detection.BoundingBox.Left,
                            detection.BoundingBox.Top,
                            detection.BoundingBox.Width,
                            detection.BoundingBox.Height);

                        g.DrawRectangle(pen, Rectangle.Round(rect));

                        center = new PointF(
                            rect.X + rect.Width / 2,
                            rect.Y + rect.Height / 2);

                        int crossSize = 15;
                        g.DrawLine(Pens.Lime,
                            (int)(center.Value.X - crossSize), (int)center.Value.Y,
                            (int)(center.Value.X + crossSize), (int)center.Value.Y);
                        g.DrawLine(Pens.Lime,
                            (int)center.Value.X, (int)(center.Value.Y - crossSize),
                            (int)center.Value.X, (int)(center.Value.Y + crossSize));

                        g.DrawString($"X:{center.Value.X:F1} Y:{center.Value.Y:F1}",
                            font, Brushes.Cyan, center.Value.X + 10, center.Value.Y - 20);

                        g.DrawString($"{detection.Label.Name} ({detection.Confidence:P1})",
                            font, Brushes.Red, rect.X, rect.Y - 20);
                    }
                }
                return (output, center);
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, "Ошибка отрисовки объектов на изображении");
                output?.Dispose();
                throw;
            }
        }

        private Bitmap EnsurePixelFormat(Bitmap image)
        {
            if (image.PixelFormat == PixelFormat.Format32bppArgb)
                return image;

            var converted = new Bitmap(image.Width, image.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(converted))
            {
                g.DrawImage(image, 0, 0);
            }
            return converted;
        }

        private SKBitmap ConvertToSKBitmap(Bitmap bitmap)
        {
            var skBitmap = new SKBitmap(bitmap.Width, bitmap.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
            var bitmapData = bitmap.LockBits(
                new Rectangle(0, 0, bitmap.Width, bitmap.Height),
                ImageLockMode.ReadOnly,
                PixelFormat.Format32bppArgb);

            try
            {
                unsafe
                {
                    Buffer.MemoryCopy(
                        (void*)bitmapData.Scan0,
                        (void*)skBitmap.GetPixels(),
                        bitmapData.Stride * bitmap.Height,
                        bitmapData.Stride * bitmap.Height);
                }
                return skBitmap;
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, "Ошибка преобразования Bitmap в SKBitmap");
                skBitmap?.Dispose();
                throw;
            }
            finally
            {
                bitmap.UnlockBits(bitmapData);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;

            try
            {
                _yolo?.Dispose();
                _sessionOptions?.Dispose();
                LoggerService.LogInfo("Процессор YOLO успешно освобожден");
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, "Ошибка освобождения процессора YOLO");
            }
            finally
            {
                _disposed = true;
                GC.SuppressFinalize(this);
            }
        }
    }
}