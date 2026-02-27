using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MeetingScribe.Core.Configuration;
using MeetingScribe.Core.Models;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace MeetingScribe.Core.Services.Audio;

public sealed class MicrophoneCaptureService : IAudioCaptureService
{
    private readonly ILogger<MicrophoneCaptureService> _logger;
    private readonly AudioOptions _options;
    private WasapiCapture? _capture;

    public AudioSourceType SourceType => AudioSourceType.Microphone;
    public bool IsCapturing { get; private set; }
    public event EventHandler<AudioChunkEventArgs>? AudioChunkReady;

    public MicrophoneCaptureService(
        ILogger<MicrophoneCaptureService> logger,
        IOptions<AudioOptions> options)
    {
        _logger = logger;
        _options = options.Value;
    }

    public void StartCapture()
    {
        if (IsCapturing) return;

        try
        {
            var device = GetCaptureDevice();
            _capture = new WasapiCapture(device)
            {
                ShareMode = AudioClientShareMode.Shared
            };

            _capture.DataAvailable += OnDataAvailable;
            _capture.RecordingStopped += OnRecordingStopped;
            _capture.StartRecording();
            IsCapturing = true;
            _logger.LogInformation("Microphone capture started: {Format}",
                _capture.WaveFormat);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start microphone capture");
            throw;
        }
    }

    public void StopCapture()
    {
        if (!IsCapturing) return;

        _capture?.StopRecording();
        IsCapturing = false;
        _logger.LogInformation("Microphone capture stopped");
    }

    private MMDevice GetCaptureDevice()
    {
        using var enumerator = new MMDeviceEnumerator();

        if (!string.IsNullOrEmpty(_options.PreferredMicrophoneDevice))
        {
            var devices = enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active);
            var preferred = devices.FirstOrDefault(d =>
                d.FriendlyName.Contains(_options.PreferredMicrophoneDevice, StringComparison.OrdinalIgnoreCase));
            if (preferred is not null)
                return preferred;

            _logger.LogWarning("Preferred microphone '{Device}' not found, using default",
                _options.PreferredMicrophoneDevice);
        }

        return enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Communications);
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
                    new AudioChunkEventArgs(samples, AudioSourceType.Microphone));
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error resampling microphone audio");
        }
    }

    private void OnRecordingStopped(object? sender, StoppedEventArgs e)
    {
        if (e.Exception is not null)
        {
            _logger.LogError(e.Exception, "Microphone recording stopped with error");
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
