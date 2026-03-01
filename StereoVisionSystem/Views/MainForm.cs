using System.Windows.Forms;
using StereoVisionYOLO.Views;
using clear_interface_YOLO.Utilities;

namespace StereoVisionYOLO.Views
{
    public sealed partial class MainForm : Form, IMainView
    {
        private PictureBox _picLeft;
        private PictureBox _picRight;
        private Label _lblStatus;
        private Label _lblDistance;
        private Label _lblDebug;
        private Button _btnSettings;
        private Button _btnStartStop;
        private Button _btnFullscreen;
        private Button _btnDiagnostics;
        private Button _btnInitCameras;
        private TrackBar _trackBarExposure;
        private CheckBox _chkAutoFocus;
        private TextBox _txtDebugInfo;
        private Label _lblExposureValue;
        private ToolTip _toolTip;
        private bool _isFullscreen = false;

        public MainForm()
        {
            SetupForm();
            SetupControls();
            SetupEventHandlers();
        }

        private void SetupForm()
        {
            this.Text = "СтереоЗрение YOLO - Система измерения расстояния";
            this.ClientSize = new Size(1400, 900);
            this.BackColor = Color.FromArgb(45, 45, 48);
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.DoubleBuffered = true;
            this.KeyPreview = true;
            this.AutoScaleMode = AutoScaleMode.Dpi;
            this.AutoScaleDimensions = new SizeF(96F, 96F);
            this.Resize += MainForm_Resize;
        }

        private void MainForm_Resize(object sender, EventArgs e)
        {
            AdjustPictureBoxSizes();
        }

        private void AdjustPictureBoxSizes()
        {
            int totalWidth = this.ClientSize.Width - 40;
            int totalHeight = this.ClientSize.Height - 200;
            int picWidth = totalWidth / 2 - 10;
            int picHeight = totalHeight;

            double aspectRatio = 16.0 / 9.0;
            if (picHeight > picWidth / aspectRatio)
                picHeight = (int)(picWidth / aspectRatio);
            else
                picWidth = (int)(picHeight * aspectRatio);

            _picLeft.Size = new Size(picWidth, picHeight);
            _picRight.Size = new Size(picWidth, picHeight);
            _picRight.Location = new Point(_picLeft.Location.X + picWidth + 20, _picLeft.Location.Y);
        }

        private void SetupControls()
        {
            _toolTip = new ToolTip
            {
                AutoPopDelay = 5000,
                InitialDelay = 1000,
                ReshowDelay = 500,
                ShowAlways = true
            };

            var controlPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 80,
                BackColor = Color.FromArgb(40, 40, 40)
            };

            _btnSettings = new Button
            {
                Text = "Настройки",
                Location = new Point(20, 20),
                Size = new Size(150, 40),
                BackColor = Color.SeaGreen,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Arial", 10),
                Anchor = AnchorStyles.Left | AnchorStyles.Top
            };
            _toolTip.SetToolTip(_btnSettings, "Открыть меню настроек");

            _btnInitCameras = new Button
            {
                Text = "Инициализировать камеры",
                Location = new Point(180, 20),
                Size = new Size(180, 40),
                BackColor = Color.Orange,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Arial", 10),
                Anchor = AnchorStyles.Left | AnchorStyles.Top
            };
            _toolTip.SetToolTip(_btnInitCameras, "Попытаться подключиться к камерам");

            _btnStartStop = new Button
            {
                Text = "Старт",
                Location = new Point(370, 20),
                Size = new Size(100, 40),
                BackColor = Color.DodgerBlue,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Arial", 10),
                Anchor = AnchorStyles.Left | AnchorStyles.Top
            };
            _toolTip.SetToolTip(_btnStartStop, "Загрузите калибровку и модель для начала обработки");

            _btnFullscreen = new Button
            {
                Text = "Полный экран (F11)",
                Location = new Point(480, 20),
                Size = new Size(150, 40),
                BackColor = Color.Gray,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Arial", 10),
                Anchor = AnchorStyles.Left | AnchorStyles.Top
            };

            _btnDiagnostics = new Button
            {
                Text = "Диагностика",
                Location = new Point(640, 20),
                Size = new Size(120, 40),
                BackColor = Color.Orange,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Arial", 10),
                Anchor = AnchorStyles.Left | AnchorStyles.Top
            };

