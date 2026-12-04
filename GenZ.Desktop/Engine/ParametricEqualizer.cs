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

/// <summary>One band of a <see cref="ParametricEqualizer"/>.</summary>
public readonly record struct EqBand(BiquadType Type, double FrequencyHz, double GainDb, double Q)
{
    public static EqBand Off => new(BiquadType.Bypass, 1000, 0, 0.707);
}

/// <summary>
/// Up to <see cref="MaxBands"/> cascaded biquad bands with a pre-amp. Used for mood tilts,
/// SoundFit correction curves and user EQ. Processes in place, zero allocation.
/// </summary>
public sealed class ParametricEqualizer
{
    public const int MaxBands = 10;

    private readonly BiquadFilter[] _filters;
    private readonly EqBand[] _bands;
    private float _preampLinear = 1f;

    public ParametricEqualizer(int channels, int sampleRate)
    {
        Channels = channels;
        SampleRate = sampleRate;
        _filters = new BiquadFilter[MaxBands];
        _bands = new EqBand[MaxBands];
        for (int i = 0; i < MaxBands; i++)
        {
            _filters[i] = new BiquadFilter(channels);
            _bands[i] = EqBand.Off;
        }
    }

    public int Channels { get; }
    public int SampleRate { get; }
    public double PreampDb { get; private set; }

    public void SetPreampDb(double db)
    {
        PreampDb = db;
        _preampLinear = JslwAudioBuffer.DbToLinear(db);
    }

    public EqBand GetBand(int index) => _bands[index];

    public void SetBand(int index, EqBand band)
    {
        _bands[index] = band;
        _filters[index].Configure(band.Type, SampleRate, band.FrequencyHz, band.Q, band.GainDb);
    }

    /// <summary>Turns every band off and resets the pre-amp to 0 dB.</summary>
    public void Clear()
    {
        for (int i = 0; i < MaxBands; i++)
        {
            SetBand(i, EqBand.Off);
        }
        SetPreampDb(0);
    }

    public void Process(JslwAudioBuffer buffer)
    {
        int n = Math.Min(buffer.ChannelCount, Channels);
        for (int c = 0; c < n; c++)
        {
            Span<float> s = buffer.GetChannelSpan(c);
            if (_preampLinear != 1f)
            {
                for (int i = 0; i < s.Length; i++)
                {
                    s[i] *= _preampLinear;
                }
            }
            for (int b = 0; b < MaxBands; b++)
            {
                if (_bands[b].Type != BiquadType.Bypass)
                {
                    _filters[b].ProcessChannel(c, s);
                }
            }
        }
    }

    /// <summary>Total analytic response in dB (pre-amp + all bands).</summary>
    public double ResponseDb(double frequency)
    {
        double db = PreampDb;
        for (int b = 0; b < MaxBands; b++)
        {
            if (_bands[b].Type != BiquadType.Bypass)
            {
                db += _filters[b].MagnitudeDb(frequency, SampleRate);
            }
        }
        return db;
    }

    public void Reset()
    {
        foreach (var f in _filters)
        {
            f.Reset();
        }
    }
}
