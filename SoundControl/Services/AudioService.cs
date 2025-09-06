using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using SoundControl.Abstractions;
using SoundControl.Models;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using DispatcherQueue = Microsoft.UI.Dispatching.DispatcherQueue;

namespace SoundControl.Services
{
    public class AudioService : IAudioService, IDisposable, IMMNotificationClient
    {
        public event EventHandler OnSessionsUdpated;
        public event EventHandler<IAudioSession> OnSessionAdded;
        public event EventHandler<IAudioSession> OnSessionRemoved;
        public event EventHandler<IAudioSession> OnSessionVolumeChanged;
        public event EventHandler<AudioDeviceChangedEventArgs> OnDeviceChanged;

        private readonly List<AudioSessionInfos> sessionInfos = [];
        public IReadOnlyCollection<IAudioSession> Sessions => sessionInfos.Where(i => !i.IsMoved).Select(i => i.AudioSession).ToArray().AsReadOnly();

        private readonly DispatcherQueue dispatcherQueue = DispatcherQueue.GetForCurrentThread();

        private MMDeviceEnumerator deviceEnumerator;

        private NAudioDevice device;
        public IAudioDevice Device => device;

        public AudioService()
        {
            Task.Run(() =>
            {
                deviceEnumerator = new();
                deviceEnumerator.RegisterEndpointNotificationCallback(this);

                RegisterDeviceAndSession();
            });
        }

        public void Dispose()
        {
            deviceEnumerator.UnregisterEndpointNotificationCallback(this);
            deviceEnumerator.Dispose();
        }

        private void AudioSessionManager_OnSessionCreated(object sender, IAudioSessionControl newSession)
        {
            var session = new AudioSessionControl(newSession);
            RegisterSession(session);
        }

        private void RegisterDeviceAndSession()
        {
            if (device is not null)
            {
                device.naudioDevice.AudioSessionManager.OnSessionCreated -= AudioSessionManager_OnSessionCreated;
                device.naudioDevice.AudioEndpointVolume.OnVolumeNotification -= AudioEndpointVolume_OnVolumeNotification;
            }
            foreach (var info in sessionInfos.ToArray())
            {
                UnregisterSession(info.AudioSession.naudioSession);
            }

            var nCommunicationDevice = deviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Communications);
            var newDevice = new NAudioDevice(nCommunicationDevice);
            
            dispatcherQueue.TryEnqueue(() =>
            {
                var oldDevice = device;
                device = newDevice;
                OnDeviceChanged?.Invoke(this, new() { OldDevice = oldDevice, NewDevice = newDevice });
            });

            nCommunicationDevice.AudioEndpointVolume.OnVolumeNotification += AudioEndpointVolume_OnVolumeNotification;
            nCommunicationDevice.AudioSessionManager.OnSessionCreated += AudioSessionManager_OnSessionCreated;

            for (var i = 0; i < nCommunicationDevice.AudioSessionManager.Sessions.Count; i++)
            {
                var session = nCommunicationDevice.AudioSessionManager.Sessions[i];
                if (session.State != AudioSessionState.AudioSessionStateExpired)
                {
                    RegisterSession(session);
                }
            }
        }

        private void AudioEndpointVolume_OnVolumeNotification(AudioVolumeNotificationData data)
        {
            dispatcherQueue.TryEnqueue(() =>
            {
                device?.NotifyVolumeChanged(data.MasterVolume);
            });
        }

        private void RegisterSession(AudioSessionControl audioSession)
        {
            var session = new NAudioSession(audioSession);
            AudioSessionInfos sessionInfo = new(this)
            {
                AudioSession = session,
                IsMoved = false,
            };
            audioSession.RegisterEventClient(sessionInfo);
            sessionInfos.Add(sessionInfo);

            dispatcherQueue.TryEnqueue(() =>
            {
                OnSessionAdded?.Invoke(this, session);
                OnSessionsUdpated?.Invoke(this, EventArgs.Empty);
            });
        }

        internal void PauseSession(AudioSessionControl audioSession)
        {
            var session = sessionInfos.FirstOrDefault(i => i.AudioSession.naudioSession == audioSession);
            if (session != null)
            {
                session.IsMoved = true;

                dispatcherQueue.TryEnqueue(() =>
                {
                    OnSessionRemoved?.Invoke(this, session.AudioSession);
                    OnSessionsUdpated?.Invoke(this, EventArgs.Empty);
                });
            }
        }

        internal void ResumeSession(AudioSessionControl audioSession)
        {
            var session = sessionInfos.FirstOrDefault(i => i.AudioSession.naudioSession == audioSession);
            if (session != null)
            {
                session.IsMoved = false;

                dispatcherQueue.TryEnqueue(() =>
                {
                    OnSessionAdded?.Invoke(this, session.AudioSession);
                });
            }
        }

        internal void UpdateSessionVolume(AudioSessionControl audioSession)
        {
            var session = sessionInfos.FirstOrDefault(i => i.AudioSession.naudioSession == audioSession);
            if (session != null)
            {
                dispatcherQueue.TryEnqueue(() =>
                {
                    OnSessionVolumeChanged?.Invoke(this, session.AudioSession);
                });
            }
        }

        internal void UnregisterSession(AudioSessionControl audioSession)
        {
            var session = sessionInfos.FirstOrDefault(i => i.AudioSession.naudioSession == audioSession);
            if (session != null)
            {
                sessionInfos.Remove(session);

                dispatcherQueue.TryEnqueue(() =>
                {
                    OnSessionRemoved?.Invoke(this, session.AudioSession);
                });
            }
        }

        private class AudioSessionInfos(AudioService audioService) : IAudioSessionEventsHandler
        {
            public NAudioSession AudioSession { get; init; }
            public bool IsMoved { get; set; }

            public void OnChannelVolumeChanged(uint channelCount, nint newVolumes, uint channelIndex)
            {

            }

            public void OnDisplayNameChanged(string displayName)
            {

            }

            public void OnGroupingParamChanged(ref Guid groupingId)
            {

            }

            public void OnIconPathChanged(string iconPath)
            {

            }

            public void OnSessionDisconnected(AudioSessionDisconnectReason disconnectReason)
            {

            }

            public void OnStateChanged(AudioSessionState state)
            {
                if (AudioSession.naudioSession.State == AudioSessionState.AudioSessionStateExpired)
                {
                    audioService.UnregisterSession(AudioSession.naudioSession);
                }
                else if (!AudioSession.naudioSession.IsSystemSoundsSession && !IsMoved && AudioSession.naudioSession.State == AudioSessionState.AudioSessionStateInactive)
                {
                    //audioService.PauseSession(AudioSession.naudioSession);
                }
                else if (IsMoved && AudioSession.naudioSession.State == AudioSessionState.AudioSessionStateActive)
                {
                    audioService.ResumeSession(AudioSession.naudioSession);
                }
            }

            public void OnVolumeChanged(float volume, bool isMuted)
            {
                audioService.UpdateSessionVolume(AudioSession.naudioSession);
            }
        }

        #region IMMNotificationClient
        public void OnDeviceStateChanged(string deviceId, DeviceState newState)
        {

        }

        public void OnDeviceAdded(string pwstrDeviceId)
        {

        }

        public void OnDeviceRemoved(string deviceId)
        {

        }

        public void OnDefaultDeviceChanged(DataFlow flow, Role role, string defaultDeviceId)
        {
            RegisterDeviceAndSession();
        }

        public void OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key)
        {

        }
        #endregion
    }
}
