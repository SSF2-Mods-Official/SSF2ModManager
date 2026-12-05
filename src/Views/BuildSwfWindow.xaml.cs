using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using SSF2ModManager.Services;

namespace SSF2ModManager.Views
{
    public partial class BuildSwfWindow : Window
    {
        private readonly string _stageFolder;
        private string? _swfPath;

        public BuildSwfWindow(string stageFolder)
        {
            _stageFolder = stageFolder ?? "";
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            var progress = new Progress<FrayStageExportService.ExportProgress>(Update);
            FrayStageExportService.ExportResult result;
            try
            {
                result = await FrayStageExportService.ExportAsync(_stageFolder, progress);
            }
            catch (Exception ex)
            {
                ShowFinished(false, "Build failed", ex.Message, null);
                return;
            }

            if (result.Ok)
                ShowFinished(true, "Done", "Wrote " + result.Swf, result.Swf);
            else
                ShowFinished(false, "Build failed", FirstLine(result.Log), null);
        }

        private void Update(FrayStageExportService.ExportProgress progress)
        {
            if (progress.Done)
                return;
            StatusText.Text = progress.Status;
            Title = "Building SWF";
        }

        private void ShowFinished(bool ok, string status, string detail, string? swfPath)
        {
            Bar.IsIndeterminate = false;
            Bar.Value = ok ? 100 : 0;
            Bar.Foreground = (System.Windows.Media.Brush)FindResource(ok ? "SuccessBrush" : "ErrorBrush");
            StatusText.Text = status;
            StatusText.Foreground = (System.Windows.Media.Brush)FindResource(ok ? "SuccessBrush" : "ErrorBrush");
            DetailText.Text = detail;
            UpdateLayout();
            SizeToContent = SizeToContent.Manual;
            SizeToContent = SizeToContent.Height;
            Title = ok ? "SWF ready" : "SWF build failed";
            _swfPath = !string.IsNullOrWhiteSpace(swfPath) && File.Exists(swfPath) ? swfPath : null;
            OpenLocationButton.IsEnabled = _swfPath != null;
            CloseButton.IsEnabled = true;
            CloseButton.IsDefault = _swfPath == null;
            OpenLocationButton.IsDefault = _swfPath != null;
            Activate();
        }

        private static string FirstLine(string? log)
        {
            if (string.IsNullOrWhiteSpace(log))
                return "The SWF was not written.";
            foreach (var line in log.Split('\n'))
            {
                var trimmed = line.Trim();
                if (trimmed.Length == 0)
                    continue;
                return trimmed.Length > 500 ? trimmed.Substring(0, 500) : trimmed;
            }
            return "The SWF was not written.";
        }

        private void OpenLocationButton_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(_swfPath))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = "/select,\"" + _swfPath + "\"",
                    UseShellExecute = true
                });
            }
            Close();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
    }
}
