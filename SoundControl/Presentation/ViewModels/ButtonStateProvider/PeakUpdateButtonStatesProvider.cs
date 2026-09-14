using SoundControl.Abstractions;
using System;
using System.Threading.Tasks;

namespace SoundControl.Presentation.ViewModels.ButtonStateProvider;

public class PeakUpdateButtonStatesProvider(IXTouchService xTouchService, MainPageViewModel mainPageViewModel) : IButtonStatesProvider
{
    private const float peakThreshold = 0.02f;
    private const float minBlinkFrequency = 0f;
    private const float maxBlinkFrequency = 10f;

    public void UpdateButtonStates()
    {
        if(xTouchService.RawController == null)
        {
            return;
        }

        long currentTimeMs = Environment.TickCount64;

        for (int i = 0; i < 16; i++)
        {
            if (i < mainPageViewModel.AudioSessionViewModels.Count)
            {
                float currentPeak = mainPageViewModel.AudioSessionViewModels[i].Session.Peak;
                float volumePercent = mainPageViewModel.AudioSessionViewModels[i].VolumeSliderValue; // 0-100

                // If the signal is below the threshold, turn off the LED
                if (currentPeak > peakThreshold)
                {
                    // Compute the blink frequency based on both peak level and volume
                    // Frequency increases with volume: minFreq at 0%, maxFreq at 100%
                    float volumeMultiplier = volumePercent / 100f; // Convert to 0-1 range
                    float blinkFrequency = minBlinkFrequency + (maxBlinkFrequency - minBlinkFrequency) * volumeMultiplier;

                    // Convert frequency to interval in milliseconds multiplied by 2 for a full cycle (ON + OFF)
                    long blinkIntervalMs = (long)(1000 / (2 * blinkFrequency));

                    // Alternate between ON and OFF based on the elapsed time
                    bool isOn = (currentTimeMs / blinkIntervalMs) % 2 == 0;
                    xTouchService.RawController.SetButtonState(i + 1, isOn ? XTouchMini.Model.LedState.On : XTouchMini.Model.LedState.Off);
                }
                else
                {
                    // No signal above the threshold, turn off the LED
                    xTouchService.RawController.SetButtonState(i + 1, XTouchMini.Model.LedState.Off);
                }
            }
            else
            {
                xTouchService.RawController.SetButtonState(i + 1, XTouchMini.Model.LedState.Off);
            }
        }
    }
}
