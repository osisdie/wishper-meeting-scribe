using NAudio.Wave;

namespace MeetingScribe.Core.Services.Audio;

/// <summary>
/// Converts arbitrary WASAPI audio formats to 16kHz mono 16-bit PCM (Whisper's requirement).
/// Uses NAudio's MediaFoundationResampler for high-quality conversion.
/// </summary>
public static class AudioResampler
{
    private const int TargetSampleRate = 16_000;
    private const int TargetChannels = 1;
    private const int TargetBitsPerSample = 16;

    /// <summary>
    /// Converts raw WASAPI byte data to 16kHz mono float samples for Whisper.
    /// </summary>
    public static float[] Resample(byte[] buffer, int bytesRecorded, WaveFormat sourceFormat)
    {
        if (bytesRecorded == 0)
            return [];

        using var sourceStream = new RawSourceWaveStream(
            new MemoryStream(buffer, 0, bytesRecorded),
            sourceFormat);

        var targetFormat = new WaveFormat(TargetSampleRate, TargetBitsPerSample, TargetChannels);

        using var resampler = new MediaFoundationResampler(sourceStream, targetFormat);
        resampler.ResamplerQuality = 60;

        using var ms = new MemoryStream();
        var readBuffer = new byte[4096];
        int read;
        while ((read = resampler.Read(readBuffer, 0, readBuffer.Length)) > 0)
        {
            ms.Write(readBuffer, 0, read);
        }

        return ConvertPcm16ToFloat(ms.ToArray());
    }

    /// <summary>
    /// Converts 16-bit PCM byte array to float array normalized to [-1, 1].
    /// </summary>
    private static float[] ConvertPcm16ToFloat(byte[] pcm16)
    {
        int sampleCount = pcm16.Length / 2;
        var floats = new float[sampleCount];
        for (int i = 0; i < sampleCount; i++)
        {
            short sample = BitConverter.ToInt16(pcm16, i * 2);
            floats[i] = sample / 32768f;
        }
        return floats;
    }
}
