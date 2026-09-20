using SoundControl.Abstractions;
using System.Collections.Generic;
using XTouchMini.Model;

namespace SoundControl.Presentation.ViewModels.ButtonStateProvider;

public class ActiveSessionButtonStatesProvider : IButtonStatesProvider
{
    public void UpdateButtonStates(IXTouchService xTouchService, IReadOnlyList<AudioSessionViewModel> audioSessionViewModels)
    {
        for (int i = 0; i < 16; i++)
        {
            if (i < audioSessionViewModels.Count)
            {
                xTouchService.RawController?.SetButtonState(i + 1, audioSessionViewModels[i].Session.Active ? LedState.On : LedState.Off);
            }
            else
            {
                xTouchService.RawController?.SetButtonState(i + 1, LedState.Off);
            }
        }
    }
}
