using SoundControl.Abstractions;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using XTouchMini.Model;

namespace SoundControl.Presentation.ViewModels.ButtonStateProvider;

public partial class FocusedAppButtonStatesProvider : IButtonStatesProvider
{
    private int currentAppIndex = 0;

    private readonly IXTouchService xTouchService;

    private readonly MainPageViewModel mainPageViewModel;

    public FocusedAppButtonStatesProvider(IXTouchService xTouchService, MainPageViewModel mainPageViewModel)
    {
        this.xTouchService = xTouchService;
        this.mainPageViewModel = mainPageViewModel;

        // Using interop to register the foreground window change to highlight the targetted application
        windowEventCallback = WindowEventCallback;
        var windowEventHook = SetWinEventHook(
                    EVENT_SYSTEM_FOREGROUND, // eventMin
                    EVENT_SYSTEM_FOREGROUND, // eventMax
                    IntPtr.Zero,             // hmodWinEventProc
                    windowEventCallback,     // lpfnWinEventProc
                    0,                       // idProcess
                    0,                       // idThread
                    WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);

        if (windowEventHook == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    public void UpdateButtonStates(IXTouchService xTouchService, IReadOnlyList<AudioSessionViewModel> audioSessionViewModels)
    {
        if(xTouchService.RawController == null)
        {
            return;
        }

        if (currentAppIndex == 0)
        {
            for (var i = 1; i <= 16; i++)
            {
                xTouchService.RawController.SetButtonState(i, LedState.Off);
            }
        }
        else
        {
            for (var i = 1; i <= 16; i++)
            {
                xTouchService.RawController.SetButtonState(i, i == currentAppIndex + 1 ? LedState.On : LedState.Off);
            }
        }
    }

    #region Interop
    private WinEventProc windowEventCallback;

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial IntPtr SetWinEventHook(int eventMin, int eventMax, IntPtr hmodWinEventProc, WinEventProc lpfnWinEventProc, int idProcess, int idThread, int dwflags);
    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial int UnhookWinEvent(IntPtr hWinEventHook);

    private delegate void WinEventProc(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

    private const int WINEVENT_INCONTEXT = 4;
    private const int WINEVENT_OUTOFCONTEXT = 0;
    private const int WINEVENT_SKIPOWNPROCESS = 2;
    private const int WINEVENT_SKIPOWNTHREAD = 1;

    private const int EVENT_SYSTEM_FOREGROUND = 3;

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    private void WindowEventCallback(IntPtr hWinEventHook, uint eventType, IntPtr hWnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
    {
        GetWindowThreadProcessId(hWnd, out uint pid);
        string? path = null;
        try
        {
            path = Process.GetProcessById((int)pid)?.MainModule?.FileName;
        }
        catch { }

        if (!string.IsNullOrEmpty(path))
        {
            AudioSessionViewModel? session = mainPageViewModel.AudioSessionViewModels.FirstOrDefault(s => s.Session.ProgramPath == path);

            if (session != null)
            {
                currentAppIndex =  mainPageViewModel.AudioSessionViewModels.IndexOf(session);
                UpdateButtonStates(xTouchService, mainPageViewModel.AudioSessionViewModels);
                return;
            }
        }

        currentAppIndex = 0;
        UpdateButtonStates(xTouchService, mainPageViewModel.AudioSessionViewModels);
    }
    #endregion
}
