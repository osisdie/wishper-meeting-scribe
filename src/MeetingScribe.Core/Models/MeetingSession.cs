namespace MeetingScribe.Core.Models;

public sealed class MeetingSession
{
    public string Id { get; } = Guid.NewGuid().ToString("N")[..8];
    public DateTimeOffset StartedAt { get; } = DateTimeOffset.Now;
    public DateTimeOffset? EndedAt { get; set; }
    public string Title { get; set; } = string.Empty;
    public List<TranscriptSegment> Segments { get; } = [];

    public TimeSpan Duration => (EndedAt ?? DateTimeOffset.Now) - StartedAt;

    public string DefaultTitle =>
        $"Meeting_{StartedAt:yyyy-MM-dd_HH-mm}";

    public string GetFullTranscript() =>
        string.Join(Environment.NewLine, Segments.Select(s => s.FormattedLine));
}
