using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using XTouchMini.Model;

namespace SoundControl.Abstractions
{
    public interface IXTouchService
    {
        XTouchMiniStandardController? RawController { get; }

        Layer CurrentLayer { get; }

        event EventHandler<ButtonEventArgs> OnButtonPressed;
        event EventHandler<KnobPressEventArgs> OnKnobPressed;
        event EventHandler<FaderEventArgs> OnFaderMoved;
        event EventHandler<KnobTurnedEventArgs> OnKnobTurned;

        void ConnectAsync();
    }
}
