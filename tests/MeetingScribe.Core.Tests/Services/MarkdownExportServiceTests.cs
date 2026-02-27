using Microsoft.Extensions.Logging.Abstractions;
using MeetingScribe.Core.Models;
using MeetingScribe.Core.Services.Export;

namespace MeetingScribe.Core.Tests.Services;

public class MarkdownExportServiceTests : IDisposable
{
    private readonly MarkdownExportService _service = new(NullLogger<MarkdownExportService>.Instance);
    private readonly string _tempDir;

    public MarkdownExportServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"MeetingScribeTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public void Export_CreatesMarkdownFile()
    {
        var session = new MeetingSession { Title = "Test Session" };
        session.Segments.Add(new TranscriptSegment
        {
            Timestamp = DateTimeOffset.Now,
            Source = AudioSourceType.Microphone,
            Text = "Hello world"
        });

        var path = Path.Combine(_tempDir, "test.md");
        var result = _service.Export(session, path);

        Assert.True(File.Exists(result));
        var content = File.ReadAllText(result);
        Assert.Contains("# Test Session", content);
        Assert.Contains("Hello world", content);
        Assert.Contains("[Me]", content);
    }

    [Fact]
    public void Export_IncludesMetadata()
    {
        var session = new MeetingSession { Title = "Meta Test" };
        session.EndedAt = session.StartedAt.AddMinutes(5);
        session.Segments.Add(new TranscriptSegment
        {
            Timestamp = DateTimeOffset.Now,
            Source = AudioSourceType.SystemAudio,
            Text = "test"
        });

        var path = Path.Combine(_tempDir, "meta.md");
        var content = File.ReadAllText(_service.Export(session, path));

        Assert.Contains("**Date**", content);
        Assert.Contains("**Duration**", content);
        Assert.Contains("**Segments**: 1", content);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, true);
    }
}
