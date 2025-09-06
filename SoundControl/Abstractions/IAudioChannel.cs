using System;

namespace SoundControl.Abstractions
{
    public interface IAudioDevice
    {
        string Name { get; }
        float Peak { get; }
        float Volume { get; set; }
        bool IsMuted { get; set; }

        event EventHandler<float> OnVolumeChanged;
    }
}
