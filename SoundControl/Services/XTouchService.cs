using Microsoft.Extensions.Logging;
using SoundControl.Abstractions;
using System;
using XTouchMini.Model;

namespace SoundControl.Services
{
    public class XTouchService(ILogger<XTouchService> logger) : IXTouchService, IDisposable
    {
        private const string midiPort = "X-TOUCH MINI";

        private readonly ILogger<XTouchService> logger = logger;

        private XTouchMiniMackieController? rawController;
        public XTouchMiniMackieController? RawController => rawController;

        public Layer CurrentLayer 
        { 
            get; 
            private set
            {
                if(field != value)
                {
                    rawController?.SetLayerButtonLedState(field, LedState.Off);
                    field = value;
                    rawController?.SetLayerButtonLedState(field, LedState.On);
                }
            }
        }

        public event EventHandler<ButtonEventArgs> OnButtonPressed;
        public event EventHandler<KnobPressEventArgs> OnKnobPressed;
        public event EventHandler<FaderEventArgs> OnFaderMoved;
        public event EventHandler<KnobTurnedEventArgs> OnKnobTurned;

        public async void ConnectAsync()
        {
            rawController = await XTouchMiniMackieController.ConnectAsync(logger, midiPort);
            rawController.Reset();

            rawController.ButtonDown += Controller_ButtonDown;
            rawController.KnobDown += Controller_KnobDown;
            rawController.KnobTurned += Controller_KnobTurned;
            rawController.FaderMoved += Controller_FaderMoved;

            CurrentLayer = Layer.LayerA;
        }

        private void Controller_KnobTurned(object? sender, KnobTurnedEventArgs e)
        {
            KnobTurnedEventArgs relativeEvent;

            // For mackie controller, the value is 64+n when turned down, so we override it to only get the relative value
            if (e.Value > 64)
            {
                relativeEvent = new KnobTurnedEventArgs(e.Knob, CurrentLayer, 64 - e.Value);
            }
            else
            {
                relativeEvent = new KnobTurnedEventArgs(e.Knob, CurrentLayer, e.Value);
            }
            
            OnKnobTurned?.Invoke(this, relativeEvent);
        }

        private void Controller_FaderMoved(object? sender, FaderEventArgs e)
        {
            OnFaderMoved?.Invoke(this, e);
        }

        private void Controller_KnobDown(object? sender, KnobPressEventArgs e)
        {
            OnKnobPressed?.Invoke(this, e);
        }

        private void Controller_ButtonDown(object? sender, ButtonEventArgs e)
        {
            if(e.Button == 0)
            {
                CurrentLayer = e.Layer;
            }
            else if (e.Button <= 8)
            {
                CurrentLayer = Layer.LayerA;
            }
            else
            {
                CurrentLayer = Layer.LayerB;
            }
            ButtonEventArgs args = new(e.Button, CurrentLayer, e.Down);
            OnButtonPressed?.Invoke(this, args);
        }

        public void Dispose()
        {
            if(rawController is not null)
            {
                rawController.ButtonDown -= Controller_ButtonDown;
                rawController.KnobDown -= Controller_KnobDown;
                rawController.KnobTurned -= Controller_KnobTurned;
                rawController.FaderMoved -= Controller_FaderMoved;
            }

            _ = rawController?.DisposeAsync();
        }
    }
}
