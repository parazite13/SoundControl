using SoundControl.Abstractions;
using System;
using System.Collections.Generic;
using XTouchMini.Model;

namespace SoundControl.Presentation.ViewModels.ButtonStateProvider;

public class VuMeterButtonStatesProvider : IButtonStatesProvider
{
    private const float peakThresholdLow = 0.02f;   // Threshold for lower LED
    private const float peakThresholdHigh = 0.10f;   // Threshold for upper LED

    public void UpdateButtonStates(IXTouchService xTouchService, IReadOnlyList<AudioSessionViewModel> audioSessionViewModels)
    {
        int layerOffset = xTouchService.CurrentLayer == Layer.LayerA ? 0 : 8; // Offset for Layer B
        for (int sessionIndex = layerOffset; sessionIndex < 8 + layerOffset && sessionIndex < audioSessionViewModels.Count; sessionIndex++)
        {
            IAudioSession session = audioSessionViewModels[sessionIndex].Session;
            float currentPeak = session.Peak * session.Volume;

            // Lower LED
            int lowerButtonIndex = 9 + sessionIndex - layerOffset;
            LedState lowerLedState = currentPeak > peakThresholdLow ? LedState.On : LedState.Off;
            xTouchService.RawController?.SetButtonState(lowerButtonIndex, lowerLedState);

            // Upper LED
            int upperButtonIndex = 1 + sessionIndex - layerOffset;
            LedState upperLedState = currentPeak > peakThresholdHigh ? LedState.On : LedState.Off;
            xTouchService.RawController?.SetButtonState(upperButtonIndex, upperLedState);
        }

        // Set the remaining buttons to Off
        for (int i = Math.Max(audioSessionViewModels.Count - layerOffset, 0); i < 8; i++)
        {
            xTouchService.RawController?.SetButtonState(1 + i, LedState.Off);
            xTouchService.RawController?.SetButtonState(9 + i, LedState.Off);
        }
    }
}
