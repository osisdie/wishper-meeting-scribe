using Microsoft.Extensions.Logging.Abstractions;
using MeetingScribe.Core.Models;
using MeetingScribe.Core.Services.Session;

namespace MeetingScribe.Core.Tests.Services;

public class MeetingSessionServiceTests
{
    private readonly MeetingSessionService _service = new(NullLogger<MeetingSessionService>.Instance);

    [Fact]
    public void StartSession_CreatesNewSession()
    {
        var session = _service.StartSession("Test Meeting");

        Assert.NotNull(session);
        Assert.Equal("Test Meeting", session.Title);
        Assert.True(_service.IsActive);
    }

    [Fact]
    public void StartSession_WithoutTitle_UsesDefault()
    {
        var session = _service.StartSession();

        Assert.StartsWith("Meeting_", session.Title);
    }

    [Fact]
    public void EndSession_SetsEndedAt()
    {
        _service.StartSession();
        var session = _service.EndSession();

        Assert.NotNull(session);
        Assert.NotNull(session.EndedAt);
        Assert.False(_service.IsActive);
    }

    [Fact]
    public void AddSegment_AppendsToCurrentSession()
    {
        _service.StartSession();
        var segment = new TranscriptSegment
        {
            Timestamp = DateTimeOffset.Now,
            Source = AudioSourceType.Microphone,
            Text = "Hello"
        };

        _service.AddSegment(segment);

        Assert.Single(_service.CurrentSession!.Segments);
    }

    [Fact]
    public void StartSession_EndsExistingSession()
    {
        var first = _service.StartSession("First");
        var second = _service.StartSession("Second");

        Assert.NotNull(first.EndedAt);
        Assert.Equal("Second", _service.CurrentSession?.Title);
    }

    [Fact]
    public void SessionStarted_EventFired()
    {
        MeetingSession? captured = null;
        _service.SessionStarted += (_, s) => captured = s;

        _service.StartSession("Test");

        Assert.NotNull(captured);
    }
}
