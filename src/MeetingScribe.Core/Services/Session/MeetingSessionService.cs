using Microsoft.Extensions.Logging;
using MeetingScribe.Core.Models;

namespace MeetingScribe.Core.Services.Session;

public sealed class MeetingSessionService
{
    private readonly ILogger<MeetingSessionService> _logger;

    public MeetingSession? CurrentSession { get; private set; }
    public bool IsActive => CurrentSession is not null && CurrentSession.EndedAt is null;

    public event EventHandler<MeetingSession>? SessionStarted;
    public event EventHandler<MeetingSession>? SessionEnded;

    public MeetingSessionService(ILogger<MeetingSessionService> logger)
    {
        _logger = logger;
    }

    public MeetingSession StartSession(string? title = null)
    {
        if (IsActive)
            EndSession();

        CurrentSession = new MeetingSession
        {
            Title = title ?? string.Empty
        };

        if (string.IsNullOrEmpty(CurrentSession.Title))
            CurrentSession.Title = CurrentSession.DefaultTitle;

        SessionStarted?.Invoke(this, CurrentSession);
        _logger.LogInformation("Session started: {Id} - {Title}",
            CurrentSession.Id, CurrentSession.Title);

        return CurrentSession;
    }

    public void AddSegment(TranscriptSegment segment)
    {
        CurrentSession?.Segments.Add(segment);
    }

    public MeetingSession? EndSession()
    {
        if (CurrentSession is null) return null;

        CurrentSession.EndedAt = DateTimeOffset.Now;
        var session = CurrentSession;

        SessionEnded?.Invoke(this, session);
        _logger.LogInformation("Session ended: {Id} ({Duration})",
            session.Id, session.Duration);

        CurrentSession = null;
        return session;
    }
}
