using MeetingScribe.Core.Models;
using MeetingScribe.Core.Services.Export;

namespace MeetingScribe.Core.Tests.Services;

public class ClipboardExportServiceTests
{
    private readonly ClipboardExportService _service = new();

    [Fact]
    public void FormatForClipboard_ReturnsFullTranscript()
    {
        var session = new MeetingSession();
        session.Segments.Add(new TranscriptSegment
        {
            Timestamp = DateTimeOffset.Now,
            Source = AudioSourceType.Microphone,
            Text = "First line"
        });
        session.Segments.Add(new TranscriptSegment
        {
            Timestamp = DateTimeOffset.Now,
            Source = AudioSourceType.SystemAudio,
            Text = "Second line"
        });

        var result = _service.FormatForClipboard(session);

        Assert.Contains("First line", result);
        Assert.Contains("Second line", result);
    }

    [Fact]
    public void FormatLastNMinutes_FiltersCorrectly()
    {
        var session = new MeetingSession();
        session.Segments.Add(new TranscriptSegment
        {
            Timestamp = DateTimeOffset.Now.AddMinutes(-10),
            Source = AudioSourceType.Microphone,
            Text = "Old message"
        });
        session.Segments.Add(new TranscriptSegment
        {
            Timestamp = DateTimeOffset.Now,
            Source = AudioSourceType.Microphone,
            Text = "Recent message"
        });

        var result = _service.FormatLastNMinutes(session, 5);

        Assert.DoesNotContain("Old message", result);
        Assert.Contains("Recent message", result);
    }
}
