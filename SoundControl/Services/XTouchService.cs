using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.UI.Xaml;
using SoundControl.Abstractions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using XTouchMini.Model;

namespace SoundControl.Services
{
    public class XTouchService(ILogger<XTouchService> logger) : IXTouchService, IDisposable
    {
        private const string midiPort = "X-TOUCH MINI";

        private readonly ILogger<XTouchService> logger = logger;

        private XTouchMiniStandardController? rawController;
        public XTouchMiniStandardController? RawController => rawController;

        public Layer CurrentLayer { get; private set; } = Layer.LayerA;

        public event EventHandler<ButtonEventArgs> OnButtonPressed;
        public event EventHandler<KnobPressEventArgs> OnKnobPressed;
        public event EventHandler<FaderEventArgs> OnFaderMoved;
        public event EventHandler<KnobTurnedEventArgs> OnKnobTurned;

        public async void ConnectAsync()
        {
            rawController = await XTouchMiniStandardController.ConnectAsync(logger, midiPort);
            /*
            for(var i = 1; i <= 16; i++)
            {
                rawController.SetKnobRingStyle(i, KnobRingStyle.Single);
            }
            */

            rawController.SetActiveLayer(CurrentLayer);

            rawController.ButtonDown += Controller_ButtonDown;
            rawController.KnobDown += Controller_KnobDown;
            rawController.KnobTurned += Controller_KnobTurned;
            rawController.FaderMoved += Controller_FaderMoved;
        }

        private void Controller_KnobTurned(object? sender, KnobTurnedEventArgs e)
        {
            OnKnobTurned?.Invoke(this, e);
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
            CurrentLayer = e.Button <= 8 ? Layer.LayerA : Layer.LayerB;
            rawController.SetActiveLayer(CurrentLayer);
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
