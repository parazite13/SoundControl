namespace SoundControl.Abstractions
{
    public interface IAudioSession
    {
        float Volume { get; set; }
        bool IsMuted { get; set; }
        float Peak { get; }
        string? ProgramPath { get; }
        int PID { get; }
    }
}
