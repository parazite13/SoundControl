using Microsoft.UI.Xaml.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using H.NotifyIcon;
using Microsoft.UI.Xaml.Media;

namespace SoundControl.Presentation.Views
{
    [ObservableObject]
    public sealed partial class TrayIconView : UserControl
    {
        [ObservableProperty]
        private bool isWindowVisible;

        public TrayIconView()
        {
            InitializeComponent();
        }

        [RelayCommand]
        public void ShowHideWindow()
        {
            var window = (App.Current as App).MainWindow;
            if (window == null)
            {
                return;
            }

            if (window.Visible)
            {
                window.Hide();
            }
            else
            {
                window.Show();
            }
            IsWindowVisible = window.Visible;
        }

        [RelayCommand]
        public void ExitApplication()
        {
            App.HandleClosedEvents = false;
            TrayIcon.Dispose();
            var window = (App.Current as App).MainWindow;
            window?.Close();
        }
    }
}
