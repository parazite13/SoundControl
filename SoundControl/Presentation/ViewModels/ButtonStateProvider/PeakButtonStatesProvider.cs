using SoundControl.Abstractions;
using System;
using System.Collections.Generic;
using XTouchMini.Model;

namespace SoundControl.Presentation.ViewModels.ButtonStateProvider;

public class PeakButtonStatesProvider : IButtonStatesProvider
{
    private const float peakThreshold = 0.05f;
    private const float minBlinkFrequency = 4f;
    private const float maxBlinkFrequency = 20f;

    public void UpdateButtonStates(IXTouchService xTouchService, IReadOnlyList<AudioSessionViewModel> audioSessionViewModels)
    {
        long currentTimeMs = Environment.TickCount64;

        for (int i = 0; i < 16; i++)
        {
            if (i < audioSessionViewModels.Count)
            {
                float currentPeak = audioSessionViewModels[i].Session.Peak;
                float volumePercent = audioSessionViewModels[i].Session.Volume;

                // If the signal is below the threshold, turn off the LED
                if (currentPeak > peakThreshold)
                {
                    // Compute the blink frequency based on both peak level and volume
                    // Frequency increases with volume: minFreq at 0%, maxFreq at 100%
                    float blinkFrequency = minBlinkFrequency + (maxBlinkFrequency - minBlinkFrequency) * volumePercent;

                    // Convert frequency to interval in milliseconds multiplied by 2 for a full cycle (ON + OFF)
                    long blinkIntervalMs = (long)(1000 / (2 * blinkFrequency));

                    // Alternate between ON and OFF based on the elapsed time
                    bool isOn = (currentTimeMs / blinkIntervalMs) % 2 == 0;
                    xTouchService.RawController?.SetButtonState(i + 1, isOn ? LedState.On : LedState.Off);
                }
                else
                {
                    // No signal above the threshold, turn off the LED
                    xTouchService.RawController?.SetButtonState(i + 1, LedState.Off);
                }
            }
            else
            {
                xTouchService.RawController?.SetButtonState(i + 1, LedState.Off);
            }
        }
    }
}
