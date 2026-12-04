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
/// Detail restore for lossy files: finds the encoder's cut-off from band energies (9…19 kHz, −35 dB edge) and
/// rebuilds the missing octave by full-wave rectifying the octave below and high-passing at the edge (4th order).
/// Mirrored exactly by <c>dsp/Restore.kt</c>.
/// </summary>
public sealed class DetailRestore
{
    public static readonly double[] MeterHzAll = { 9000.0, 11000.0, 13000.0, 15000.0, 17000.0, 19000.0 };
    public const double EdgeDropDb = 15.0, MeterQ = 6.0;
    public const int MeterStages = 3;

    private readonly double[] _meterHz;
    private readonly BiquadFilter[][] _meters;
    private readonly double[] _energy;
    private readonly double _meterAlpha;
    private readonly BiquadFilter _src = new(2), _hp1 = new(2), _hp2 = new(2);
    private double _designedHz, _mix;
    private readonly double _mixStep;
    private int _settle;

    public DetailRestore(int sampleRate)
    {
        SampleRate = sampleRate;
        _meterHz = MeterHzAll.Where(h => h < 0.45 * sampleRate).ToArray();
        _meters = new BiquadFilter[_meterHz.Length][];
        for (int i = 0; i < _meters.Length; i++)
        {
            _meters[i] = new BiquadFilter[MeterStages];
            for (int s = 0; s < MeterStages; s++)
            {
                _meters[i][s] = new BiquadFilter(1);
                _meters[i][s].Configure(BiquadType.BandPass, sampleRate, _meterHz[i], MeterQ, 0.0);
            }
        }
        _energy = new double[_meterHz.Length];
        _meterAlpha = 1.0 - Math.Exp(-1.0 / (0.25 * sampleRate));
        _mixStep = 1.0 / (0.05 * sampleRate);
        _settle = (int)(sampleRate * 0.25);
    }

    public int SampleRate { get; }
    public double Amount { get; set; } = 0.5;
    public double CutoffHz { get; private set; }

    public void Reset()
    {
        foreach (var st in _meters) foreach (var m in st) m.Reset();
        Array.Clear(_energy, 0, _energy.Length);
        _src.Reset(); _hp1.Reset(); _hp2.Reset();
        CutoffHz = 0.0; _designedHz = 0.0; _mix = 0.0; _settle = (int)(SampleRate * 0.25);
    }

    public void Process(JslwAudioBuffer buffer)
    {
        if (buffer.ChannelCount < 2 || _meterHz.Length < 2) return;
        Span<float> l = buffer.GetChannelSpan(0), r = buffer.GetChannelSpan(1);
        int n = buffer.FrameCount;
        for (int i = 0; i < n; i++)
        {
            double m = 0.5 * (l[i] + r[i]);
            for (int k = 0; k < _meters.Length; k++)
            {
                double y = m;
                foreach (var st in _meters[k]) y = st.ProcessSample(0, y);
                _energy[k] += (y * y - _energy[k]) * _meterAlpha;
            }
        }
        if (_settle > 0) _settle -= n;
        if (_settle <= 0) UpdateCutoff();
        double target = CutoffHz > 0.0 ? 1.0 : 0.0;
        if (target == 0.0 && _mix == 0.0) return;
        double g = Compat.Clamp(Amount, 0.0, 1.0) * 0.5;
        for (int i = 0; i < n; i++)
        {
            if (_mix != target) _mix = target > _mix ? Math.Min(target, _mix + _mixStep) : Math.Max(target, _mix - _mixStep);
            double gl = g * _mix;
            double sl = _src.ProcessSample(0, l[i]), sr = _src.ProcessSample(1, r[i]);
            double el = _hp2.ProcessSample(0, _hp1.ProcessSample(0, Math.Abs(sl)));
            double er = _hp2.ProcessSample(1, _hp1.ProcessSample(1, Math.Abs(sr)));
            l[i] = (float)(l[i] + el * gl);
            r[i] = (float)(r[i] + er * gl);
        }
    }

