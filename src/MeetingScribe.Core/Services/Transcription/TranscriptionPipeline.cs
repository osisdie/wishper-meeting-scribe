using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MeetingScribe.Core.Configuration;
using MeetingScribe.Core.Models;
using MeetingScribe.Core.Services.Audio;

namespace MeetingScribe.Core.Services.Transcription;

/// <summary>
/// Orchestrates the full audio-to-text pipeline:
/// 1. Accumulates audio samples from capture services into per-source ring buffers
/// 2. Timer-based chunking extracts segments at configurable intervals
/// 3. Chunks are queued to a Channel for sequential Whisper processing
/// 4. Results are dispatched as TranscriptSegment events
/// </summary>
public sealed class TranscriptionPipeline : IDisposable
{
    private readonly ILogger<TranscriptionPipeline> _logger;
    private readonly AudioOptions _audioOptions;
    private readonly WhisperTranscriptionService _whisper;

    private readonly Channel<AudioJob> _jobChannel;
    private readonly Dictionary<AudioSourceType, List<float>> _buffers = new()
    {
        [AudioSourceType.Microphone] = [],
        [AudioSourceType.SystemAudio] = []
    };

    private readonly object _bufferLock = new();
    private System.Threading.Timer? _chunkTimer;
    private CancellationTokenSource? _cts;
    private Task? _processingTask;
    private bool _running;

    public event EventHandler<TranscriptSegment>? SegmentTranscribed;
    public event EventHandler<string>? ErrorOccurred;

    public TranscriptionPipeline(
        ILogger<TranscriptionPipeline> logger,
        IOptions<AudioOptions> audioOptions,
        WhisperTranscriptionService whisper)
    {
        _logger = logger;
        _audioOptions = audioOptions.Value;
        _whisper = whisper;

        _jobChannel = Channel.CreateBounded<AudioJob>(new BoundedChannelOptions(50)
        {
            FullMode = BoundedChannelFullMode.DropOldest
        });
    }

    public void Start()
    {
        if (_running) return;

        _cts = new CancellationTokenSource();
        _running = true;

        _processingTask = Task.Run(() => ProcessJobsAsync(_cts.Token));

        var chunkMs = (int)(_audioOptions.ChunkDurationSeconds * 1000);
        _chunkTimer = new System.Threading.Timer(
            OnChunkTimer, null, chunkMs, chunkMs);

        _logger.LogInformation("Transcription pipeline started (chunk={Chunk}s)",
            _audioOptions.ChunkDurationSeconds);
    }

    public void Stop()
    {
        if (!_running) return;

        _chunkTimer?.Dispose();
        _chunkTimer = null;

        _cts?.Cancel();
        _jobChannel.Writer.TryComplete();

        try { _processingTask?.Wait(TimeSpan.FromSeconds(5)); }
        catch { /* shutting down */ }

        _running = false;
        _logger.LogInformation("Transcription pipeline stopped");
    }

    /// <summary>Called by audio capture services when new samples arrive.</summary>
    public void FeedAudio(float[] samples, AudioSourceType source)
    {
        lock (_bufferLock)
        {
            _buffers[source].AddRange(samples);
        }
    }

    private void OnChunkTimer(object? state)
    {
        lock (_bufferLock)
        {
            foreach (var (source, buffer) in _buffers)
            {
                if (buffer.Count == 0) continue;

                var chunk = buffer.ToArray();
                buffer.Clear();

                _jobChannel.Writer.TryWrite(new AudioJob(chunk, source, DateTimeOffset.Now));
            }
        }
    }

    private async Task ProcessJobsAsync(CancellationToken ct)
    {
        await foreach (var job in _jobChannel.Reader.ReadAllAsync(ct))
        {
            try
            {
                var text = await _whisper.TranscribeAsync(job.Samples, ct);
                if (string.IsNullOrWhiteSpace(text)) continue;

                var segment = new TranscriptSegment
                {
                    Timestamp = job.Timestamp,
                    Source = job.Source,
                    Text = text
                };

                SegmentTranscribed?.Invoke(this, segment);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Transcription failed for {Source} chunk", job.Source);
                ErrorOccurred?.Invoke(this, $"Transcription error: {ex.Message}");
            }
        }
    }

    public void Dispose()
    {
        Stop();
        _cts?.Dispose();
    }

    private sealed record AudioJob(float[] Samples, AudioSourceType Source, DateTimeOffset Timestamp);
}
