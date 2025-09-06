using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Dispatching;
using SoundControl.Abstractions;
using System;
using System.Threading.Tasks;

namespace SoundControl.Presentation.ViewModels
{
    public partial class AudioDeviceViewModel : ObservableObject
    {
        [ObservableProperty]
        private string name;
        
        private float volumeSliderValue;
        public float VolumeSliderValue
        {
            get => volumeSliderValue;
            set
            {
                if(volumeSliderValue != value)
                {
                    dispatcher.TryEnqueue(() =>
                    {
                        SetProperty(ref volumeSliderValue, value);
                    });
                    device.Volume = value / 100f;
                    parentViewModel.SaveProfile();
                }
            }
        }

        [ObservableProperty]
        private float peakMeterValue;    
        
        private bool muted = false;
        public bool Muted
        {
            get => muted;
            set
            {
                if(muted != value)
                {
                    dispatcher.TryEnqueue(() =>
                    {
                        SetProperty(ref muted, value);
                    });
                    device.IsMuted = value;
                    parentViewModel.SaveProfile();
                }
            }
        }

        private readonly IAudioDevice device;
        public IAudioDevice Device => device;

        private readonly DispatcherQueue dispatcher;
        private readonly MainPageViewModel parentViewModel;

        public AudioDeviceViewModel(IAudioDevice device, MainPageViewModel parentViewModel)
        {
            this.device = device;
            this.parentViewModel = parentViewModel;

            dispatcher = DispatcherQueue.GetForCurrentThread();

            Task.Run(() =>
            {
                UpdateVisual();
            });
        }

        public void UpdateVisual()
        {
            Name = device.Name;
            VolumeSliderValue = device.Volume * 100f;
            PeakMeterValue = device.Peak * 255f * device.Volume;
            Muted = device.IsMuted;
        }      
    }
}
