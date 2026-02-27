using Microsoft.Extensions.Logging;
using MeetingScribe.Core.Services.Export;

namespace MeetingScribe.Core.Services.Session;

/// <summary>
/// Periodically saves the current session to a markdown file during recording.
/// </summary>
public sealed class AutoSaveService : IDisposable
{
    private readonly ILogger<AutoSaveService> _logger;
    private readonly MeetingSessionService _sessionService;
    private readonly MarkdownExportService _exportService;
    private System.Threading.Timer? _timer;

    public TimeSpan Interval { get; set; } = TimeSpan.FromSeconds(30);

    public AutoSaveService(
        ILogger<AutoSaveService> logger,
        MeetingSessionService sessionService,
        MarkdownExportService exportService)
    {
        _logger = logger;
        _sessionService = sessionService;
        _exportService = exportService;
    }

    public void Start()
    {
        _timer = new System.Threading.Timer(
            _ => SaveNow(), null, Interval, Interval);
        _logger.LogInformation("Auto-save started (interval={Interval}s)", Interval.TotalSeconds);
    }

    public void Stop()
    {
        _timer?.Dispose();
        _timer = null;

        // Final save
        SaveNow();
    }

    public void SaveNow()
    {
        var session = _sessionService.CurrentSession;
        if (session is null || session.Segments.Count == 0) return;

        try
        {
            var path = _exportService.Export(session);
            _logger.LogDebug("Auto-saved to {Path}", path);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Auto-save failed");
        }
    }

    public void Dispose()
    {
        _timer?.Dispose();
    }
}
