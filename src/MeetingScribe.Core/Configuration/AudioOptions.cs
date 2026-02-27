namespace MeetingScribe.Core.Configuration;

public sealed class AudioOptions
{
    public const string Section = "Audio";

    /// <summary>Target sample rate for Whisper (must be 16000).</summary>
    public int TargetSampleRate { get; set; } = 16_000;

    /// <summary>Duration in seconds for each audio chunk sent to Whisper.</summary>
    public double ChunkDurationSeconds { get; set; } = 5.0;

    /// <summary>Enable microphone capture on startup.</summary>
    public bool EnableMicrophone { get; set; } = true;

    /// <summary>Enable system audio (loopback) capture on startup.</summary>
    public bool EnableSystemAudio { get; set; }

    /// <summary>Preferred microphone device name (null = default).</summary>
    public string? PreferredMicrophoneDevice { get; set; }
}