            _trackBarExposure = new TrackBar
            {
                Location = new Point(770, 20),
                Width = 200,
                Minimum = AppConfig.ExposureMin,
                Maximum = AppConfig.ExposureMax,
                TickFrequency = 1,
                BackColor = Color.FromArgb(60, 60, 60),
                Anchor = AnchorStyles.Left | AnchorStyles.Top
            };
            _toolTip.SetToolTip(_trackBarExposure, "Настройка экспозиции камеры (ручной режим)");

            _lblExposureValue = new Label
            {
                ForeColor = Color.White,
                Location = new Point(770, 50),
                AutoSize = true,
                Font = new Font("Arial", 9),
                Text = $"Экспозиция: {_trackBarExposure.Value / 10.0:F2}",
                Anchor = AnchorStyles.Left | AnchorStyles.Top
            };

            _chkAutoFocus = new CheckBox
            {
                Text = "Автофокус",
                Checked = true,
                Location = new Point(980, 25),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(60, 60, 60),
                Font = new Font("Arial", 10),
                Anchor = AnchorStyles.Left | AnchorStyles.Top
            };
            _toolTip.SetToolTip(_chkAutoFocus, "Включить или выключить автофокус камер");

            _picLeft = new PictureBox
            {
                Size = new Size(640, 480),
                Location = new Point(20, 100),
                BackColor = Color.Black,
                SizeMode = PictureBoxSizeMode.Zoom,
                BorderStyle = BorderStyle.FixedSingle,
                Anchor = AnchorStyles.Left | AnchorStyles.Top
            };

            _picRight = new PictureBox
            {
                Size = new Size(640, 480),
                Location = new Point(700, 100),
                BackColor = Color.Black,
                SizeMode = PictureBoxSizeMode.Zoom,
                BorderStyle = BorderStyle.FixedSingle,
                Anchor = AnchorStyles.Left | AnchorStyles.Top
            };

            _lblStatus = new Label
            {
                ForeColor = Color.White,
                Location = new Point(20, 650),
                Font = new Font("Arial", 12, FontStyle.Bold),
                AutoSize = true,
                Anchor = AnchorStyles.Left | AnchorStyles.Top
            };

            _lblDistance = new Label
            {
                ForeColor = Color.Lime,
                Location = new Point(20, 630),
                Font = new Font("Arial", 14, FontStyle.Bold),
                AutoSize = true,
                Anchor = AnchorStyles.Left | AnchorStyles.Top
            };

            _lblDebug = new Label
            {
                ForeColor = Color.Cyan,
                Location = new Point(20, 660),
                Font = new Font("Arial", 10),
                AutoSize = true,
                Anchor = AnchorStyles.Left | AnchorStyles.Top
            };

            _txtDebugInfo = new TextBox
            {
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Location = new Point(20, 700),
                Size = new Size(1360, 150),
                BackColor = Color.FromArgb(30, 30, 30),
                ForeColor = Color.White,
                Font = new Font("Consolas", 9),
                Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right | AnchorStyles.Bottom
            };

            controlPanel.Controls.AddRange(new Control[] {
                _btnSettings, _btnInitCameras, _btnStartStop, _btnFullscreen, _btnDiagnostics,
                _trackBarExposure, _lblExposureValue, _chkAutoFocus
            });

            this.Controls.AddRange(new Control[] {
                controlPanel, _picLeft, _picRight,
                _lblStatus, _lblDistance, _lblDebug, _txtDebugInfo
            });

            AdjustPictureBoxSizes();
        }

