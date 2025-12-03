using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace ScreenReaderMod.Common.Services;

/// <summary>
/// Waveform types for synthesized audio.
/// </summary>
public enum WaveformType
{
    Sine,
    Square,
    Triangle,
    Sawtooth
}

internal static class SynthesizedSoundFactory
{
    private const int DefaultSampleRate = 44100;

    /// <summary>
    /// Gets the waveform generator function for the specified waveform type.
    /// The returned function takes (time, frequency) and returns a sample value from -1 to 1.
    /// </summary>
    public static Func<float, float, float> GetWaveformGenerator(WaveformType waveform)
    {
        return waveform switch
        {
            WaveformType.Square => GenerateSquare,
            WaveformType.Triangle => GenerateTriangle,
            WaveformType.Sawtooth => GenerateSawtooth,
            _ => GenerateSine
        };
    }

    private static float GenerateSine(float time, float frequency)
        => MathF.Sin(MathHelper.TwoPi * frequency * time);

    private static float GenerateSquare(float time, float frequency)
        => MathF.Sin(MathHelper.TwoPi * frequency * time) >= 0f ? 1f : -1f;

    private static float GenerateTriangle(float time, float frequency)
    {
        float phase = (frequency * time) % 1f;
        if (phase < 0f) phase += 1f;
        return phase < 0.5f
            ? 4f * phase - 1f
            : 3f - 4f * phase;
    }

    private static float GenerateSawtooth(float time, float frequency)
    {
        float phase = (frequency * time) % 1f;
        if (phase < 0f) phase += 1f;
        return 2f * phase - 1f;
    }

    public static class ToneEnvelopes
    {
        public static ToneEnvelope CursorPing { get; } = new(attackFraction: 0.1f, releaseFraction: 0.35f, applyHannWindow: true);
        public static ToneEnvelope WaypointPulse { get; } = new(attackFraction: 0.3f, releaseFraction: 1f, applyHannWindow: true);
        public static ToneEnvelope WorldCue { get; } = new(attackFraction: 0.18f, releaseFraction: 0.4f, applyHannWindow: true);
    }

    public static SoundEffect CreateSineTone(
        float frequency,
        float durationSeconds,
        ToneEnvelope envelope,
        float gain = 1f,
        int sampleRate = DefaultSampleRate)
    {
        return CreateTone(frequency, durationSeconds, envelope, WaveformType.Sine, gain, sampleRate);
    }

    /// <summary>
    /// Creates a tone with the specified waveform type.
    /// </summary>
    public static SoundEffect CreateTone(
        float frequency,
        float durationSeconds,
        ToneEnvelope envelope,
        WaveformType waveform,
        float gain = 1f,
        int sampleRate = DefaultSampleRate)
    {
        var generator = GetWaveformGenerator(waveform);
        return CreateToneInternal(sampleRate, durationSeconds, envelope, gain, time => generator(time, frequency));
    }

    public static SoundEffect CreateAdditiveTone(
        float fundamentalFrequency,
        float[] partialMultipliers,
        ToneEnvelope envelope,
        float durationSeconds,
        float outputGain = 0.35f,
        float partialFalloff = 0.6f,
        int sampleRate = DefaultSampleRate)
    {
        return CreateAdditiveTone(fundamentalFrequency, partialMultipliers, envelope, durationSeconds, WaveformType.Sine, outputGain, partialFalloff, sampleRate);
    }

    /// <summary>
    /// Creates an additive tone with the specified waveform type for the fundamental and partials.
    /// </summary>
    public static SoundEffect CreateAdditiveTone(
        float fundamentalFrequency,
        float[] partialMultipliers,
        ToneEnvelope envelope,
        float durationSeconds,
        WaveformType waveform,
        float outputGain = 0.35f,
        float partialFalloff = 0.6f,
        int sampleRate = DefaultSampleRate)
    {
        float[] partials = partialMultipliers?.Length > 0 ? partialMultipliers : Array.Empty<float>();
        var generator = GetWaveformGenerator(waveform);

        return CreateToneInternal(
            sampleRate,
            durationSeconds,
            envelope,
            outputGain,
            time =>
            {
                float sample = generator(time, fundamentalFrequency);
                for (int i = 0; i < partials.Length; i++)
                {
                    float multiplier = partials[i];
                    float amplitude = partialFalloff / (i + 1f);
                    sample += generator(time, fundamentalFrequency * multiplier) * amplitude;
                }

                return sample;
            });
    }

