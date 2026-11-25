using System.Windows;
using Button = System.Windows.Controls.Button;
using MessageBox = System.Windows.MessageBox;

namespace SSF2ModManager.Views
{
    public partial class DownloadQueueWindow : Window
    {
        private readonly LauncherWindow _launcher;

        public DownloadQueueWindow(LauncherWindow launcher)
        {
            _launcher = launcher;
            InitializeComponent();
            LstQueue.ItemsSource = _launcher.OneClickQueueItems;
            RefreshButtons();
            _launcher.OneClickQueueChanged += OnQueueChanged;
            Closed += (_, _) => _launcher.OneClickQueueChanged -= OnQueueChanged;
        }

        private void OnQueueChanged()
        {
            Dispatcher.Invoke(RefreshButtons);
        }

        private void RefreshButtons()
        {
            BtnStart.IsEnabled = !_launcher.OneClickQueueRunning && _launcher.OneClickQueueItems.Count > 0;
            BtnStart.Content = _launcher.OneClickQueueRunning ? "Running…" : "Start queue";
        }

        private void BtnStart_Click(object sender, RoutedEventArgs e)
        {
            _launcher.StartOneClickQueue();
            Close();
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            if (_launcher.OneClickQueueRunning)
            {
                MessageBox.Show("Stop the current install (Cancel on the busy overlay) before clearing.",
                    "Download queue", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            _launcher.ClearOneClickQueue();
            RefreshButtons();
        }

        private void BtnRemove_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: LauncherWindow.OneClickQueueItem item })
                return;
            if (_launcher.OneClickQueueRunning)
            {
                MessageBox.Show("Can't remove while the queue is running.",
                    "Download queue", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            _launcher.RemoveOneClickQueueItem(item);
            RefreshButtons();
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();
    }
}