        private void SetupEventHandlers()
        {
            _btnSettings.Click += (s, e) => OpenSettings?.Invoke(this, EventArgs.Empty);
            _btnInitCameras.Click += (s, e) => InitializeCameras?.Invoke(this, EventArgs.Empty);

            _btnStartStop.Click += (s, e) =>
            {
                if (_btnStartStop.Text == "Старт")
                {
                    if (!_btnStartStop.Enabled)
                    {
                        _lblStatus.Text = "Загрузите калибровку и модель для начала обработки";
                        return;
                    }
                    ProcessFrame?.Invoke(this, EventArgs.Empty);
                    _btnStartStop.Text = "Стоп";
                    _btnStartStop.BackColor = Color.Red;
                }
                else
                {
                    StopProcessing?.Invoke(this, EventArgs.Empty);
                    _btnStartStop.Text = "Старт";
                    _btnStartStop.BackColor = Color.DodgerBlue;
                }
            };

            _btnFullscreen.Click += (s, e) => ToggleFullscreen();

            _btnDiagnostics.Click += (s, e) => RunDiagnostics?.Invoke(this, EventArgs.Empty);

            _trackBarExposure.ValueChanged += (s, e) =>
            {
                ExposureChanged?.Invoke(this, _trackBarExposure.Value);
                _lblExposureValue.Text = $"Экспозиция: {_trackBarExposure.Value / 10.0:F2}";
            };

            _chkAutoFocus.CheckedChanged += (s, e) =>
                AutoFocusChanged?.Invoke(this, _chkAutoFocus.Checked);

            this.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.F11) ToggleFullscreen();
                if (e.KeyCode == Keys.Escape && _isFullscreen) ToggleFullscreen();
            };
        }

        private void ToggleFullscreen()
        {
            _isFullscreen = !_isFullscreen;
            this.FormBorderStyle = _isFullscreen ? FormBorderStyle.None : FormBorderStyle.Sizable;
            this.WindowState = _isFullscreen ? FormWindowState.Maximized : FormWindowState.Normal;
            _btnFullscreen.Text = _isFullscreen ? "Оконный режим (F11)" : "Полный экран (F11)";
            AdjustPictureBoxSizes();
        }

        public event EventHandler LoadCalibration;
        public event EventHandler ProcessFrame;
        public event EventHandler StopProcessing;
        public event EventHandler<int> ExposureChanged;
        public event EventHandler<bool> AutoFocusChanged;
        public event EventHandler RunDiagnostics;
        public event EventHandler<string> SelectModel;
        public event EventHandler OpenSettings;
        public event EventHandler InitializeCameras;

        public void DisplayFrame(Image left, Image right)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<Image, Image>(DisplayFrame), left, right);
                return;
            }

            _picLeft.Image?.Dispose();
            _picRight.Image?.Dispose();

            _picLeft.Image = left != null ? new Bitmap(left) : null;
            _picRight.Image = right != null ? new Bitmap(right) : null;
        }

        public void DisplayStatus(string status)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string>(DisplayStatus), status);
                return;
            }
            _lblStatus.Text = status;
        }

        public void DisplayDistance(double? distance)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<double?>(DisplayDistance), distance);
                return;
            }
            _lblDistance.Text = distance.HasValue ? $"Расстояние: {distance.Value:F2} м" : "";
        }

        public void ShowDebugInfo(string debugInfo)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string>(ShowDebugInfo), debugInfo);
                return;
            }
            const int maxLines = 1000;
            _txtDebugInfo.AppendText(debugInfo + Environment.NewLine);
            if (_txtDebugInfo.Lines.Length > maxLines)
            {
                var lines = _txtDebugInfo.Lines.TakeLast(maxLines).ToArray();
                _txtDebugInfo.Lines = lines;
            }
            _txtDebugInfo.SelectionStart = _txtDebugInfo.TextLength;
            _txtDebugInfo.ScrollToCaret();
        }

        public void SetProcessingState(bool isProcessing)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<bool>(SetProcessingState), isProcessing);
                return;
            }
            _btnStartStop.Text = isProcessing ? "Стоп" : "Старт";
            _btnStartStop.BackColor = isProcessing ? Color.Red : Color.DodgerBlue;
            if (!isProcessing && !_btnStartStop.Enabled)
                _lblStatus.Text = "Загрузите калибровку и модель для начала обработки";
        }

        public void SetCameraControlsState(bool enabled)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<bool>(SetCameraControlsState), enabled);
                return;
            }
            _btnStartStop.Enabled = enabled;
            _trackBarExposure.Enabled = enabled && _chkAutoFocus.Enabled;
            _chkAutoFocus.Enabled = enabled;
            if (!enabled)
            {
                _lblStatus.Text = "Загрузите калибровку и модель для начала обработки";
                _toolTip.SetToolTip(_btnStartStop, "Загрузите калибровку и модель для начала обработки");
            }
            else
            {
                _toolTip.SetToolTip(_btnStartStop, "Начать или остановить обработку");
            }
        }

        public void SetAutoFocusEnabled(bool enabled)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<bool>(SetAutoFocusEnabled), enabled);
                return;
            }
            _chkAutoFocus.Enabled = enabled;
            if (!enabled)
                _toolTip.SetToolTip(_chkAutoFocus, "Автофокус не поддерживается камерами");
        }

        public void SetInitializeCamerasButtonState(bool enabled)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<bool>(SetInitializeCamerasButtonState), enabled);
                return;
            }
            _btnInitCameras.Enabled = enabled;
        }

        public void ShowMessage(string message)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string>(ShowMessage), message);
                return;
            }
            MessageBox.Show(message, "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _picLeft.Image?.Dispose();
                _picRight.Image?.Dispose();
                _toolTip?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}