using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using SoundControl.Abstractions;
using SoundControl.Presentation.ViewModels;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Foundation;
using Windows.Foundation.Collections;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace SoundControl.Presentation.Views
{
    /// <summary>
    /// An empty page that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class MainPage : Page
    {
        private MainPageViewModel ViewModel { get; set; }

        private readonly IXTouchService xTouchService;

        public MainPage()
        {
            this.InitializeComponent();
            DataContext = ViewModel = App.Services.GetRequiredService<MainPageViewModel>();

            xTouchService = App.Services.GetRequiredService<IXTouchService>();
            xTouchService.OnKnobTurned += XtouchService_OnKnobTurned;
            xTouchService.OnButtonPressed += XTouchService_OnButtonPressed;

            Unloaded += MainPage_Unloaded;
        }

        private void MainPage_Unloaded(object sender, RoutedEventArgs e)
        {
            xTouchService.OnKnobTurned -= XtouchService_OnKnobTurned;
        }

        private void XtouchService_OnKnobTurned(object? sender, XTouchMini.Model.KnobTurnedEventArgs e)
        {
            var index = (Math.Max(0, (int)e.Layer - 1) * 8 + e.Knob - 1);
            if(index < ViewModel.AudioSessionViewModels.Count)
            {
                SessionGrid.ScrollIntoView(ViewModel.AudioSessionViewModels[index]);
            }
        }

        private void XTouchService_OnButtonPressed(object? sender, XTouchMini.Model.ButtonEventArgs e)
        {
            if(e.Button == 0)
            {
                // TODO Change layer
                return;
            }

            var index = e.Button - 1;
            if (index < ViewModel.AudioSessionViewModels.Count)
            {
                SessionGrid.ScrollIntoView(ViewModel.AudioSessionViewModels[index]);
            }
        }

        private void FontIcon_ContextRequested(UIElement sender, ContextRequestedEventArgs args)
        {
            ViewModel.AudioDeviceViewModel.Muted = !ViewModel.AudioDeviceViewModel.Muted;
        }
    }
}
