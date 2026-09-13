using SoundControl.Abstractions;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SoundControl.Presentation.ViewModels.ButtonStateProvider;

public class PeakUpdateButtonStatesProvider : IButtonStatesProvider
{
    private readonly MainPageViewModel mainPageViewModel;
    private readonly IXTouchService xTouchService;

    private readonly Task peakUpdateTask;

    private readonly float[] peaks = new float[16];

    private const float peakThreshold = 0.02f;

    public PeakUpdateButtonStatesProvider(IXTouchService xTouchService, MainPageViewModel mainPageViewModel)
    {
        this.xTouchService = xTouchService;
        this.mainPageViewModel = mainPageViewModel;
        this.peakUpdateTask = Task.Run(() =>
        {
            while (true)
            {
                foreach (var sessionViewModel in mainPageViewModel.AudioSessionViewModels)
                {
                    int index = mainPageViewModel.AudioSessionViewModels.IndexOf(sessionViewModel);
                    peaks[index] = sessionViewModel.Session.Peak;
                }
                Thread.Sleep(2);
            }
        });
    }

    public void UpdateButtonStates()
    {
        if(xTouchService.RawController == null)
        {
            return;
        }

        List<int> newPeakIndexes = [];

        for (int i = 0; i < 16 && i < mainPageViewModel.AudioSessionViewModels.Count; i++)
        {
            if (Math.Abs(mainPageViewModel.AudioSessionViewModels[i].Session.Peak - peaks[i]) > peakThreshold)
            {
                newPeakIndexes.Add(i);
            }
        }

        for (int i = 0; i < 16; i++)
        {
            xTouchService.RawController.SetButtonState(i + 1, XTouchMini.Model.LedState.Off);
        }

        foreach (int i in newPeakIndexes)
        {
            xTouchService.RawController.SetButtonState(i + 1, XTouchMini.Model.LedState.On);
        }
    }
}
