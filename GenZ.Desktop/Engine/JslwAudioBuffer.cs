/*
 * Copyright (c) 2026 JSL WORKS PVT LTD. All rights reserved.
 * Product of JSL WORKS PVT LTD — www.jslworks.in
 * Proprietary and Confidential. Unauthorized copying or distribution is strictly prohibited.
 */

#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace JslWorks.SoundEngine.Core;

/// <summary>
/// Planar IEEE 754 32-bit float audio buffer (one array per channel).
/// Full scale is ±1.0f; values beyond full scale are kept intact (float headroom)
/// and only clamped when converting to fixed-point PCM.
/// </summary>
/// <remarks>
/// Every arithmetic step here is mirrored exactly in the Kotlin implementation
/// (android/.../core/JslwAudioBuffer.kt) so both platforms give identical results (ADR-001).
/// </remarks>
public sealed class JslwAudioBuffer
{
    private readonly float[][] _channels;

    public JslwAudioBuffer(int channelCount, int frameCount, int sampleRate)
    {
        Compat.ThrowIfLessThan(channelCount, 1, nameof(channelCount));
        Compat.ThrowIfNegative(frameCount, nameof(frameCount));
        Compat.ThrowIfLessThan(sampleRate, 1, nameof(sampleRate));

        ChannelCount = channelCount;
        FrameCount = frameCount;
        SampleRate = sampleRate;
        _channels = new float[channelCount][];
        for (int c = 0; c < channelCount; c++)
        {
            _channels[c] = new float[frameCount];
        }
    }

    public int ChannelCount { get; }
    public int FrameCount { get; }
    public int SampleRate { get; }

    /// <summary>Duration in seconds.</summary>
    public double Duration => (double)FrameCount / SampleRate;

    public Span<float> GetChannelSpan(int channel) => _channels[channel];

    /// <summary>Direct access to the planar arrays (for DSP stages that need float[]).</summary>
    public float[] GetChannelArray(int channel) => _channels[channel];

    /// <summary>Multiplies every sample by a linear gain factor.</summary>
    public void ApplyGain(float linearGain)
    {
        foreach (float[] ch in _channels)
        {
            for (int i = 0; i < ch.Length; i++)
            {
                ch[i] *= linearGain;
            }
        }
    }

    /// <summary>Applies a gain in decibels: g = 10^(dB/20).</summary>
    public void ApplyGainDb(double gainDb) => ApplyGain(DbToLinear(gainDb));

    /// <summary>Absolute peak across all channels (linear, 1.0 = 0 dBFS).</summary>
    public float FindPeak()
    {
        float peak = 0f;
        foreach (float[] ch in _channels)
        {
            for (int i = 0; i < ch.Length; i++)
            {
                float a = Math.Abs(ch[i]);
                if (a > peak)
                {
                    peak = a;
                }
            }
        }
        return peak;
    }

    /// <summary>Peak level in dBFS (−∞ for silence).</summary>
    public double FindPeakDbfs() => LinearToDb(FindPeak());

    /// <summary>
    /// RMS level over all channels in dBFS: 20·log10(√(Σx²/N)).
    /// Accumulated in double, channel-major, to keep parity with Kotlin. Returns −∞ for silence.
    /// </summary>
    public double CalculateRmsDbfs()
    {
        long n = (long)ChannelCount * FrameCount;
        if (n == 0)
        {
            return double.NegativeInfinity;
        }

        double sum = 0.0;
        foreach (float[] ch in _channels)
        {
            for (int i = 0; i < ch.Length; i++)
            {
                double x = ch[i];
                sum += x * x;
            }
        }
        return LinearToDb(Math.Sqrt(sum / n));
    }

    /// <summary>
    /// Peak-normalises the buffer so its absolute peak sits at <paramref name="targetDbfs"/>.
    /// Returns the linear gain applied (1.0 when the buffer is silent).
    /// </summary>
    public float Normalize(double targetDbfs)
    {
        float peak = FindPeak();
        if (peak <= 0f)
        {
            return 1f;
        }
        float gain = (float)(Math.Pow(10.0, targetDbfs / 20.0) / peak);
        ApplyGain(gain);
        return gain;
    }

    /// <summary>
    /// Interleaved signed 16-bit PCM. Samples are clamped to [−1, 1] and scaled
    /// asymmetrically (×32768 below zero, ×32767 above) so −1.0 → −32768 and +1.0 → +32767,
    /// rounded half-up. <see cref="FromInterleavedPcm16"/> is its exact inverse for every int16.
    /// </summary>
    public short[] ToInterleavedPcm16()
    {
        var pcm = new short[ChannelCount * FrameCount];
        for (int f = 0; f < FrameCount; f++)
        {
            int baseIndex = f * ChannelCount;
            for (int c = 0; c < ChannelCount; c++)
            {
                pcm[baseIndex + c] = FloatToPcm16(_channels[c][f]);
            }
        }
        return pcm;
    }

    public static short FloatToPcm16(float sample)
    {
        double v = sample;
        if (double.IsNaN(v))
        {
            v = 0.0;
        }
        v = Compat.Clamp(v, -1.0, 1.0);
        double scaled = v < 0.0 ? v * 32768.0 : v * 32767.0;
        return (short)Compat.Clamp(Math.Floor(scaled + 0.5), -32768.0, 32767.0);
    }

    public static float Pcm16ToFloat(short sample) =>
        sample < 0 ? sample / 32768f : sample / 32767f;

    public static JslwAudioBuffer FromInterleavedPcm16(ReadOnlySpan<short> pcm, int channelCount, int sampleRate)
    {
        Compat.ThrowIfLessThan(channelCount, 1, nameof(channelCount));
        int frames = pcm.Length / channelCount;
        var buffer = new JslwAudioBuffer(channelCount, frames, sampleRate);
        for (int f = 0; f < frames; f++)
        {
            int baseIndex = f * channelCount;
            for (int c = 0; c < channelCount; c++)
            {
                buffer._channels[c][f] = Pcm16ToFloat(pcm[baseIndex + c]);
            }
        }
        return buffer;
    }

    public static JslwAudioBuffer FromInterleavedFloat(ReadOnlySpan<float> samples, int channelCount, int sampleRate)
    {
        Compat.ThrowIfLessThan(channelCount, 1, nameof(channelCount));
        int frames = samples.Length / channelCount;
        var buffer = new JslwAudioBuffer(channelCount, frames, sampleRate);
        for (int f = 0; f < frames; f++)
        {
            int baseIndex = f * channelCount;
            for (int c = 0; c < channelCount; c++)
            {
                buffer._channels[c][f] = samples[baseIndex + c];
            }
        }
        return buffer;
    }

    public float[] ToInterleavedFloat()
    {
        var output = new float[ChannelCount * FrameCount];
        for (int f = 0; f < FrameCount; f++)
        {
            int baseIndex = f * ChannelCount;
            for (int c = 0; c < ChannelCount; c++)
            {
                output[baseIndex + c] = _channels[c][f];
            }
        }
        return output;
    }

    public static float DbToLinear(double db) => (float)Math.Pow(10.0, db / 20.0);

    public static double LinearToDb(double linear) =>
        linear > 0.0 ? 20.0 * Math.Log10(linear) : double.NegativeInfinity;
}
