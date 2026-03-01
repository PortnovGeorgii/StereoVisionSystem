using System;
using System.IO.Ports;
using System.Windows.Forms;
using clear_interface_YOLO.Utilities;

namespace StereoVisionYOLO.Views
{
    public partial class SettingsForm : Form
    {
        private TextBox _txtCalibrationPath;
        private TextBox _txtModelPath;
        private TextBox _txtLogoPath;
        private ComboBox _cmbResolution;
        private ComboBox _cmbComPort;
        private Button _btnSave;
        private Button _btnCancel;
        private Button _btnBrowseCalibration;
        private Button _btnBrowseModel;
        private Button _btnBrowseLogo;
        private ToolTip _toolTip;

        public event EventHandler<(string calibrationPath, string modelPath, string logoPath, string resolution, string comPort)> SettingsChanged;

        public SettingsForm()
        {
            InitializeForm();
            InitializeControls();
            LoadCurrentSettings();
        }

        private void InitializeForm()
        {
            this.Text = "Настройки";
            this.ClientSize = new Size(600, 400);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.FromArgb(45, 45, 48);
            this.DoubleBuffered = true;
        }

        private void InitializeControls()
        {
            _toolTip = new ToolTip
            {
                AutoPopDelay = 5000,
                InitialDelay = 1000,
                ReshowDelay = 500,
                ShowAlways = true
            };

            var lblCalibration = new Label
            {
                Text = "Калибровка:",
                ForeColor = Color.White,
                Location = new Point(20, 20),
                Size = new Size(120, 20),
                Font = new Font("Arial", 10)
            };

            _txtCalibrationPath = new TextBox
            {
                Location = new Point(150, 20),
                Size = new Size(300, 20),
                BackColor = Color.FromArgb(60, 60, 60),
                ForeColor = Color.White,
                Font = new Font("Arial", 10)
            };
            _toolTip.SetToolTip(_txtCalibrationPath, "Путь к файлу калибровки (.yaml или .yml)");

            _btnBrowseCalibration = new Button
            {
                Text = "Обзор",
                Location = new Point(460, 20),
                Size = new Size(80, 25),
                BackColor = Color.SeaGreen,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Arial", 10)
            };
            _btnBrowseCalibration.Click += BtnBrowseCalibration_Click;

            var lblModel = new Label
            {
                Text = "Модель YOLO:",
                ForeColor = Color.White,
                Location = new Point(20, 60),
                Size = new Size(120, 20),
                Font = new Font("Arial", 10)
            };

            _txtModelPath = new TextBox
            {
                Location = new Point(150, 60),
                Size = new Size(300, 20),
                BackColor = Color.FromArgb(60, 60, 60),
                ForeColor = Color.White,
                Font = new Font("Arial", 10)
            };
            _toolTip.SetToolTip(_txtModelPath, "Путь к файлу модели YOLO (.onnx)");

            _btnBrowseModel = new Button
            {
                Text = "Обзор",
                Location = new Point(460, 60),
                Size = new Size(80, 25),
                BackColor = Color.Purple,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Arial", 10)
            };
            _btnBrowseModel.Click += BtnBrowseModel_Click;

            var lblLogo = new Label
            {
                Text = "Логотип:",
                ForeColor = Color.White,
                Location = new Point(20, 100),
                Size = new Size(120, 20),
                Font = new Font("Arial", 10)
            };

            _txtLogoPath = new TextBox
            {
                Location = new Point(150, 100),
                Size = new Size(300, 20),
                BackColor = Color.FromArgb(60, 60, 60),
                ForeColor = Color.White,
                Font = new Font("Arial", 10)
            };
            _toolTip.SetToolTip(_txtLogoPath, "Путь к файлу логотипа (.png)");

            _btnBrowseLogo = new Button
            {
                Text = "Обзор",
                Location = new Point(460, 100),
                Size = new Size(80, 25),
                BackColor = Color.DodgerBlue,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Arial", 10)
            };
            _btnBrowseLogo.Click += BtnBrowseLogo_Click;

            var lblResolution = new Label
            {
                Text = "Разрешение:",
                ForeColor = Color.White,
                Location = new Point(20, 140),
                Size = new Size(120, 20),
                Font = new Font("Arial", 10)
            };

            _cmbResolution = new ComboBox
            {
                Location = new Point(150, 140),
                Size = new Size(150, 20),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(60, 60, 60),
                ForeColor = Color.White,
                Font = new Font("Arial", 10)
            };
            _cmbResolution.Items.AddRange(new[] { "640x480", "1280x720", "1920x1080", "3840x2160" });
            _toolTip.SetToolTip(_cmbResolution, "Выберите разрешение камер");

            var lblComPort = new Label
            {
                Text = "Порт Arduino:",
                ForeColor = Color.White,
                Location = new Point(20, 180),
                Size = new Size(120, 20),
                Font = new Font("Arial", 10)
            };

            _cmbComPort = new ComboBox
            {
                Location = new Point(150, 180),
                Size = new Size(150, 20),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(60, 60, 60),
                ForeColor = Color.White,
                Font = new Font("Arial", 10)
            };
            _toolTip.SetToolTip(_cmbComPort, "Выберите порт для подключения Arduino");
            LoadComPorts();

            _btnSave = new Button
            {
                Text = "Сохранить",
                Location = new Point(150, 240),
                Size = new Size(100, 40),
                BackColor = Color.SeaGreen,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Arial", 10)
            };
            _btnSave.Click += BtnSave_Click;

            _btnCancel = new Button
            {
                Text = "Отмена",
                Location = new Point(260, 240),
                Size = new Size(100, 40),
                BackColor = Color.Gray,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Arial", 10)
            };
            _btnCancel.Click += (s, e) => this.Close();

            this.Controls.AddRange(new Control[]
            {
                lblCalibration, _txtCalibrationPath, _btnBrowseCalibration,
                lblModel, _txtModelPath, _btnBrowseModel,
                lblLogo, _txtLogoPath, _btnBrowseLogo,
                lblResolution, _cmbResolution,
                lblComPort, _cmbComPort,
                _btnSave, _btnCancel
            });
        }

