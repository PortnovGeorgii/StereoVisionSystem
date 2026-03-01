using StereoVisionYOLO.Presenters;
using StereoVisionYOLO.Views;
using clear_interface_YOLO.Utilities;

namespace StereoVisionYOLO
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            IMainView view = new MainForm();
            MainPresenter presenter = null;

            try
            {
                LoggerService.Configure(view);
                presenter = new MainPresenter(view);
                Application.Run((Form)view);
            }
            catch (Exception ex)
            {
                LoggerService.LogError(ex, "Критическая ошибка при запуске приложения");
                MessageBox.Show($"Критическая ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                presenter?.Dispose();
            }
        }
    }
}