using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using SoundControl.Abstractions;
using System;
using System.Diagnostics;
using System.IO;

namespace SoundControl.Models;

public class NAudioSession : IAudioSession
{
    internal readonly AudioSessionControl naudioSession;

    public NAudioSession(AudioSessionControl naudioSession)
    {
        this.naudioSession = naudioSession;

        // Attemp to get the program path from the process ID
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
            }
        }

        ProgramPath = filename;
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

    public string? ProgramPath { get; init; }

    public int PID => (int)naudioSession.GetProcessID;

    public bool Active => naudioSession.State == AudioSessionState.AudioSessionStateActive;
}
