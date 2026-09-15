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
using SoundControl.Presentation.ViewModels.ButtonStateProvider;
using System.Threading;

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
        private readonly System.Timers.Timer timer = new();

        private readonly SoundControlProfile profile;

        private readonly IButtonStatesProvider buttonStatesProvider;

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

            timer.Interval = 1;
            timer.Elapsed += Timer_Elapsed;
            timer.AutoReset = true;
            timer.Start();

            // Button state provider initialization
            buttonStatesProvider = configuration.GetValue<string>("ButtonStateProvider") switch
            {
                "ActiveApp" => new ActiveAppButtonStatesProvider(xTouchService, this),
                "PeakUpdate" => new PeakUpdateButtonStatesProvider(xTouchService, this),
                _ => new PeakUpdateButtonStatesProvider(xTouchService, this),
            };
        }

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
                        //xTouchService.RawController.SetKnobRingLights(i + 1, LedState.Off, 0);
                        xTouchService.RawController.SetKnobRingLights(i + 1, KnobRingStyle.Fan, 0);
                        continue;
                    }

                    var value = AudioSessionViewModels[vmIndex].Offline ?
                        0 : (int)float.Lerp(1, 11, AudioSessionViewModels[vmIndex].Session.Volume);
                    xTouchService.RawController.SetKnobRingLights(i + 1, KnobRingStyle.Fan, value);
                }

                buttonStatesProvider?.UpdateButtonStates();
            }
        }    

        private void XTouchService_OnKnobTurned(object? sender, XTouchMini.Model.KnobTurnedEventArgs e)
        {
            var index = (Math.Max(0, (int)e.Layer - 1) * 8 + e.Knob - 1);
            if (index < AudioSessionViewModels.Count) 
            {
                AudioSessionViewModels[index].VolumeSliderValue += e.Value;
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

            timer.Stop();
            timer.Dispose();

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
        }

        private void Timer_Elapsed(object? sender, ElapsedEventArgs e)
        {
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
