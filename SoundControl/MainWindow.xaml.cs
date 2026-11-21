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
    private const int width = 500;
    private const int height = 350;

    private const int screenWidth = 1920;
    private const int screenHeight = 1080;

    public MainWindow()
    {
        this.InitializeComponent();
        MainFrame.Navigate(typeof(MainPage));

        IntPtr hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var windowId = Win32Interop.GetWindowIdFromWindow(hwnd);
        AppWindow appWindow = AppWindow.GetFromWindowId(windowId);

        appWindow.SetIcon("Assets/soundcontrol-32.ico");
        appWindow.MoveAndResize(new RectInt32(screenWidth - width, screenHeight - height, width, height));
        var appWindowPresenter = AppWindow.Presenter as OverlappedPresenter;
        appWindowPresenter?.IsResizable = false;
    }

    public void ToggleActivation()
    {
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var windowId = Win32Interop.GetWindowIdFromWindow(hwnd);
        var appWindow = AppWindow.GetFromWindowId(windowId);
        if (!Visible)
        {
            appWindow.Show();
        }
        else
        {
            appWindow.Hide();
        }
    }
}
