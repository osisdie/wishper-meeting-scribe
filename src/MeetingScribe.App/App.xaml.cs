using System.Windows;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MeetingScribe.App.Helpers;
using MeetingScribe.App.ViewModels;
using MeetingScribe.App.Views;
using MeetingScribe.Core.Configuration;
using MeetingScribe.Core.Services.Ai;
using MeetingScribe.Core.Services.Audio;
using MeetingScribe.Core.Services.Export;
using MeetingScribe.Core.Services.Session;
using MeetingScribe.Core.Services.Transcription;

namespace MeetingScribe.App;

public partial class App : Application
{
    private IHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _host = Host.CreateDefaultBuilder()
            .ConfigureAppConfiguration((_, config) =>
            {
                config.SetBasePath(AppDomain.CurrentDomain.BaseDirectory);
                config.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
                config.AddJsonFile("appsettings.local.json", optional: true, reloadOnChange: true);
                config.AddEnvironmentVariables();
            })
            .ConfigureServices((context, services) =>
            {
                // Configuration
                services.Configure<AudioOptions>(
                    context.Configuration.GetSection(AudioOptions.Section));
                services.Configure<WhisperOptions>(
                    context.Configuration.GetSection(WhisperOptions.Section));
                services.Configure<OpenRouterOptions>(
                    context.Configuration.GetSection(OpenRouterOptions.Section));

                // Audio services
                services.AddSingleton<MicrophoneCaptureService>();
                services.AddSingleton<SystemAudioCaptureService>();

                // Transcription services
                services.AddHttpClient<WhisperModelManager>();
                services.AddSingleton<WhisperTranscriptionService>();
                services.AddSingleton<TranscriptionPipeline>();

                // Session & Export
                services.AddSingleton<MeetingSessionService>();
                services.AddSingleton<AutoSaveService>();
                services.AddSingleton<MarkdownExportService>();
                services.AddSingleton<ClipboardExportService>();

                // AI services
                services.AddHttpClient<OpenRouterAiService>();

                // ViewModels
                services.AddSingleton<MainViewModel>();
                services.AddSingleton<AiPanelViewModel>();
                services.AddSingleton<SettingsViewModel>();

                // Helpers
                services.AddSingleton<GlobalHotkeyManager>();

                // Views
                services.AddSingleton<MainWindow>();
            })
            .Build();

        await _host.StartAsync();

        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }
        base.OnExit(e);
    }
}
