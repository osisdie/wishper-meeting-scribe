using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MeetingScribe.Core.Configuration;

namespace MeetingScribe.Core.Services.Transcription;

/// <summary>
/// Manages Whisper GGML model files — downloads from HuggingFace if not present locally.
/// </summary>
public sealed class WhisperModelManager
{
    private readonly ILogger<WhisperModelManager> _logger;
    private readonly WhisperOptions _options;
    private readonly HttpClient _httpClient;

    public WhisperModelManager(
        ILogger<WhisperModelManager> logger,
        IOptions<WhisperOptions> options,
        HttpClient httpClient)
    {
        _logger = logger;
        _options = options.Value;
        _httpClient = httpClient;
    }

    public string ModelFilePath => _options.GetModelFilePath();

    public bool IsModelAvailable() => File.Exists(ModelFilePath);

    public async Task EnsureModelAsync(
        IProgress<double>? progress = null,
        CancellationToken ct = default)
    {
        if (IsModelAvailable())
        {
            _logger.LogInformation("Whisper model found at {Path}", ModelFilePath);
            return;
        }

        Directory.CreateDirectory(_options.ModelsDirectory);

        var url = _options.GetHuggingFaceDownloadUrl();
        _logger.LogInformation("Downloading Whisper model from {Url}", url);

        using var response = await _httpClient.GetAsync(url,
            HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        var totalBytes = response.Content.Headers.ContentLength ?? -1;
        var tempPath = ModelFilePath + ".tmp";

        await using var contentStream = await response.Content.ReadAsStreamAsync(ct);
        await using var fileStream = new FileStream(tempPath, FileMode.Create,
            FileAccess.Write, FileShare.None, 81920, true);

        var buffer = new byte[81920];
        long totalRead = 0;
        int bytesRead;

        while ((bytesRead = await contentStream.ReadAsync(buffer, ct)) > 0)
        {
            await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), ct);
            totalRead += bytesRead;

            if (totalBytes > 0)
            {
                progress?.Report((double)totalRead / totalBytes);
            }
        }

        await fileStream.FlushAsync(ct);
        fileStream.Close();

        File.Move(tempPath, ModelFilePath, overwrite: true);
        _logger.LogInformation("Whisper model downloaded: {Path} ({Bytes} bytes)",
            ModelFilePath, totalRead);
    }
}
