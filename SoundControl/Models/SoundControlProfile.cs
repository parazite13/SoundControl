using System.Collections.Generic;

namespace SoundControl.Models
{
    public class SoundControlProfile
    {
        public string Device { get; set; }
        public float MasterVolume { get; set; }
        public List<SoundControlSession> Sessions { get; set; } = new();
    }
}
