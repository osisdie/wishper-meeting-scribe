using System.Text;
using Microsoft.Extensions.Logging;
using MeetingScribe.Core.Models;

namespace MeetingScribe.Core.Services.Export;

public sealed class MarkdownExportService
{
    private readonly ILogger<MarkdownExportService> _logger;

    public string OutputDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "MeetingScribe");

    public MarkdownExportService(ILogger<MarkdownExportService> logger)
    {
        _logger = logger;
    }

    public string Export(MeetingSession session, string? customPath = null)
    {
        var path = customPath ?? GetDefaultPath(session);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var sb = new StringBuilder();
        sb.AppendLine($"# {session.Title}");
        sb.AppendLine();
        sb.AppendLine($"- **Date**: {session.StartedAt:yyyy-MM-dd HH:mm}");
        sb.AppendLine($"- **Duration**: {session.Duration:hh\\:mm\\:ss}");
        sb.AppendLine($"- **Segments**: {session.Segments.Count}");
        sb.AppendLine();
        sb.AppendLine("---");
        sb.AppendLine();

        foreach (var segment in session.Segments)
        {
            sb.AppendLine(segment.FormattedLine);
            sb.AppendLine();
        }

        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        _logger.LogInformation("Exported session to {Path}", path);
        return path;
    }

    private string GetDefaultPath(MeetingSession session)
    {
        var fileName = $"{session.DefaultTitle}_{session.Id}.md";
        return Path.Combine(OutputDirectory, fileName);
    }
}
