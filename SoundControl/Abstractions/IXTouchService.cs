using System;
using XTouchMini.Model;

namespace SoundControl.Abstractions;

public interface IXTouchService
{
    XTouchMiniMackieController? RawController { get; }

    Layer CurrentLayer { get; }

    event EventHandler<ButtonEventArgs> OnButtonPressed;
    event EventHandler<KnobPressEventArgs> OnKnobPressed;
    event EventHandler<FaderEventArgs> OnFaderMoved;
    event EventHandler<KnobTurnedEventArgs> OnKnobTurned;

    void ConnectAsync();
}
