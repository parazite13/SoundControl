using System;
using System.Runtime.InteropServices;
using System.Threading;
using H.NotifyIcon;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using SoundControl.Abstractions;
using SoundControl.Presentation.ViewModels;
using SoundControl.Services;

namespace SoundControl;

/// <summary>
/// Provides application-specific behavior to supplement the default Application class.
/// </summary>
public partial class App : Application
{
    public static IHost Host { get; private set; }

    public static IServiceProvider Services => Host.Services;

    public static bool HandleClosedEvents { get; set; } = true;

    private const string SingleInstanceMutexName = "Local\\SoundControl.cb495693-5257-43cc-b02a-71b10335ab5d";
    private const string ActivationEventName = "Local\\SoundControl.Activate.cb495693-5257-43cc-b02a-71b10335ab5d";

    private Window? window;
    private readonly DispatcherQueue dispatcherQueue;
    private Mutex? singleInstanceMutex;
    private EventWaitHandle? activationEvent;
    private RegisteredWaitHandle? activationWaitRegistration;
    private bool activationPending;

    public Window? MainWindow => window;

    [DllImport("kernel32.dll")]
    public static extern Int32 AllocConsole();

    /// <summary>
    /// Initializes the singleton application object.  This is the first line of authored code
    /// executed, and as such is the logical equivalent of main() or WinMain().
    /// </summary>
    public App()
    {
        this.InitializeComponent();
        dispatcherQueue = DispatcherQueue.GetForCurrentThread()
            ?? throw new InvalidOperationException("The application UI dispatcher is unavailable.");

        singleInstanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out bool isFirstInstance);
        if (!isFirstInstance)
        {
            singleInstanceMutex.Dispose();
            singleInstanceMutex = null;
            SignalPrimaryInstance();
            Environment.Exit(0);
            return;
        }

        activationEvent = new EventWaitHandle(
            initialState: false,
            EventResetMode.AutoReset,
            ActivationEventName);
        activationWaitRegistration = ThreadPool.RegisterWaitForSingleObject(
            activationEvent,
            (_, _) => OnActivationRequested(),
            state: null,
            timeout: Timeout.InfiniteTimeSpan,
            executeOnlyOnce: false);

#if DEBUG
        //AllocConsole();
#endif
    }

    /// <summary>
    /// Invoked when the application is launched.
    /// </summary>
    /// <param name="args">Details about the launch request and process.</param>
    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        Host = Microsoft.Extensions.Hosting.Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddTransient<MainPageViewModel>();

                services.AddSingleton<IXTouchService, XTouchService>();
                services.AddSingleton<IAudioService, AudioService>();
                services.AddSingleton<ISaveService, SaveService>();
            })
            .ConfigureHostConfiguration(host =>
            {
                host.AddJsonFile(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json"));
            })
            .Build();

        window = new MainWindow();
        window.Closed += (sender, args) =>
        {
            if (HandleClosedEvents)
            {
                args.Handled = true;
                window.Hide();
            }
        };

        if (activationPending)
        {
            activationPending = false;
            ((MainWindow)window).ToggleActivation();
        }

        window.Activate();
    }

    private void SignalPrimaryInstance()
    {
        for (int attempt = 0; attempt < 100; attempt++)
        {
            try
            {
                using var primaryActivationEvent = EventWaitHandle.OpenExisting(ActivationEventName);
                if (!primaryActivationEvent.Set())
                {
                    throw new InvalidOperationException("Unable to signal the running application instance.");
                }

                return;
            }
            catch (WaitHandleCannotBeOpenedException) when (attempt < 99)
            {
                Thread.Sleep(50);
            }
        }

        throw new InvalidOperationException("The running application instance did not become ready to receive activation.");
    }

    private void OnActivationRequested()
    {
        GC.KeepAlive(singleInstanceMutex);

        if (!dispatcherQueue.TryEnqueue(() =>
        {
            if (window is null)
            {
                activationPending = true;
                return;
            }

            ((MainWindow)window).ToggleActivation();
        }))
        {
            throw new InvalidOperationException("Unable to dispatch the application activation request.");
        }
    }
}
