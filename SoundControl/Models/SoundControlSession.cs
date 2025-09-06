namespace SoundControl.Models
{
    public class SoundControlSession
    {
        public string ProgramPath { get; set; }
        public float Volume { get; set; }
        public bool IsMuted { get; set; }
    }
}