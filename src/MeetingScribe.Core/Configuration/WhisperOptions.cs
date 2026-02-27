namespace MeetingScribe.Core.Configuration;

public sealed class WhisperOptions
{
    public const string Section = "Whisper";

    /// <summary>Whisper model name (e.g. "base", "small", "medium").</summary>
    public string ModelName { get; set; } = "base";

    /// <summary>Directory where GGML model files are stored.</summary>
    public string ModelsDirectory { get; set; } = "models";

    /// <summary>Language hint for Whisper ("en" for English-only, "auto" for auto-detect).</summary>
    public string Language { get; set; } = "en";

    /// <summary>Number of Whisper processing threads.</summary>
    public int ThreadCount { get; set; } = 4;

    public string GetModelFileName() => $"ggml-{ModelName}.bin";

    public string GetModelFilePath() =>
        Path.Combine(ModelsDirectory, GetModelFileName());

    public string GetHuggingFaceDownloadUrl() =>
        $"https://huggingface.co/ggerganov/whisper.cpp/resolve/main/{GetModelFileName()}";
}
