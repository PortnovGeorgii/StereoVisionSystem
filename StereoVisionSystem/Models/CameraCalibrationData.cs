using Emgu.CV;
using Emgu.CV.CvEnum;
using Emgu.CV.Util;
using System.Runtime.InteropServices;
using System.Text;

namespace StereoVisionYOLO.Models
{
    public class CameraCalibrationData : IDisposable
    {
        public Mat CameraMatrixLeft { get; private set; } = new Mat();
        public Mat DistCoeffsLeft { get; private set; } = new Mat();
        public Mat CameraMatrixRight { get; private set; } = new Mat();
        public Mat DistCoeffsRight { get; private set; } = new Mat();
        public Mat R { get; private set; } = new Mat();
        public Mat T { get; private set; } = new Mat();
        public Mat R1 { get; private set; } = new Mat();
        public Mat R2 { get; private set; } = new Mat();
        public Mat P1 { get; private set; } = new Mat();
        public Mat P2 { get; private set; } = new Mat();
        public Mat Q { get; private set; } = new Mat();
        public Rectangle ValidRoiLeft { get; private set; }
        public Rectangle ValidRoiRight { get; private set; }
        public int ResolutionWidth { get; private set; }
        public int ResolutionHeight { get; private set; }
        private bool _disposed;

        public double Baseline
        {
            get
            {
                if (T.IsEmpty) return 0;
                using Mat t64f = new();
                T.ConvertTo(t64f, DepthType.Cv64F);
                var tData = new double[3];
                Marshal.Copy(t64f.DataPointer, tData, 0, 3);
                return Math.Sqrt(tData[0] * tData[0] + tData[1] * tData[1] + tData[2] * tData[2]);
            }
        }

        public double FocalLength
        {
            get
            {
                if (CameraMatrixLeft.IsEmpty) return 0;

                using Mat cameraMatrix64f = new Mat();
                CameraMatrixLeft.ConvertTo(cameraMatrix64f, DepthType.Cv64F);
                var matrixData = new double[9];
                Marshal.Copy(cameraMatrix64f.DataPointer, matrixData, 0, 9);
                return (matrixData[0] + matrixData[4]) / 2.0;
            }
        }

        public static CameraCalibrationData LoadFromFile(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Файл калибровки не найден", filePath);

            using (var fs = new FileStorage(filePath, FileStorage.Mode.Read))
            {
                if (!fs.IsOpened)
                    throw new Exception("Не удалось открыть файл калибровки");

                var data = new CameraCalibrationData();

                try
                {
                    data.CameraMatrixLeft = ReadRequiredMat(fs, "cameraMatrixLeft");
                    data.DistCoeffsLeft = ReadRequiredMat(fs, "distCoeffsLeft");
                    data.CameraMatrixRight = ReadRequiredMat(fs, "cameraMatrixRight");
                    data.DistCoeffsRight = ReadRequiredMat(fs, "distCoeffsRight");
                    data.R = ReadRequiredMat(fs, "R");
                    data.T = ReadRequiredMat(fs, "T");
                    data.R1 = ReadRequiredMat(fs, "R1");
                    data.R2 = ReadRequiredMat(fs, "R2");
                    data.P1 = ReadRequiredMat(fs, "P1");
                    data.P2 = ReadRequiredMat(fs, "P2");
                    data.Q = ReadRequiredMat(fs, "Q");

                    data.ResolutionWidth = fs["resolution_width"].ReadInt();
                    data.ResolutionHeight = fs["resolution_height"].ReadInt();

                    data.ValidRoiLeft = ReadRect(fs["validRoiLeft"]);
                    data.ValidRoiRight = ReadRect(fs["validRoiRight"]);

                    data.Validate();
                    return data;
                }
                catch
                {
                    data.Dispose();
                    throw;
                }
            }
        }

