namespace StereoVisionYOLO.Views
{
    public interface IMainView
    {
        event EventHandler LoadCalibration;
        event EventHandler ProcessFrame;
        event EventHandler StopProcessing;
        event EventHandler<int> ExposureChanged;
        event EventHandler<bool> AutoFocusChanged;
        event EventHandler RunDiagnostics;
        event EventHandler<string> SelectModel;
        event EventHandler OpenSettings;
        event EventHandler InitializeCameras;

        void DisplayFrame(Image left, Image right);
        void DisplayStatus(string status);
        void DisplayDistance(double? distance);
        void ShowDebugInfo(string debugInfo);
        void SetProcessingState(bool isProcessing);
        void SetCameraControlsState(bool enabled);
        void SetAutoFocusEnabled(bool enabled);
        void SetInitializeCamerasButtonState(bool enabled);
        void ShowMessage(string message);
    }
}