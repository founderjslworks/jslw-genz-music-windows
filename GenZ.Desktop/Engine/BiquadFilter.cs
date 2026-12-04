/*
 * Copyright (c) 2026 JSL WORKS PVT LTD. All rights reserved.
 * Product of JSL WORKS PVT LTD — www.jslworks.in
 * Proprietary and Confidential. Unauthorized copying or distribution is strictly prohibited.
 */


#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using JslWorks.SoundEngine.Core;

namespace JslWorks.SoundEngine.Dsp;

/// <summary>Second-order filter shapes (R. Bristow-Johnson, "Audio EQ Cookbook").</summary>
public enum BiquadType
{
    Bypass,
    LowPass,
    HighPass,
    BandPass,
    Notch,
    AllPass,
    Peaking,
    LowShelf,
    HighShelf,
}

/// <summary>
/// Multi-channel biquad IIR filter, transposed direct form II, double-precision state.
/// H(z) = (b0 + b1·z⁻¹ + b2·z⁻²) / (1 + a1·z⁻¹ + a2·z⁻²). Zero allocation while processing.
/// Mirrored exactly by <c>dsp/BiquadFilter.kt</c>.
/// </summary>
public sealed class BiquadFilter
{
    private readonly double[] _z1;
    private readonly double[] _z2;
    private double _b0 = 1, _b1, _b2, _a1, _a2;

    public BiquadFilter(int channels)
    {
        Compat.ThrowIfLessThan(channels, 1, nameof(channels));
        _z1 = new double[channels];
        _z2 = new double[channels];
    }

    public int Channels => _z1.Length;
    public BiquadType Type { get; private set; } = BiquadType.Bypass;

    /// <summary>Designs the filter. Frequency is limited to (0, 0.49·fs); Q to ≥ 0.05.</summary>
    public void Configure(BiquadType type, double sampleRate, double frequency, double q, double gainDb = 0.0)
    {
        Type = type;
        if (type == BiquadType.Bypass)
        {
            SetCoefficients(1, 0, 0, 0, 0);
            return;
        }

        double f = Compat.Clamp(frequency, 1.0, 0.49 * sampleRate);
        double qq = Math.Max(q, 0.05);
        double w0 = 2.0 * Math.PI * f / sampleRate;
        double cw = Math.Cos(w0);
        double sw = Math.Sin(w0);
        double alpha = sw / (2.0 * qq);
        double a = Math.Pow(10.0, gainDb / 40.0);
        double b0, b1, b2, a0, a1, a2;

        switch (type)
        {
            case BiquadType.LowPass:
                b0 = (1 - cw) / 2; b1 = 1 - cw; b2 = (1 - cw) / 2;
                a0 = 1 + alpha; a1 = -2 * cw; a2 = 1 - alpha;
                break;
            case BiquadType.HighPass:
                b0 = (1 + cw) / 2; b1 = -(1 + cw); b2 = (1 + cw) / 2;
                a0 = 1 + alpha; a1 = -2 * cw; a2 = 1 - alpha;
                break;
            case BiquadType.BandPass:
                b0 = alpha; b1 = 0; b2 = -alpha;
                a0 = 1 + alpha; a1 = -2 * cw; a2 = 1 - alpha;
                break;
            case BiquadType.Notch:
                b0 = 1; b1 = -2 * cw; b2 = 1;
                a0 = 1 + alpha; a1 = -2 * cw; a2 = 1 - alpha;
                break;
            case BiquadType.AllPass:
                b0 = 1 - alpha; b1 = -2 * cw; b2 = 1 + alpha;
                a0 = 1 + alpha; a1 = -2 * cw; a2 = 1 - alpha;
                break;
            case BiquadType.Peaking:
                b0 = 1 + alpha * a; b1 = -2 * cw; b2 = 1 - alpha * a;
                a0 = 1 + alpha / a; a1 = -2 * cw; a2 = 1 - alpha / a;
                break;
            case BiquadType.LowShelf:
            {
                double sq = 2 * Math.Sqrt(a) * alpha;
                b0 = a * ((a + 1) - (a - 1) * cw + sq);
                b1 = 2 * a * ((a - 1) - (a + 1) * cw);
                b2 = a * ((a + 1) - (a - 1) * cw - sq);
                a0 = (a + 1) + (a - 1) * cw + sq;
                a1 = -2 * ((a - 1) + (a + 1) * cw);
                a2 = (a + 1) + (a - 1) * cw - sq;
                break;
            }
            case BiquadType.HighShelf:
            {
                double sq = 2 * Math.Sqrt(a) * alpha;
                b0 = a * ((a + 1) + (a - 1) * cw + sq);
                b1 = -2 * a * ((a - 1) + (a + 1) * cw);
                b2 = a * ((a + 1) + (a - 1) * cw - sq);
                a0 = (a + 1) - (a - 1) * cw + sq;
                a1 = 2 * ((a - 1) - (a + 1) * cw);
                a2 = (a + 1) - (a - 1) * cw - sq;
                break;
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(type));
        }
        SetCoefficients(b0 / a0, b1 / a0, b2 / a0, a1 / a0, a2 / a0);
    }

    /// <summary>Sets normalised coefficients directly (a0 = 1).</summary>
    public void SetCoefficients(double b0, double b1, double b2, double a1, double a2)
    {
        _b0 = b0; _b1 = b1; _b2 = b2; _a1 = a1; _a2 = a2;
    }

    public (double B0, double B1, double B2, double A1, double A2) Coefficients => (_b0, _b1, _b2, _a1, _a2);

    public double ProcessSample(int channel, double x)
    {
        double y = _b0 * x + _z1[channel];
        _z1[channel] = _b1 * x - _a1 * y + _z2[channel];
        _z2[channel] = _b2 * x - _a2 * y;
        return y;
    }

    public void ProcessChannel(int channel, Span<float> samples)
    {
        double z1 = _z1[channel], z2 = _z2[channel];
        for (int i = 0; i < samples.Length; i++)
        {
            double x = samples[i];
            double y = _b0 * x + z1;
            z1 = _b1 * x - _a1 * y + z2;
            z2 = _b2 * x - _a2 * y;
            samples[i] = (float)y;
        }
        _z1[channel] = z1;
        _z2[channel] = z2;
    }

    public void Process(JslwAudioBuffer buffer)
    {
        int n = Math.Min(buffer.ChannelCount, Channels);
        for (int c = 0; c < n; c++)
        {
            ProcessChannel(c, buffer.GetChannelSpan(c));
        }
    }

    /// <summary>Analytic magnitude response |H(e^jω)| in dB at <paramref name="frequency"/>.</summary>
    public double MagnitudeDb(double frequency, double sampleRate)
    {
        double w = 2.0 * Math.PI * frequency / sampleRate;
        double c1 = Math.Cos(w), s1 = Math.Sin(w), c2 = Math.Cos(2 * w), s2 = Math.Sin(2 * w);
        double nr = _b0 + _b1 * c1 + _b2 * c2, ni = -(_b1 * s1 + _b2 * s2);
        double dr = 1 + _a1 * c1 + _a2 * c2, di = -(_a1 * s1 + _a2 * s2);
        return 10.0 * Math.Log10((nr * nr + ni * ni) / (dr * dr + di * di));
    }

    public void Reset()
    {
        Array.Clear(_z1, 0, _z1.Length);
        Array.Clear(_z2, 0, _z2.Length);
    }
}