    private void UpdateCutoff()
    {
        double reference = _energy[0];
        if (reference < 1e-10) return;
        double cliff = Math.Pow(10.0, -EdgeDropDb / 10.0);
        double audible = reference * Math.Pow(10.0, -45.0 / 10.0);
        double edge = 0.0;
        for (int k = 2; k < _meterHz.Length; k++)
        {
            double below = _energy[k - 1];
            if (below < audible) break;
            bool allLow = true;
            for (int j = k; j < _meterHz.Length; j++) if (_energy[j] >= below * cliff) { allLow = false; break; }
            if (allLow) { edge = _meterHz[k - 1] * Math.Pow(2.0, 1.0 / 6.0); break; }
        }
        CutoffHz = edge;
        if (edge > 0.0 && Math.Abs(edge - _designedHz) >= 500.0)
        {
            _designedHz = edge;
            _src.Configure(BiquadType.HighPass, SampleRate, edge / 2.0, 0.707, 0.0);
            _hp1.Configure(BiquadType.HighPass, SampleRate, edge, 0.5412, 0.0);
            _hp2.Configure(BiquadType.HighPass, SampleRate, edge, 1.3066, 0.0);
        }
    }
}

/// <summary>
/// Dynamics restore for over-compressed masters: transient shaper (fast ÷ slow envelope, ≤ +4 dB, stereo-linked)
/// weighted by the measured crest factor (none at ≥ 12 dB, full at ≤ 6 dB). Mirrored exactly by <c>dsp/Restore.kt</c>.
/// </summary>
public sealed class DynamicRestore
{
    public const double MaxLiftDb = 4.0, CrestNaturalDb = 12.0, CrestSquashedDb = 6.0;

    private readonly double _fastA, _fastR, _slowA, _slowR, _peakR, _rmsA, _gainA;
    private double _fast, _slow, _peak, _ms, _gain = 1.0;

    public DynamicRestore(int sampleRate)
    {
        SampleRate = sampleRate;
        double Coef(double s) => 1.0 - Math.Exp(-1.0 / (s * sampleRate));
        _fastA = Coef(0.001); _fastR = Coef(0.030);
        _slowA = Coef(0.030); _slowR = Coef(0.300);
        _peakR = Coef(3.0); _rmsA = Coef(3.0);
        _gainA = Coef(0.002);
    }

    public int SampleRate { get; }
    public double Amount { get; set; } = 0.5;
    public double CrestDb { get; private set; } = 20.0;

    public void Reset() { _fast = 0; _slow = 0; _peak = 0; _ms = 0; _gain = 1.0; CrestDb = 20.0; }

    public void Process(JslwAudioBuffer buffer)
    {
        if (buffer.ChannelCount < 2) return;
        Span<float> l = buffer.GetChannelSpan(0), r = buffer.GetChannelSpan(1);
        double amt = Compat.Clamp(Amount, 0.0, 1.0);
        for (int i = 0; i < buffer.FrameCount; i++)
        {
            double d = Math.Max(Math.Abs((double)l[i]), Math.Abs((double)r[i]));
            _fast += (d - _fast) * (d > _fast ? _fastA : _fastR);
            _slow += (d - _slow) * (d > _slow ? _slowA : _slowR);
            _peak = d > _peak ? d : _peak + (d - _peak) * _peakR;
            _ms += (d * d - _ms) * _rmsA;
            CrestDb = _ms > 1e-12 && _peak > 0.0 ? 20.0 * Math.Log10(_peak / Math.Sqrt(_ms)) : 20.0;
            double w = Compat.Clamp((CrestNaturalDb - CrestDb) / (CrestNaturalDb - CrestSquashedDb), 0.0, 1.0);
            double targetDb = 0.0;
            if (w > 0.0 && _slow > 1e-6) targetDb = Compat.Clamp(20.0 * Math.Log10(Math.Max(_fast, 1e-9) / _slow) * 0.8 * amt * w, 0.0, MaxLiftDb);
            double target = Math.Pow(10.0, targetDb / 20.0);
            _gain += (target - _gain) * _gainA;
            if (_gain != 1.0) { l[i] = (float)(l[i] * _gain); r[i] = (float)(r[i] * _gain); }
        }
    }
}
