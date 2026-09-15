using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml.Media.Imaging;
using SoundControl.Abstractions;
using SoundControl.Models;
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Windows.Storage.FileProperties;

namespace SoundControl.Presentation.ViewModels
{
    public partial class AudioSessionViewModel : ObservableObject
    {
        public string Name
        {
            get
            {
                var name = Path.GetFileNameWithoutExtension(session.ProgramPath);
                if(name == null)
                {
                    return string.Empty;
                }
                return string.Concat(name[0].ToString().ToUpper(), name.AsSpan(1));
            }
        }

        private int volumeSliderValue;
        public int VolumeSliderValue
        {
            get => volumeSliderValue;
            set
            {
                if (volumeSliderValue != value)
                {
                    SetProperty(ref volumeSliderValue, value);
                    session.Volume = value / 100f;
                    parentViewModel.SaveProfile();
                }
            }
        }

        [ObservableProperty]
        private float peakMeterValue;

        [ObservableProperty]
        private BitmapSource icon = new BitmapImage();
        
        private bool muted = false;
        public bool Muted
        {
            get => muted;
            set
            {
                if (muted != value)
                {
                    SetProperty(ref muted, value);
                    session.IsMuted = value;
                    parentViewModel.SaveProfile();
                }
            }
        }

        private bool offline;
        public bool Offline
        {
            get => offline;
            set
            {
                SetProperty(ref offline, value);
            }
        }

        private IAudioSession session;
        public IAudioSession Session
        {
            get => session;
            set
            {
                session = value;
                Initialize();
            }
        }

        private readonly MainPageViewModel parentViewModel;
        public MainPageViewModel ParentViewModel => parentViewModel;

        public AudioSessionViewModel(IAudioSession session, MainPageViewModel parentViewModel)
        {
            this.session = session;
            this.parentViewModel = parentViewModel;
            Initialize();
        }

        private void Initialize()
        {
            Offline = session is DummyAudioSession;
            UpdateVisual();
            UpdateBitmapAsync().ContinueWith(t =>
            {
                if (t.IsFaulted)
                {
                    // TODO sometimes loading image is failing ?
                }
                return Task.CompletedTask;
            });
        }

        public void UpdateVisual()
        {
            try
            {
                VolumeSliderValue = (int)(session.Volume * 100);
                PeakMeterValue = session.Peak * (200f - 20f) * session.Volume; // MaxHeight - Grabable part of the slider
                Muted = session.IsMuted;
            }
            catch
            {
                // Weird exception when adding new session ?
            }
        }

        private async Task UpdateBitmapAsync()
        {
            int retryCount = 0;
            const int maxRetryCount = 5;
            Exception? exception;
            do
            {
                try
                {
                    var file = await Windows.Storage.StorageFile.GetFileFromPathAsync(session.ProgramPath);
                    var iconThumbnail = await file.GetThumbnailAsync(ThumbnailMode.SingleItem, 32, ThumbnailOptions.None);
                    Icon.SetSource(iconThumbnail);
                    return;
                }
                catch (Exception e)
                { 
                    exception = e;
                }
            }
            while (retryCount++ < maxRetryCount);

            if (exception != null)
            {
                throw exception;
            }
        }       
    }
}
