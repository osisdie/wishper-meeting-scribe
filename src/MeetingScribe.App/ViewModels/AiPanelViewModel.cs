using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetingScribe.App.Helpers;
using MeetingScribe.Core.Services.Ai;
using MeetingScribe.Core.Services.Session;

namespace MeetingScribe.App.ViewModels;

public partial class AiPanelViewModel : ObservableObject
{
    private readonly OpenRouterAiService _aiService;
    private readonly MeetingSessionService _sessionService;

    [ObservableProperty]
    private string _aiOutput = string.Empty;

    [ObservableProperty]
    private bool _isProcessing;

    [ObservableProperty]
    private string _targetLanguage = "Traditional Chinese";

    public bool IsConfigured => _aiService.IsConfigured;

    public AiPanelViewModel(
        OpenRouterAiService aiService,
        MeetingSessionService sessionService)
    {
        _aiService = aiService;
        _sessionService = sessionService;
    }

    [RelayCommand]
    private async Task TranslateAsync(CancellationToken ct)
    {
        await RunAiTaskAsync(
            transcript => _aiService.TranslateAsync(transcript, TargetLanguage, ct),
            ct);
    }

    [RelayCommand]
    private async Task SummarizeAsync(CancellationToken ct)
    {
        await RunAiTaskAsync(
            transcript => _aiService.SummarizeAsync(transcript, ct),
            ct);
    }

    [RelayCommand]
    private async Task ExtractActionsAsync(CancellationToken ct)
    {
        await RunAiTaskAsync(
            transcript => _aiService.ExtractActionItemsAsync(transcript, ct),
            ct);
    }

    private async Task RunAiTaskAsync(
        Func<string, Task<string>> operation,
        CancellationToken ct)
    {
        var session = _sessionService.CurrentSession;
        if (session is null || session.Segments.Count == 0)
        {
            AiOutput = "No transcript available. Start recording first.";
            return;
        }

        if (!_aiService.IsConfigured)
        {
            AiOutput = "OpenRouter API key not configured. Go to Settings.";
            return;
        }

        IsProcessing = true;
        AiOutput = "Processing...";

        try
        {
            var transcript = session.GetFullTranscript();
            AiOutput = await operation(transcript);
        }
        catch (Exception ex)
        {
            AiOutput = $"Error: {ex.Message}";
        }
        finally
        {
            IsProcessing = false;
        }
    }
}
