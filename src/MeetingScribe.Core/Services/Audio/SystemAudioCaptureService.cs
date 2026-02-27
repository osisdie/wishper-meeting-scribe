using Microsoft.Extensions.Logging;
using MeetingScribe.Core.Models;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace MeetingScribe.Core.Services.Audio;

/// <summary>
/// Captures system audio (desktop/speaker output) via WASAPI loopback.
/// This lets us transcribe what's being played through speakers — meeting audio from Teams/Zoom.
/// </summary>
public sealed class SystemAudioCaptureService : IAudioCaptureService
{
    private readonly ILogger<SystemAudioCaptureService> _logger;
    private WasapiLoopbackCapture? _capture;

    public AudioSourceType SourceType => AudioSourceType.SystemAudio;
    public bool IsCapturing { get; private set; }
    public event EventHandler<AudioChunkEventArgs>? AudioChunkReady;

    public SystemAudioCaptureService(ILogger<SystemAudioCaptureService> logger)
    {
        _logger = logger;
    }

    public void StartCapture()
    {
        if (IsCapturing) return;

        try
        {
            _capture = new WasapiLoopbackCapture();
            _capture.DataAvailable += OnDataAvailable;
            _capture.RecordingStopped += OnRecordingStopped;
            _capture.StartRecording();
            IsCapturing = true;
            _logger.LogInformation("System audio loopback capture started: {Format}",
                _capture.WaveFormat);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start system audio capture");
            throw;
        }
    }

    public void StopCapture()
    {
        if (!IsCapturing) return;

        _capture?.StopRecording();
        IsCapturing = false;
        _logger.LogInformation("System audio capture stopped");
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        if (e.BytesRecorded == 0 || _capture is null) return;

        try
        {
            var samples = AudioResampler.Resample(e.Buffer, e.BytesRecorded, _capture.WaveFormat);
            if (samples.Length > 0)
            {
                AudioChunkReady?.Invoke(this,
                    new AudioChunkEventArgs(samples, AudioSourceType.SystemAudio));
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error resampling system audio");
        }
    }

    private void OnRecordingStopped(object? sender, StoppedEventArgs e)
    {
        if (e.Exception is not null)
        {
            _logger.LogError(e.Exception, "System audio recording stopped with error");
        }
        IsCapturing = false;
    }

    public void Dispose()
    {
        StopCapture();
        if (_capture is not null)
        {
            _capture.DataAvailable -= OnDataAvailable;
            _capture.RecordingStopped -= OnRecordingStopped;
            _capture.Dispose();
            _capture = null;
        }
    }
}
