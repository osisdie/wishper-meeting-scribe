using MeetingScribe.Core.Models;

namespace MeetingScribe.Core.Tests.Models;

public class TranscriptSegmentTests
{
    [Fact]
    public void SourceLabel_ForMicrophone_ReturnsMe()
    {
        var segment = new TranscriptSegment
        {
            Timestamp = DateTimeOffset.Now,
            Source = AudioSourceType.Microphone,
            Text = "Hello"
        };

        Assert.Equal("[Me]", segment.SourceLabel);
    }

    [Fact]
    public void SourceLabel_ForSystemAudio_ReturnsSpeaker()
    {
        var segment = new TranscriptSegment
        {
            Timestamp = DateTimeOffset.Now,
            Source = AudioSourceType.SystemAudio,
            Text = "Hello"
        };

        Assert.Equal("[Speaker]", segment.SourceLabel);
    }

    [Fact]
    public void FormattedLine_ContainsTimestampSourceAndText()
    {
        var ts = new DateTimeOffset(2025, 1, 15, 14, 30, 0, TimeSpan.Zero);
        var segment = new TranscriptSegment
        {
            Timestamp = ts,
            Source = AudioSourceType.Microphone,
            Text = "Test message"
        };

        Assert.Contains("14:30:00", segment.FormattedLine);
        Assert.Contains("[Me]", segment.FormattedLine);
        Assert.Contains("Test message", segment.FormattedLine);
    }
}
