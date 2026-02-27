using MeetingScribe.Core.Configuration;

namespace MeetingScribe.Core.Tests.Configuration;

public class WhisperOptionsTests
{
    [Fact]
    public void GetModelFileName_ReturnsCorrectName()
    {
        var options = new WhisperOptions { ModelName = "base" };

        Assert.Equal("ggml-base.bin", options.GetModelFileName());
    }

    [Fact]
    public void GetHuggingFaceDownloadUrl_ContainsModelName()
    {
        var options = new WhisperOptions { ModelName = "small" };

        var url = options.GetHuggingFaceDownloadUrl();

        Assert.Contains("ggml-small.bin", url);
        Assert.StartsWith("https://huggingface.co/", url);
    }

    [Fact]
    public void GetModelFilePath_CombinesDirectoryAndFileName()
    {
        var options = new WhisperOptions
        {
            ModelName = "medium",
            ModelsDirectory = "/tmp/models"
        };

        Assert.Equal(Path.Combine("/tmp/models", "ggml-medium.bin"),
            options.GetModelFilePath());
    }
}
