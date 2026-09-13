using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using H.NotifyIcon;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Shapes;
using SoundControl.Abstractions;
using SoundControl.Presentation.ViewModels;
using SoundControl.Presentation.Views;
using SoundControl.Services;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.Foundation;
using Windows.Foundation.Collections;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace SoundControl
{
    /// <summary>
    /// Provides application-specific behavior to supplement the default Application class.
    /// </summary>
    public partial class App : Application
    {
        public static IHost Host { get; private set; }

        public static IServiceProvider Services => Host.Services;

        public static bool HandleClosedEvents { get; set; } = true;

        private Window? window;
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
            // Starting the window in a hidden state
            //window.Activate();
        }
    }
}
