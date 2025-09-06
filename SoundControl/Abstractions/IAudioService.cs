using System;
using System.Collections.Generic;

namespace SoundControl.Abstractions
{
    public interface IAudioService
    {
        IAudioDevice Device { get; }
        event EventHandler<AudioDeviceChangedEventArgs> OnDeviceChanged;

        IReadOnlyCollection<IAudioSession> Sessions { get; }
        event EventHandler<IAudioSession> OnSessionAdded;
        event EventHandler<IAudioSession> OnSessionRemoved;
        event EventHandler<IAudioSession> OnSessionVolumeChanged;
        event EventHandler OnSessionsUdpated;
    }

    public class AudioDeviceChangedEventArgs : EventArgs
    {
        public IAudioDevice? OldDevice { get; init; }
        public IAudioDevice NewDevice { get; init; }
    }
}
