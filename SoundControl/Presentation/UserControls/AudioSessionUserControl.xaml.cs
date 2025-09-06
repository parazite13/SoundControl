using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using SoundControl.Presentation.ViewModels;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Foundation;
using Windows.Foundation.Collections;

namespace SoundControl.Presentation.UserControls
{
    public sealed partial class AudioSessionUserControl : UserControl
    {
        public AudioSessionUserControl()
        {
            this.InitializeComponent();
        }

        private void MenuFlyoutItem_Click(object sender, RoutedEventArgs e)
        {
            if(sender is MenuFlyoutItem flyoutItem && DataContext is AudioSessionViewModel vm)
            {
                switch(flyoutItem.Text)
                {
                    case "Mute":
                        vm.Muted = !vm.Muted;
                        break;
                    case "Remove":
                        vm.ParentViewModel.AudioSessionViewModels.Remove(vm);
                        break;
                }
            }
        }
    }
}
