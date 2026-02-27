using MeetingScribe.Core.Models;

namespace MeetingScribe.Core.Services.Export;

public sealed class ClipboardExportService
{
    /// <summary>
    /// Returns the full transcript as a string suitable for clipboard copy.
    /// Actual clipboard access must happen on the UI thread.
    /// </summary>
    public string FormatForClipboard(MeetingSession session) =>
        session.GetFullTranscript();

    public string FormatLastNMinutes(MeetingSession session, int minutes)
    {
        var cutoff = DateTimeOffset.Now.AddMinutes(-minutes);
        var recent = session.Segments
            .Where(s => s.Timestamp >= cutoff)
            .Select(s => s.FormattedLine);
        return string.Join(Environment.NewLine, recent);
    }
}
