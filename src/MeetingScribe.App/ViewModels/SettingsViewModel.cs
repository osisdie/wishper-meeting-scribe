using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Options;
using MeetingScribe.Core.Configuration;

namespace MeetingScribe.App.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly OpenRouterOptions _openRouterOptions;
    private readonly WhisperOptions _whisperOptions;

    [ObservableProperty] private string _apiKey = string.Empty;
    [ObservableProperty] private string _model = string.Empty;
    [ObservableProperty] private string _whisperModel = string.Empty;
    [ObservableProperty] private double _chunkDuration = 5.0;
    [ObservableProperty] private bool _isSaved;

    public string[] AvailableWhisperModels { get; } =
        ["tiny", "base", "small", "medium", "large"];

    public SettingsViewModel(
        IOptions<OpenRouterOptions> openRouterOptions,
        IOptions<WhisperOptions> whisperOptions)
    {
        _openRouterOptions = openRouterOptions.Value;
        _whisperOptions = whisperOptions.Value;

        ApiKey = _openRouterOptions.ApiKey;
        Model = _openRouterOptions.Model;
        WhisperModel = _whisperOptions.ModelName;
    }

    [RelayCommand]
    private void Save()
    {
        _openRouterOptions.ApiKey = ApiKey;
        _openRouterOptions.Model = Model;
        _whisperOptions.ModelName = WhisperModel;

        IsSaved = true;
        Task.Delay(2000).ContinueWith(_ => IsSaved = false);
    }
}
