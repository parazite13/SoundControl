using SoundControl.Abstractions;
using System.Collections.Generic;
using XTouchMini.Model;

namespace SoundControl.Presentation.ViewModels.KnobStateProvider;

public class PeakKnobStatesProvider : IKnobStatesProvider
{
    public void UpdateKnobStates(IXTouchService xTouchService, IReadOnlyList<AudioSessionViewModel> audioSessionViewModels)
    { 
        for (var i = 0; i < audioSessionViewModels.Count && i < 8; i++)
        {
            var vmIndex = xTouchService.CurrentLayer switch
            {
                Layer.LayerA => i,
                Layer.LayerB => i + 8,
                _ or Layer.None => i,
            };

            if (vmIndex >= audioSessionViewModels.Count)
            {
                xTouchService.RawController?.SetKnobRingLights(i + 1, KnobRingStyle.Fan, 0);
                continue;
            }

            var session = audioSessionViewModels[vmIndex].Session;
            var peakScaled = session.Volume * session.Peak * 2;
            var value = audioSessionViewModels[vmIndex].Offline ?
                0 : (int)float.Lerp(1, 11, peakScaled);
            xTouchService.RawController?.SetKnobRingLights(i + 1, KnobRingStyle.Fan, value);
        }
    }
}