        private void LoadCurrentSettings()
        {
            _txtCalibrationPath.Text = AppConfig.CalibrationPath ?? "";
            _txtModelPath.Text = AppConfig.YoloModelPath ?? "";
            _txtLogoPath.Text = AppConfig.logoImage ?? "";
            _cmbResolution.SelectedItem = $"{AppConfig.CameraWidth}x{AppConfig.CameraHeight}";
            _cmbComPort.SelectedItem = AppConfig.ServoPort;
        }

        private void LoadComPorts()
        {
            _cmbComPort.Items.Clear();
            var ports = SerialPort.GetPortNames();
            if (ports.Length == 0)
            {
                _cmbComPort.Items.Add("Нет доступных портов");
                _cmbComPort.SelectedIndex = 0;
                _cmbComPort.Enabled = false;
            }
            else
            {
                _cmbComPort.Items.AddRange(ports);
                _cmbComPort.SelectedItem = AppConfig.ServoPort;
                if (_cmbComPort.SelectedItem == null && ports.Length > 0)
                    _cmbComPort.SelectedIndex = 0;
            }
        }

        private void BtnBrowseCalibration_Click(object sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                Filter = "Файлы калибровки (*.yaml;*.yml)|*.yaml;*.yml|Все файлы (*.*)|*.*",
                Title = "Выберите файл калибровки",
                CheckFileExists = true,
                CheckPathExists = true,
                RestoreDirectory = true
            };
            if (dialog.ShowDialog() == DialogResult.OK)
                _txtCalibrationPath.Text = dialog.FileName;
        }

        private void BtnBrowseModel_Click(object sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                Filter = "Файлы ONNX (*.onnx)|*.onnx|Все файлы (*.*)|*.*",
                Title = "Выберите файл модели YOLO",
                CheckFileExists = true,
                CheckPathExists = true,
                RestoreDirectory = true
            };
            if (dialog.ShowDialog() == DialogResult.OK)
                _txtModelPath.Text = dialog.FileName;
        }

        private void BtnBrowseLogo_Click(object sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                Filter = "Файлы изображений (*.png)|*.png|Все файлы (*.*)|*.*",
                Title = "Выберите файл логотипа",
                CheckFileExists = true,
                CheckPathExists = true,
                RestoreDirectory = true
            };
            if (dialog.ShowDialog() == DialogResult.OK)
                _txtLogoPath.Text = dialog.FileName;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            try
            {
                if (!File.Exists(_txtCalibrationPath.Text))
                    throw new Exception("Файл калибровки не существует");
                if (!File.Exists(_txtModelPath.Text))
                    throw new Exception("Файл модели YOLO не существует");
                if (!File.Exists(_txtLogoPath.Text))
                    throw new Exception("Файл логотипа не существует");
                if (_cmbResolution.SelectedItem == null)
                    throw new Exception("Выберите разрешение камер");
                if (_cmbComPort.SelectedItem == null || _cmbComPort.SelectedItem.ToString() == "Нет доступных портов")
                    throw new Exception("Выберите порт Arduino");

                SettingsChanged?.Invoke(this, (
                    _txtCalibrationPath.Text,
                    _txtModelPath.Text,
                    _txtLogoPath.Text,
                    _cmbResolution.SelectedItem.ToString(),
                    _cmbComPort.SelectedItem.ToString()
                ));
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}