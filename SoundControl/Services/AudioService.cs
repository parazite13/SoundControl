using Microsoft.UI.Dispatching;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using SoundControl.Abstractions;
using SoundControl.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace SoundControl.Services;

public class AudioService : IAudioService, IDisposable
{
    public event EventHandler<IAudioSession> OnSessionAdded;
    public event EventHandler<IAudioSession> OnSessionRemoved;
    public event EventHandler<IAudioSession> OnSessionUpdated;
    public event EventHandler<IAudioSession> OnSessionVolumeChanged;
    public event EventHandler<AudioDeviceChangedEventArgs> OnDeviceChanged;

    private readonly List<NAudioSession> sessionInfos = [];
    public IReadOnlyCollection<IAudioSession> Sessions => sessionInfos
        .GroupBy(s => s.ProgramPath)
        .Select<IGrouping<string?, NAudioSession>, IAudioSession>(g => g.Count() == 1 ? g.First() : new GroupedAudioSession([.. g]))
        .ToArray()
        .AsReadOnly();

    private readonly MMDeviceEnumerator deviceEnumerator = new();
    private readonly DispatcherQueue dispatcherQueue = DispatcherQueue.GetForCurrentThread();

    // Track active default devices by ID to avoid duplicate subscriptions
    private readonly Dictionary<string, MMDevice> activeDevices = new();

    private NAudioDevice device;
    public IAudioDevice Device => device;

    public void Dispose()
    {
        UnsubscribeAllDevices();
        deviceEnumerator?.Dispose();
    }

    public void Initialize()
    {
        UnsubscribeAllDevices();

        foreach (var info in sessionInfos.ToArray())
        {
            UnregisterSession(info.naudioSession);
        }

        // Retrieve default endpoints for all three core WASAPI roles
        var consoleDevice = deviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Console);
        var multimediaDevice = deviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        var commsDevice = deviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Communications);

        // Primary device fallback
        var newDevice = new NAudioDevice(multimediaDevice ?? consoleDevice);
        var oldDevice = device;
        device = newDevice;
        OnDeviceChanged?.Invoke(this, new() { OldDevice = oldDevice, NewDevice = newDevice });

        // Register all unique endpoints (RegisterDeviceEndpoint handles ID duplication)
        if (consoleDevice != null) RegisterDeviceEndpoint(consoleDevice);
        if (multimediaDevice != null) RegisterDeviceEndpoint(multimediaDevice);
        if (commsDevice != null) RegisterDeviceEndpoint(commsDevice);
    }

    private void RegisterDeviceEndpoint(MMDevice endpoint)
    {
        if (activeDevices.ContainsKey(endpoint.ID)) return;

        activeDevices[endpoint.ID] = endpoint;

        endpoint.AudioEndpointVolume.OnVolumeNotification += AudioEndpointVolume_OnVolumeNotification;
        endpoint.AudioSessionManager.OnSessionCreated += AudioSessionManager_OnSessionCreated;
        
        for (var i = 0; i < endpoint.AudioSessionManager.Sessions.Count; i++)
        {
            var session = endpoint.AudioSessionManager.Sessions[i];
            if (session.State != AudioSessionState.AudioSessionStateExpired)
            {
                RegisterSession(session);
            }
        }
    }

    private void UnsubscribeAllDevices()
    {
        foreach (var dev in activeDevices.Values)
        {
            dev.AudioSessionManager.OnSessionCreated -= AudioSessionManager_OnSessionCreated;
            dev.AudioEndpointVolume.OnVolumeNotification -= AudioEndpointVolume_OnVolumeNotification;
        }
        activeDevices.Clear();
    }

    private void AudioSessionManager_OnSessionCreated(object sender, AudioSessionControl session)
    {
        dispatcherQueue.TryEnqueue(() => RegisterSession(session));
    }

    private void AudioEndpointVolume_OnVolumeNotification(AudioVolumeNotificationData data)
    {
        dispatcherQueue.TryEnqueue(() => device?.NotifyVolumeChanged(data.MasterVolume));
    }

    private void RegisterSession(AudioSessionControl audioSession)
    {
        if (audioSession.State == AudioSessionState.AudioSessionStateExpired)
        {
            return;
        }

        var session = new NAudioSession(audioSession);

        // Register a process exit event to automatically unregister the session when the process exits except for system sounds (PID 0)
        if (session.PID > 0)
        {
            var process = Process.GetProcessById(session.PID);
            process.EnableRaisingEvents = true;
            process.Exited += (o, a) =>
            {
                UnregisterSession(audioSession);
            };

            if (process.HasExited)
            {
                UnregisterSession(audioSession);
                return;
            }
        } 

        sessionInfos.Add(session);   
        dispatcherQueue.TryEnqueue(() =>
        {
            var groupedSession = sessionInfos.Where(s => s.ProgramPath == session.ProgramPath).ToArray();
            if(groupedSession.Length > 1)
            {
                OnSessionUpdated?.Invoke(this, new GroupedAudioSession(groupedSession));
            }
            else
            {
                OnSessionAdded?.Invoke(this, session);
            }
        });
    }

    internal void UnregisterSession(AudioSessionControl audioSession)
    {
        var session = sessionInfos.FirstOrDefault(i => i.naudioSession == audioSession);
        if (session != null)
        {
            sessionInfos.Remove(session);
            dispatcherQueue.TryEnqueue(() => 
            {
                var groupedSession = sessionInfos.Where(s => s.ProgramPath == session.ProgramPath).ToArray();
                if (groupedSession.Length > 1)
                {
                    OnSessionUpdated?.Invoke(this, new GroupedAudioSession(groupedSession));
                }
                else if (groupedSession.Length == 1)
                {
                    OnSessionUpdated?.Invoke(this, groupedSession[0]);
                }
                else
                {
                    OnSessionRemoved?.Invoke(this, session);
                }
            });
        }
    }

    internal void PauseSession(AudioSessionControl audioSession)
    {
        var session = sessionInfos.FirstOrDefault(i => i.naudioSession == audioSession);
        if (session != null)
        {
            dispatcherQueue.TryEnqueue(() =>
            {
                OnSessionRemoved?.Invoke(this, session);
            });
        }
    }

    internal void ResumeSession(AudioSessionControl audioSession)
    {
        var session = sessionInfos.FirstOrDefault(i => i.naudioSession == audioSession);
        if (session != null)
        {
            dispatcherQueue.TryEnqueue(() => OnSessionAdded?.Invoke(this, session));
        }
    }

    internal void UpdateSessionVolume(AudioSessionControl audioSession)
    {
        var session = sessionInfos.FirstOrDefault(i => i.naudioSession == audioSession);
        if (session != null)
        {
            dispatcherQueue.TryEnqueue(() => OnSessionVolumeChanged?.Invoke(this, session));
        }
    }
}