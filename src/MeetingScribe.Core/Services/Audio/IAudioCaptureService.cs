using MeetingScribe.Core.Models;

namespace MeetingScribe.Core.Services.Audio;

public interface IAudioCaptureService : IDisposable
{
    AudioSourceType SourceType { get; }
    bool IsCapturing { get; }

    /// <summary>Fired when a new chunk of 16kHz mono PCM float samples is available.</summary>
    event EventHandler<AudioChunkEventArgs>? AudioChunkReady;

    void StartCapture();
    void StopCapture();
}

public sealed class AudioChunkEventArgs(float[] samples, AudioSourceType source) : EventArgs
{
    public float[] Samples { get; } = samples;
    public AudioSourceType Source { get; } = source;
}
