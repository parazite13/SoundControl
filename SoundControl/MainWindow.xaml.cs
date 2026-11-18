using System;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using SoundControl.Presentation.Views;
using Windows.Graphics;
using Microsoft.UI.Windowing;

namespace SoundControl;

/// <summary>
/// An empty window that can be used on its own or navigated to within a Frame.
/// </summary>
public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        this.InitializeComponent();
        MainFrame.Navigate(typeof(MainPage));

        IntPtr hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var windowId = Win32Interop.GetWindowIdFromWindow(hwnd);
        AppWindow appWindow = AppWindow.GetFromWindowId(windowId);

        appWindow.SetIcon("Assets/soundcontrol-32.ico");
        appWindow.Resize(new SizeInt32(500, 350));
        var appWindowPresenter = AppWindow.Presenter as OverlappedPresenter;
        appWindowPresenter?.IsResizable = false;
    }

    public void ShowAndActivate()
    {
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var windowId = Win32Interop.GetWindowIdFromWindow(hwnd);
        var appWindow = AppWindow.GetFromWindowId(windowId);
        if (!Visible)
        {
            appWindow.Show();
        }

        if (appWindow.Presenter is OverlappedPresenter presenter &&
            presenter.State == OverlappedPresenterState.Minimized)
        {
            presenter.Restore();
        }

        Activate();
    }
}
