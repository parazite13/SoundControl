using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Configuration;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppNotifications.Builder;
using Microsoft.Windows.AppNotifications;
using SoundControl.Abstractions;
using SoundControl.Models;
using SoundControl.Services;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Timers;
using System.Windows.Forms;
using XTouchMini.Model;
using Microsoft.UI.Dispatching;

namespace SoundControl.Presentation.ViewModels
{
    public partial class MainPageViewModel : ObservableObject, IDisposable
    {
        public ObservableCollection<AudioSessionViewModel> AudioSessionViewModels { get; } = new();

        [ObservableProperty]
        private AudioDeviceViewModel audioDeviceViewModel;

        private readonly IAudioService audioService;
        private readonly ISaveService saveService;
        private readonly IXTouchService xTouchService;

        private readonly DispatcherTimer dispatcherTimer = new();

        private readonly SoundControlProfile profile;

        private int currentAppIndex = 0;

        public MainPageViewModel(
            IAudioService audioService,
            IXTouchService xTouchService,
            ISaveService saveService,
            IConfiguration configuration
        )
        {
            this.audioService = audioService;
            this.saveService = saveService;
            this.xTouchService = xTouchService;

            xTouchService.ConnectAsync();

            audioService.OnDeviceChanged += AudioService_OnDeviceChanged;
            audioService.OnSessionAdded += AudioService_OnSessionAdded;
            audioService.OnSessionRemoved += AudioService_OnSessionRemoved;

            xTouchService.OnFaderMoved += XTouchService_OnFaderMoved;
            xTouchService.OnKnobTurned += XTouchService_OnKnobTurned;

            profile = saveService.LoadProfile();
            foreach (var session in profile.Sessions)
            {
                DummyAudioSession s = new()
                {
                    IsMuted = session.IsMuted,
                    Volume = session.Volume,
                    ProgramPath = session.ProgramPath,
                    Peak = 0,
                    PID = 0
                };
                AudioSessionViewModels.Add(new AudioSessionViewModel(s, this));
            }

            AudioSessionViewModels.CollectionChanged += AudioSessionViewModels_CollectionChanged;

            dispatcherTimer.Interval = TimeSpan.FromMilliseconds(5);
            dispatcherTimer.Tick += DispatcherTimer_Tick;
            dispatcherTimer.Start();

            // Using interop to register the foreground window change to highlight the targetted application
            windowEventCallback = WindowEventCallback;
            var windowEventHook = SetWinEventHook(
                        EVENT_SYSTEM_FOREGROUND, // eventMin
                        EVENT_SYSTEM_FOREGROUND, // eventMax
                        IntPtr.Zero,             // hmodWinEventProc
                        windowEventCallback,     // lpfnWinEventProc
                        0,                       // idProcess
                        0,                       // idThread
                        WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);

            if (windowEventHook == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }
        }


        #region Interop
        private WinEventProc windowEventCallback;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWinEventHook(int eventMin, int eventMax, IntPtr hmodWinEventProc, WinEventProc lpfnWinEventProc, int idProcess, int idThread, int dwflags);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern int UnhookWinEvent(IntPtr hWinEventHook);

        private delegate void WinEventProc(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

        private const int WINEVENT_INCONTEXT = 4;
        private const int WINEVENT_OUTOFCONTEXT = 0;
        private const int WINEVENT_SKIPOWNPROCESS = 2;
        private const int WINEVENT_SKIPOWNTHREAD = 1;

        private const int EVENT_SYSTEM_FOREGROUND = 3;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("kernel32")]
        private static extern bool AllocConsole();

