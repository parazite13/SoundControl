using NAudio.CoreAudioApi;
using SoundControl.Abstractions;
using System;
using System.Threading.Tasks;

namespace SoundControl.Models
{
    public class NAudioDevice : IAudioDevice
    {
        internal readonly MMDevice naudioDevice;

        public NAudioDevice(MMDevice naudioDevice)
        {
            this.naudioDevice = naudioDevice;
            Task.Run(() => 
            { 
                name = naudioDevice.FriendlyName;
            });
        }

        private string name;
        public string Name => name;

        public float Peak => naudioDevice.AudioMeterInformation.MasterPeakValue;

        public float Volume
        {
            get => naudioDevice.AudioEndpointVolume.MasterVolumeLevelScalar;
            set => naudioDevice.AudioEndpointVolume.MasterVolumeLevelScalar = value;
        }

        public bool IsMuted
        {
            get => naudioDevice.AudioEndpointVolume.Mute;
            set => naudioDevice.AudioEndpointVolume.Mute = value;
        }

        public event EventHandler<float> OnVolumeChanged;

        internal void NotifyVolumeChanged(float volume)
        {
            OnVolumeChanged?.Invoke(this, volume);
        }
    }
}
