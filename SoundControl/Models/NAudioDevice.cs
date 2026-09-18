using NAudio.CoreAudioApi;
using SoundControl.Abstractions;
using System;

namespace SoundControl.Models;

public class NAudioDevice(MMDevice naudioDevice) : IAudioDevice
{
    internal readonly MMDevice naudioDevice = naudioDevice;

    public string Name => naudioDevice.FriendlyName;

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
