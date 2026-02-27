namespace MeetingScribe.Core.Models;

public sealed record TranscriptSegment
{
    public required DateTimeOffset Timestamp { get; init; }
    public required AudioSourceType Source { get; init; }
    public required string Text { get; init; }
    public TimeSpan AudioOffset { get; init; }

    public string SourceLabel => Source switch
    {
        AudioSourceType.Microphone => "[Me]",
        AudioSourceType.SystemAudio => "[Speaker]",
        _ => "[Unknown]"
    };

    public string FormattedLine =>
        $"{Timestamp:HH:mm:ss} {SourceLabel} {Text}";
}
