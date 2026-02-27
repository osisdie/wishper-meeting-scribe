using MeetingScribe.Core.Models;

namespace MeetingScribe.Core.Tests.Models;

public class MeetingSessionTests
{
    [Fact]
    public void NewSession_HasUniqueId()
    {
        var s1 = new MeetingSession();
        var s2 = new MeetingSession();

        Assert.NotEqual(s1.Id, s2.Id);
        Assert.Equal(8, s1.Id.Length);
    }

    [Fact]
    public void DefaultTitle_ContainsDate()
    {
        var session = new MeetingSession();

        Assert.StartsWith("Meeting_", session.DefaultTitle);
        Assert.Contains(DateTime.Now.ToString("yyyy-MM-dd"), session.DefaultTitle);
    }

    [Fact]
    public void GetFullTranscript_ConcatenatesAllSegments()
    {
        var session = new MeetingSession();
        session.Segments.Add(new TranscriptSegment
        {
            Timestamp = DateTimeOffset.Now,
            Source = AudioSourceType.Microphone,
            Text = "Line 1"
        });
        session.Segments.Add(new TranscriptSegment
        {
            Timestamp = DateTimeOffset.Now,
            Source = AudioSourceType.SystemAudio,
            Text = "Line 2"
        });

        var transcript = session.GetFullTranscript();

        Assert.Contains("Line 1", transcript);
        Assert.Contains("Line 2", transcript);
        Assert.Contains("[Me]", transcript);
        Assert.Contains("[Speaker]", transcript);
    }

    [Fact]
    public void Duration_CalculatesCorrectly()
    {
        var session = new MeetingSession();
        session.EndedAt = session.StartedAt.AddMinutes(30);

        Assert.Equal(TimeSpan.FromMinutes(30), session.Duration);
    }
}