        private void WindowEventCallback(IntPtr hWinEventHook, uint eventType, IntPtr hWnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
        {
            int index = -1;

            GetWindowThreadProcessId(hWnd, out uint pid);
            string? path = null;
            try
            {
                path = Process.GetProcessById((int)pid)?.MainModule?.FileName;
            }
            catch { }

            if(!string.IsNullOrEmpty(path))
            {
                AudioSessionViewModel? session = AudioSessionViewModels.FirstOrDefault(s => s.Session.ProgramPath == path);

                if (session != null)
                {
                    currentAppIndex = AudioSessionViewModels.IndexOf(session);
                    SyncXTouchState();
                    return;
                }
            }

            currentAppIndex = 0;
            SyncXTouchState();
        }
        #endregion
        
        public void SyncXTouchState()
        {
            if (xTouchService.RawController is not null)
            {
                for (var i = 0; i < AudioSessionViewModels.Count && i < 8; i++)
                {
                    var vmIndex = xTouchService.CurrentLayer switch
                    {
                        Layer.LayerA => i,
                        Layer.LayerB => i + 8,
                        _ or Layer.None => i,
                    };

                    if(vmIndex >= AudioSessionViewModels.Count)
                    {
                        xTouchService.RawController.SetKnobRingLights(i + 1, LedState.Off, 0);
                        continue;
                    }

                    var value = (int)float.Lerp(1, 13, AudioSessionViewModels[vmIndex].VolumeSliderValue / 100f);
                    xTouchService.RawController.SetKnobRingLights(i + 1, LedState.On, value);
                }

                if(currentAppIndex == 0)
                {
                    for (var i = 1; i <= 16; i++)
                    {
                        xTouchService.RawController.SetButtonState(i, LedState.Off);
                    }
                }
                else
                {
                    for (var i = 1; i <= 16; i++)
                    {
                        xTouchService.RawController.SetButtonState(i, i == currentAppIndex + 1 ? LedState.On : LedState.Off);
                    }
                }
            }
        }    

        private void XTouchService_OnKnobTurned(object? sender, XTouchMini.Model.KnobTurnedEventArgs e)
        {
            var index = (int)(e.Layer - 1) * 8 + e.Knob - 1;
            if (index < AudioSessionViewModels.Count) 
            {
                AudioSessionViewModels[index].Session.Volume = e.Value / 127f;
            }
        }

        private void XTouchService_OnFaderMoved(object? sender, XTouchMini.Model.FaderEventArgs e)
        {
            audioService.Device.Volume = e.Position / 127f;
        }

        private void AudioSessionViewModels_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            SaveProfile();
        }

        public void Dispose()
        {
            audioService.OnSessionAdded -= AudioService_OnSessionAdded;
            audioService.OnSessionRemoved -= AudioService_OnSessionRemoved;
            AudioSessionViewModels.CollectionChanged -= AudioSessionViewModels_CollectionChanged;

            dispatcherTimer.Stop();

            xTouchService.OnFaderMoved += XTouchService_OnFaderMoved;
            xTouchService.OnKnobTurned += XTouchService_OnKnobTurned;
        }

        public void SaveProfile()
        {
            if(AudioDeviceViewModel is not null)
            {
                saveService.SaveProfile(new SoundControlProfile()
                {
                    Device = AudioDeviceViewModel.Device.Name,
                    MasterVolume = AudioDeviceViewModel.Device?.Volume ?? 1,
                    Sessions = AudioSessionViewModels.Where(vm => !string.IsNullOrEmpty(vm.Session.ProgramPath)).Select(vm => new SoundControlSession()
                    {
                        IsMuted = vm.Session.IsMuted,
                        ProgramPath = vm.Session.ProgramPath,
                        Volume = vm.Session.Volume
                    }).ToList()
                });
            }
        }

        private void MidiTimer_Elapsed(object? sender, ElapsedEventArgs e)
        {
            SyncXTouchState();
        }

        private void AudioService_OnDeviceChanged(object? sender, AudioDeviceChangedEventArgs args)
        {
            AudioDeviceViewModel = new AudioDeviceViewModel(args.NewDevice, this);
            if(args.NewDevice.Name == profile.Device)
            {
                AudioDeviceViewModel.Device.Volume = profile.MasterVolume;
            }
        }

        private void DispatcherTimer_Tick(object? sender, object e)
        {
            foreach (var audioChannelViewModel in AudioSessionViewModels)
            {
                audioChannelViewModel.UpdateVisual();
            }
            AudioDeviceViewModel.UpdateVisual();
            SyncXTouchState();
        }

        private void AudioService_OnSessionRemoved(object? sender, IAudioSession e)
        {
            var vm = AudioSessionViewModels.FirstOrDefault(vm => vm.Session.ProgramPath == e.ProgramPath);
            if (vm is not null)
            {
                vm.Session = new DummyAudioSession()
                {
                    IsMuted = vm.Session.IsMuted,
                    ProgramPath = vm.Session.ProgramPath,
                    Volume = vm.Session.Volume
                };
            }
            else
            {
                AudioSessionViewModels.Remove(AudioSessionViewModels.Single(vm => vm.Session == e));
            }
        }

        private void AudioService_OnSessionAdded(object? sender, IAudioSession e)
        {
            var vm = AudioSessionViewModels.FirstOrDefault(vm => vm.Session.ProgramPath == e.ProgramPath);
            if (vm is not null)
            {
                vm.Session = e;
                var sessionProfile = profile.Sessions.FirstOrDefault(s => s.ProgramPath == vm.Session.ProgramPath);
                if(sessionProfile is not null)
                {
                    vm.Session.IsMuted = sessionProfile.IsMuted;
                    vm.Session.Volume = sessionProfile.Volume;
                }
            }
            else
            {
                AudioSessionViewModels.Add(new AudioSessionViewModel(e, this));
            }
        }
    }
}
