using SoundControl.Abstractions;
using System.Collections.Generic;
using XTouchMini.Model;

namespace SoundControl.Presentation.ViewModels.KnobStateProvider;

public interface IKnobStatesProvider
{
    void UpdateKnobStates(IXTouchService xTouchService, IReadOnlyList<AudioSessionViewModel> audioSessionViewModels);
}
