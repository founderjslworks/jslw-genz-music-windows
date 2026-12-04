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

/// <summary>
/// Look-ahead, channel-linked peak limiter — the last stage of every chain.
/// </summary>
/// <remarks>
/// The signal is delayed by L = look-ahead samples. A sliding-window maximum over the next L + 1
/// input frames (monotonic queue, O(1), no allocation) gives the gain needed to keep the delayed
/// sample under the ceiling. Gain falls with a fast attack (≈ 99 % within L samples) and recovers
/// with an exponential release. A final hard clamp guarantees the ceiling; <see cref="SafetyClampCount"/>
/// counts how often it acted. Below the ceiling the gain stays exactly 1 (bit-transparent, delayed).
/// </remarks>
public sealed class PeakLimiter
{
    private readonly float[][] _delay;
    private readonly double[] _qVal;
    private readonly long[] _qIdx;
    private readonly int _lookahead;
    private readonly double _attack;
    private readonly double _release;
    private int _qHead, _qCount, _pos;
    private long _t;
    private double _gain = 1;
    private double _ceiling;

    public PeakLimiter(int channels, int sampleRate, double ceilingDb = -1.0, double lookaheadMs = 1.5, double releaseMs = 60.0)
    {
        Channels = channels;
        SampleRate = sampleRate;
        _lookahead = Math.Max(1, (int)Math.Floor(lookaheadMs * sampleRate / 1000.0 + 0.5));
        _delay = new float[channels][];
        for (int c = 0; c < channels; c++)
        {
            _delay[c] = new float[_lookahead];
        }
        _qVal = new double[_lookahead + 2];
        _qIdx = new long[_lookahead + 2];
        _attack = Math.Exp(-5.0 / _lookahead);
        _release = Math.Exp(-1000.0 / (releaseMs * sampleRate));
        CeilingDb = ceilingDb;
    }

    public int Channels { get; }
    public int SampleRate { get; }

    /// <summary>Delay introduced by the look-ahead, in samples.</summary>
    public int LatencySamples => _lookahead;

    public long SafetyClampCount { get; private set; }

    /// <summary>Current gain reduction in dB (≤ 0).</summary>
    public double GainReductionDb => 20 * Math.Log10(_gain);

    public double CeilingDb
    {
        get => 20 * Math.Log10(_ceiling);
        set => _ceiling = Math.Pow(10.0, value / 20.0);
    }

    public void Process(JslwAudioBuffer buffer)
    {
        int ch = Math.Min(buffer.ChannelCount, Channels);
        int cap = _qVal.Length;
        float ceilF = (float)_ceiling;
        for (int f = 0; f < buffer.FrameCount; f++)
        {
            double peak = 0;
            for (int c = 0; c < ch; c++)
            {
                double a = Math.Abs(buffer.GetChannelArray(c)[f]);
                if (a > peak)
                {
                    peak = a;
                }
            }

            // Sliding max over the last L + 1 input frames.
            while (_qCount > 0 && _qVal[(_qHead + _qCount - 1) % cap] <= peak)
            {
                _qCount--;
            }
            int tail = (_qHead + _qCount) % cap;
            _qVal[tail] = peak;
            _qIdx[tail] = _t;
            _qCount++;
            while (_qIdx[_qHead] <= _t - (_lookahead + 1))
            {
                _qHead = (_qHead + 1) % cap;
                _qCount--;
            }
            double windowMax = _qVal[_qHead];
            _t++;

            double target = windowMax > _ceiling ? _ceiling / windowMax : 1.0;
            _gain = target < _gain
                ? target + (_gain - target) * _attack
                : target + (_gain - target) * _release;

            for (int c = 0; c < ch; c++)
            {
                float[] s = buffer.GetChannelArray(c);
                float delayed = _delay[c][_pos];
                _delay[c][_pos] = s[f];
                float y = (float)(delayed * _gain);
                if (y > ceilF)
                {
                    y = ceilF;
                    SafetyClampCount++;
                }
                else if (y < -ceilF)
                {
                    y = -ceilF;
                    SafetyClampCount++;
                }
                s[f] = y;
            }
            _pos = (_pos + 1) % _lookahead;
        }
    }

    public void Reset()
    {
        foreach (float[] d in _delay)
        {
            Array.Clear(d, 0, d.Length);
        }
        _qHead = _qCount = _pos = 0;
        _t = 0;
        _gain = 1;
        SafetyClampCount = 0;
    }
}
