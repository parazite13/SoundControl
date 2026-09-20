using SoundControl.Abstractions;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SoundControl.Models;

public class GroupedAudioSession : IAudioSession
{
    private readonly List<IAudioSession> sessions;

    public GroupedAudioSession(params IAudioSession[] audioSessions)
    {
        if(audioSessions.GroupBy(s => s.ProgramPath).Count() > 1)
        {
            throw new InvalidOperationException("Cannot group sessions with different program paths.");
        }
        sessions = [.. audioSessions];
    }

    public float Volume
    {
        get => sessions.FirstOrDefault()?.Volume ?? 0;
        set
        {
            foreach (var session in sessions)
            {
                session.Volume = value;
            }
        }
    }

    public bool IsMuted
    {
        get => sessions.Any(s => s.IsMuted);
        set
        {
            foreach (var session in sessions)
            {
                session.IsMuted = value;
            }
        }
    }

    public float Peak
    {
        get => sessions.Max(s => s.Peak);
    }

    public string? ProgramPath
    {
        get => sessions.FirstOrDefault()?.ProgramPath;
    }

    public bool Active
    {
        get => sessions.Any(s => s.Active);
    }

    public void AddSession(IAudioSession session)
    {
        if (!sessions.Contains(session))
        {
            if(sessions.Count > 0)
            {
                if(session.ProgramPath != sessions.First().ProgramPath)
                {
                    throw new InvalidOperationException("Cannot add a session with a different program path to the group.");
                }

                session.Volume = Volume;
                session.IsMuted = IsMuted;
            }
            sessions.Add(session);
        }
    }

    public void RemoveSession(IAudioSession session)
    {
        sessions.Remove(session);
    }
}
