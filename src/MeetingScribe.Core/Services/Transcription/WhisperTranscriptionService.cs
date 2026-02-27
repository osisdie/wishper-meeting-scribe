using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MeetingScribe.Core.Configuration;
using Whisper.net;

namespace MeetingScribe.Core.Services.Transcription;

/// <summary>
/// Thread-safe wrapper around Whisper.net for processing audio chunks.
/// Uses SemaphoreSlim to ensure only one transcription runs at a time.
/// </summary>
public sealed class WhisperTranscriptionService : IDisposable
{
    private readonly ILogger<WhisperTranscriptionService> _logger;
    private readonly WhisperOptions _options;
    private readonly WhisperModelManager _modelManager;
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    private WhisperProcessor? _processor;
    private bool _initialized;

    public WhisperTranscriptionService(
        ILogger<WhisperTranscriptionService> logger,
        IOptions<WhisperOptions> options,
        WhisperModelManager modelManager)
    {
        _logger = logger;
        _options = options.Value;
        _modelManager = modelManager;
    }

    public bool IsInitialized => _initialized;

    public async Task InitializeAsync(
        IProgress<double>? downloadProgress = null,
        CancellationToken ct = default)
    {
        await _modelManager.EnsureModelAsync(downloadProgress, ct);

        var builder = WhisperFactory.FromPath(_modelManager.ModelFilePath);
        _processor = builder.CreateBuilder()
            .WithLanguage(_options.Language)
            .WithThreads(_options.ThreadCount)
            .Build();

        _initialized = true;
        _logger.LogInformation("Whisper processor initialized (model={Model}, lang={Lang})",
            _options.ModelName, _options.Language);
    }

    public async Task<string> TranscribeAsync(float[] samples, CancellationToken ct = default)
    {
        if (_processor is null)
            throw new InvalidOperationException("Whisper not initialized. Call InitializeAsync first.");

        await _semaphore.WaitAsync(ct);
        try
        {
            var segments = new List<string>();

            await foreach (var segment in _processor.ProcessAsync(samples, ct))
            {
                var text = segment.Text.Trim();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    segments.Add(text);
                }
            }

            return string.Join(" ", segments);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public void Dispose()
    {
        _processor?.Dispose();
        _semaphore.Dispose();
    }
}
