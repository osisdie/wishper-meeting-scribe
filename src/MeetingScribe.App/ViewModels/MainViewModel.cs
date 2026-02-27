using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MeetingScribe.App.Helpers;
using MeetingScribe.Core.Models;
using MeetingScribe.Core.Services.Audio;
using MeetingScribe.Core.Services.Export;
using MeetingScribe.Core.Services.Session;
using MeetingScribe.Core.Services.Transcription;

namespace MeetingScribe.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly MicrophoneCaptureService _micCapture;
    private readonly SystemAudioCaptureService _speakerCapture;
    private readonly TranscriptionPipeline _pipeline;
    private readonly WhisperTranscriptionService _whisper;
    private readonly MeetingSessionService _sessionService;
    private readonly AutoSaveService _autoSave;
    private readonly MarkdownExportService _markdownExport;
    private readonly ClipboardExportService _clipboardExport;

    public AiPanelViewModel AiPanel { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ToggleRecordingCommand))]
    private bool _isWhisperReady;

    [ObservableProperty]
    private bool _isRecording;

    [ObservableProperty]
    private bool _isMicEnabled = true;

    [ObservableProperty]
    private bool _isSpeakerEnabled;

    [ObservableProperty]
    private string _statusText = "Initializing Whisper model...";

    [ObservableProperty]
    private double _downloadProgress;

    [ObservableProperty]
    private bool _isDownloading;

    [ObservableProperty]
    private string _recordingDuration = "00:00:00";

    public ObservableCollection<TranscriptSegment> Segments { get; } = [];

    public MainViewModel(
        MicrophoneCaptureService micCapture,
        SystemAudioCaptureService speakerCapture,
        TranscriptionPipeline pipeline,
        WhisperTranscriptionService whisper,
        MeetingSessionService sessionService,
        AutoSaveService autoSave,
        MarkdownExportService markdownExport,
        ClipboardExportService clipboardExport,
        AiPanelViewModel aiPanel)
    {
        _micCapture = micCapture;
        _speakerCapture = speakerCapture;
        _pipeline = pipeline;
        _whisper = whisper;
        _sessionService = sessionService;
        _autoSave = autoSave;
        _markdownExport = markdownExport;
        _clipboardExport = clipboardExport;
        AiPanel = aiPanel;

        _pipeline.SegmentTranscribed += OnSegmentTranscribed;
        _pipeline.ErrorOccurred += OnPipelineError;

        _micCapture.AudioChunkReady += OnMicAudio;
        _speakerCapture.AudioChunkReady += OnSpeakerAudio;
    }

    public async Task InitializeAsync()
    {
        try
        {
            IsDownloading = true;
            var progress = new Progress<double>(p =>
            {
                DownloadProgress = p * 100;
                StatusText = $"Downloading Whisper model... {p:P0}";
            });

            await _whisper.InitializeAsync(progress);
            IsWhisperReady = true;
            IsDownloading = false;
            StatusText = "Ready — press Record or Ctrl+Shift+R to start";
        }
        catch (Exception ex)
        {
            StatusText = $"Failed to load Whisper: {ex.Message}";
            IsDownloading = false;
        }
    }

    [RelayCommand(CanExecute = nameof(IsWhisperReady))]
    private void ToggleRecording()
    {
        if (IsRecording)
            StopRecording();
        else
            StartRecording();
    }

    private void StartRecording()
    {
        _sessionService.StartSession();
        Segments.Clear();

        _pipeline.Start();

        if (IsMicEnabled)
            _micCapture.StartCapture();
        if (IsSpeakerEnabled)
            _speakerCapture.StartCapture();

        _autoSave.Start();

        IsRecording = true;
        StatusText = "Recording...";
        StartDurationTimer();
    }

    private void StopRecording()
    {
        _micCapture.StopCapture();
        _speakerCapture.StopCapture();
        _pipeline.Stop();
        _autoSave.Stop();
        _sessionService.EndSession();

        IsRecording = false;
        StopDurationTimer();
        StatusText = $"Stopped — {Segments.Count} segments captured";
    }

    partial void OnIsMicEnabledChanged(bool value)
    {
        if (!IsRecording) return;

        if (value)
            _micCapture.StartCapture();
        else
            _micCapture.StopCapture();
    }

    partial void OnIsSpeakerEnabledChanged(bool value)
    {
        if (!IsRecording) return;

        if (value)
            _speakerCapture.StartCapture();
        else
            _speakerCapture.StopCapture();
    }

    [RelayCommand]
    private void ExportMarkdown()
    {
        var session = _sessionService.CurrentSession;
        if (session is null || session.Segments.Count == 0)
        {
            StatusText = "Nothing to export";
            return;
        }

        try
        {
            var path = _markdownExport.Export(session);
            StatusText = $"Exported to {path}";
        }
        catch (Exception ex)
        {
            StatusText = $"Export failed: {ex.Message}";
        }
    }

    [RelayCommand]
    private void CopyToClipboard()
    {
        var session = _sessionService.CurrentSession;
        if (session is null || session.Segments.Count == 0)
        {
            StatusText = "Nothing to copy";
            return;
        }

        var text = _clipboardExport.FormatForClipboard(session);
        Clipboard.SetText(text);
        StatusText = "Transcript copied to clipboard";
    }

    [RelayCommand]
    private void ClearTranscript()
    {
        Segments.Clear();
        StatusText = "Transcript cleared";
    }

    private void OnSegmentTranscribed(object? sender, TranscriptSegment segment)
    {
        DispatcherHelper.RunOnUI(() =>
        {
            Segments.Add(segment);
            _sessionService.AddSegment(segment);
        });
    }

    private void OnPipelineError(object? sender, string error)
    {
        DispatcherHelper.RunOnUI(() => StatusText = error);
    }

    private void OnMicAudio(object? sender, AudioChunkEventArgs e) =>
        _pipeline.FeedAudio(e.Samples, AudioSourceType.Microphone);

    private void OnSpeakerAudio(object? sender, AudioChunkEventArgs e) =>
        _pipeline.FeedAudio(e.Samples, AudioSourceType.SystemAudio);

    #region Duration Timer

    private System.Threading.Timer? _durationTimer;

    private void StartDurationTimer()
    {
        _durationTimer = new System.Threading.Timer(_ =>
        {
            var session = _sessionService.CurrentSession;
            if (session is null) return;
            DispatcherHelper.RunOnUI(() =>
                RecordingDuration = session.Duration.ToString(@"hh\:mm\:ss"));
        }, null, 0, 1000);
    }

    private void StopDurationTimer()
    {
        _durationTimer?.Dispose();
        _durationTimer = null;
    }

    #endregion
}
