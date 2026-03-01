using clear_interface_YOLO.Utilities;
using Emgu.CV;
using Emgu.CV.CvEnum;
using System;
using System.Runtime.InteropServices;

namespace StereoVisionYOLO.Utilities
{
    public static class MatExtensions
    {
        /// <summary>
        /// Преобразует одномерный массив double в матрицу Mat.
        /// </summary>
        public static Mat ToMat(this double[] array, int rows, int cols)
        {
            if (array == null || array.Length != rows * cols)
                throw new ArgumentException("Размер массива не соответствует указанным размерам матрицы");

            try
            {
                Mat mat = new Mat(rows, cols, DepthType.Cv64F, 1);
                Marshal.Copy(array, 0, mat.DataPointer, array.Length);
                return mat;
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, "Ошибка преобразования одномерного массива в Mat");
                throw;
            }
        }

        /// <summary>
        /// Преобразует двумерный массив double в матрицу Mat.
        /// </summary>
        public static Mat ToMat(this double[,] array)
        {
            if (array == null)
                throw new ArgumentNullException(nameof(array));

            try
            {
                int rows = array.GetLength(0);
                int cols = array.GetLength(1);
                Mat mat = new Mat(rows, cols, DepthType.Cv64F, 1);

                // Преобразуем двумерный массив в одномерный для копирования
                double[] flatArray = new double[rows * cols];
                for (int i = 0; i < rows; i++)
                {
                    for (int j = 0; j < cols; j++)
                    {
                        flatArray[i * cols + j] = array[i, j];
                    }
                }

                // Копируем данные в Mat
                Marshal.Copy(flatArray, 0, mat.DataPointer, flatArray.Length);

                return mat;
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, "Ошибка преобразования двумерного массива в Mat");
                throw;
            }
        }

        /// <summary>
        /// Преобразует матрицу Mat в одномерный массив double.
        /// </summary>
        public static double[] ToArray(this Mat mat)
        {
            if (mat == null || mat.IsEmpty)
                throw new ArgumentException("Матрица пуста или не инициализирована");

            try
            {
                double[] array = new double[mat.Rows * mat.Cols];
                Marshal.Copy(mat.DataPointer, array, 0, array.Length);
                return array;
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, "Ошибка преобразования Mat в массив");
                throw;
            }
        }
    }
}