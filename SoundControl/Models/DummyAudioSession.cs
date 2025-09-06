using SoundControl.Abstractions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SoundControl.Models
{
    public class DummyAudioSession : IAudioSession
    {
        public float Volume { get; set; }

        public bool IsMuted { get; set; }

        public float Peak { get; init; }

        public string? ProgramPath { get; init; }

        public int PID { get; init; }
    }
}