        private static Mat ReadRequiredMat(FileStorage fs, string name)
        {
            var mat = new Mat();
            fs[name].ReadMat(mat);
            if (mat.IsEmpty)
                throw new InvalidDataException($"Матрица '{name}' пуста или отсутствует");
            return mat;
        }

        private static Rectangle ReadRect(FileNode node)
        {
            if (node.IsEmpty)
                return Rectangle.Empty;

            using (var vec = new VectorOfInt())
            {
                node.ReadDouble(vec);
                if (vec.Size != 4)
                    return Rectangle.Empty;

                return new Rectangle(vec.ToArray()[0], vec.ToArray()[1], vec.ToArray()[2], vec.ToArray()[3]);
            }
        }

        private void Validate()
        {
            if (CameraMatrixLeft.IsEmpty || CameraMatrixRight.IsEmpty ||
                P1.IsEmpty || P2.IsEmpty || Q.IsEmpty)
            {
                throw new InvalidDataException("Отсутствуют необходимые матрицы калибровки");
            }

            if (Q.Rows != 4 || Q.Cols != 4)
                throw new InvalidDataException("Матрица Q должна быть 4x4");

            if (R.Rows != 3 || R.Cols != 3)
                throw new InvalidDataException("Матрица R должна быть 3x3");

            if (T.Rows != 3 || T.Cols != 1)
                throw new InvalidDataException("Матрица T должна быть 3x1");

            if (ValidRoiLeft.X < 0 || ValidRoiLeft.Y < 0 ||
                ValidRoiLeft.Right > ResolutionWidth || ValidRoiLeft.Bottom > ResolutionHeight)
                throw new InvalidDataException("Левая область интереса выходит за границы изображения");

            if (ValidRoiRight.X < 0 || ValidRoiRight.Y < 0 ||
                ValidRoiRight.X + ValidRoiRight.Width > ResolutionWidth || ValidRoiRight.Y + ValidRoiRight.Height > ResolutionHeight)
                throw new InvalidDataException("Правая область интереса выходит за границы изображения");

            if (ResolutionWidth <= 0 || ResolutionHeight <= 0)
                throw new InvalidDataException("Недопустимые значения разрешения");
        }

        public string GetCalibrationInfo()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Разрешение: {ResolutionWidth}x{ResolutionHeight}");
            sb.AppendLine($"База: {Baseline:F3} м");
            sb.AppendLine($"Фокусное расстояние: {FocalLength:F2} px");
            sb.AppendLine($"Левая область интереса: {ValidRoiLeft}");
            sb.AppendLine($"Правая область интереса: {ValidRoiRight}");

            if (!Q.IsEmpty && Q.Rows == 4 && Q.Cols == 4)
            {
                var qData = new double[16];
                Marshal.Copy(Q.DataPointer, qData, 0, 16);
                sb.AppendLine("Матрица Q:");
                sb.AppendLine($"{qData[0],10:F4} {qData[1],10:F4} {qData[2],10:F4} {qData[3],10:F4}");
                sb.AppendLine($"{qData[4],10:F4} {qData[5],10:F4} {qData[6],10:F4} {qData[7],10:F4}");
                sb.AppendLine($"{qData[8],10:F4} {qData[9],10:F4} {qData[10],10:F4} {qData[11],10:F4}");
                sb.AppendLine($"{qData[12],10:F4} {qData[13],10:F4} {qData[14],10:F4} {qData[15],10:F4}");
            }

            return sb.ToString();
        }

        public void Dispose()
        {
            if (_disposed) return;

            CameraMatrixLeft?.Dispose();
            DistCoeffsLeft?.Dispose();
            CameraMatrixRight?.Dispose();
            DistCoeffsRight?.Dispose();
            R?.Dispose();
            T?.Dispose();
            R1?.Dispose();
            R2?.Dispose();
            P1?.Dispose();
            P2?.Dispose();
            Q?.Dispose();

            _disposed = true;
            GC.SuppressFinalize(this);
        }
    }
}