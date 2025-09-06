using NAudio.CoreAudioApi;
using SoundControl.Abstractions;
using System;
using System.Diagnostics;
using System.IO;

namespace SoundControl.Models
{
    public class NAudioSession : IAudioSession
    {
        internal readonly AudioSessionControl naudioSession;

        public NAudioSession(AudioSessionControl naudioSession)
        {
            this.naudioSession = naudioSession;
        }

        public float Volume 
        { 
            get => naudioSession.SimpleAudioVolume.Volume;
            set => naudioSession.SimpleAudioVolume.Volume = value;
        }

        public bool IsMuted
        {
            get => naudioSession.SimpleAudioVolume.Mute;
            set => naudioSession.SimpleAudioVolume.Mute = value;
        }

        public float Peak => naudioSession.AudioMeterInformation.MasterPeakValue;

        public string? ProgramPath
        {
            get
            {
                string filename = naudioSession.IconPath;
                if (filename.Contains(',') && int.TryParse(filename.Split(',')[1], out int _)) filename = filename.Split(',')[0];
                filename = Environment.ExpandEnvironmentVariables(filename);
                if (filename.Contains('@')) filename = filename.Replace("@", string.Empty);


                if (!File.Exists(filename))
                {
                    try
                    {
                        using Process p = Process.GetProcessById(PID);
                        filename = p.MainModule.FileName;
                    }
                    catch (Exception ex)
                    {
                        // TODO
                        return null;
                    }
                }

                return filename;
            }
        }

        public int PID => (int)naudioSession.GetProcessID;
    }
}