    public static SoundEffect CreateNoise(
        float durationSeconds,
        ToneEnvelope envelope,
        float gain = 0.4f,
        int sampleRate = DefaultSampleRate,
        int? seed = null)
    {
        int sampleCount = Math.Max(1, (int)(sampleRate * Math.Max(durationSeconds, 0f)));
        byte[] buffer = new byte[sampleCount * sizeof(short)];
        float denominator = Math.Max(1, sampleCount - 1);
        Random random = seed.HasValue ? new Random(seed.Value) : new Random(unchecked((int)DateTime.UtcNow.Ticks));

        for (int i = 0; i < sampleCount; i++)
        {
            float normalizedIndex = i / denominator;
            float envelopeValue = envelope.Evaluate(normalizedIndex);
            float centered = (float)(random.NextDouble() * 2d - 1d);
            float sample = centered * gain * envelopeValue;
            short value = (short)Math.Clamp(sample * short.MaxValue, short.MinValue, short.MaxValue);
            int index = i * 2;
            buffer[index] = (byte)(value & 0xFF);
            buffer[index + 1] = (byte)((value >> 8) & 0xFF);
        }

        return new SoundEffect(buffer, sampleRate, AudioChannels.Mono);
    }

    private static SoundEffect CreateToneInternal(
        int sampleRate,
        float durationSeconds,
        ToneEnvelope envelope,
        float outputGain,
        Func<float, float> waveform)
    {
        int sampleCount = Math.Max(1, (int)(sampleRate * Math.Max(durationSeconds, 0f)));
        byte[] buffer = new byte[sampleCount * sizeof(short)];
        float denominator = Math.Max(1, sampleCount - 1);

        for (int i = 0; i < sampleCount; i++)
        {
            float normalizedIndex = i / denominator;
            float time = i / (float)sampleRate;
            float sample = waveform(time) * outputGain * envelope.Evaluate(normalizedIndex);

            short value = (short)Math.Clamp(sample * short.MaxValue, short.MinValue, short.MaxValue);
            int index = i * 2;
            buffer[index] = (byte)(value & 0xFF);
            buffer[index + 1] = (byte)((value >> 8) & 0xFF);
        }

        return new SoundEffect(buffer, sampleRate, AudioChannels.Mono);
    }
}

internal readonly struct ToneEnvelope
{
    private const float MinPortion = 0.0001f;

    public ToneEnvelope(float attackFraction, float releaseFraction, bool applyHannWindow)
    {
        AttackFraction = Math.Clamp(attackFraction, 0f, 1f);
        ReleaseFraction = Math.Clamp(releaseFraction, 0f, 1f);
        ApplyHannWindow = applyHannWindow;
    }

    public float AttackFraction { get; }
    public float ReleaseFraction { get; }
    public bool ApplyHannWindow { get; }

    public float Evaluate(float normalizedIndex)
    {
        float envelope = 1f;
        float clampedIndex = Math.Clamp(normalizedIndex, 0f, 1f);

        if (ApplyHannWindow)
        {
            envelope *= 0.5f - 0.5f * MathF.Cos(MathHelper.TwoPi * clampedIndex);
        }

        if (AttackFraction > 0f)
        {
            float attackProgress = Math.Clamp(clampedIndex / Math.Max(AttackFraction, MinPortion), 0f, 1f);
            envelope *= attackProgress;
        }

        if (ReleaseFraction > 0f)
        {
            float releaseStart = Math.Clamp(1f - ReleaseFraction, 0f, 1f);
            if (clampedIndex >= releaseStart)
            {
                float releaseProgress = Math.Clamp((1f - clampedIndex) / Math.Max(ReleaseFraction, MinPortion), 0f, 1f);
                envelope *= releaseProgress;
            }
        }

        return envelope;
    }
}
