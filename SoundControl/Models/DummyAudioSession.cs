using SoundControl.Abstractions;

namespace SoundControl.Models;

public class DummyAudioSession : IAudioSession
{
    public float Volume { get; set; }

    public bool IsMuted { get; set; }

    public float Peak { get; init; }

    public string? ProgramPath { get; init; }

    public int PID { get; init; }
}
