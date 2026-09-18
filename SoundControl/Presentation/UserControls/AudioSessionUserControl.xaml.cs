using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using SoundControl.Presentation.ViewModels;

namespace SoundControl.Presentation.UserControls;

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
