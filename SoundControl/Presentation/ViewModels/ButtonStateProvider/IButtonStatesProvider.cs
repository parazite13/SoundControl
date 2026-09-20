using SoundControl.Abstractions;
using System.Collections.Generic;
using XTouchMini.Model;

namespace SoundControl.Presentation.ViewModels.ButtonStateProvider;

public interface IButtonStatesProvider
{
    void UpdateButtonStates(IXTouchService xTouchService, IReadOnlyList<AudioSessionViewModel> audioSessionViewModels);
}
