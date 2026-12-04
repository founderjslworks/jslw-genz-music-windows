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
/// JSLW SoundFit — "Tune to my ears" (ADR-004 / ADR-005, Phase 3a). Mirrored exactly by <c>dsp/SoundFit.kt</c>.
/// A hearing test measures, per ear and frequency, the quietest tone heard through the listener's own earphones;
/// thresholds relative to the same ear's 1 kHz threshold become a per-ear correction by the half-gain rule
/// (½ · Δthreshold, −12…+6 dB) plus a small left/right balance (≤ ±3 dB). A comfort correction, not a medical test.
/// </summary>
public static class SoundFit
{
    public const double MaxBoostDb = 6.0;
    public const double MaxCutDb = -12.0;
    public const double MaxBalanceDb = 3.0;
    public const double ReferenceHz = 1000.0;

    /// <summary>Quick test: 6 frequencies per ear (≈ 2 minutes).</summary>
    public static readonly double[] QuickHz = { 250.0, 500.0, 1000.0, 2000.0, 4000.0, 8000.0 };
    /// <summary>Full test: 10 frequencies per ear (≈ 5 minutes).</summary>
    public static readonly double[] FullHz = { 125.0, 250.0, 500.0, 1000.0, 2000.0, 3000.0, 4000.0, 6000.0, 8000.0, 12000.0 };

    public static int ReferenceIndex(double[] frequenciesHz)
    {
        int r = 0;
        for (int i = 0; i < frequenciesHz.Length; i++)
            if (Math.Abs(frequenciesHz[i] - ReferenceHz) < Math.Abs(frequenciesHz[r] - ReferenceHz)) r = i;
        return r;
    }

    /// <summary>Bass boosts stay small (they boom and leak in earphones).</summary>
    public const double MaxBassBoostDb = 3.0;
    public const double BassLimitHz = 200.0;
    /// <summary>Cuts in the presence range (voices, detail) stay gentle so nothing sounds muffled.</summary>
    public const double MaxPresenceCutDb = -4.0;
    public const double PresenceLoHz = 1500.0;
    public const double PresenceHiHz = 6000.0;

    /// <summary>Normal hearing: free-field threshold of hearing, ISO 389-7 (dB SPL).</summary>
    private static readonly double[] NormalHz = { 125.0, 250.0, 500.0, 1000.0, 2000.0, 3000.0, 4000.0, 6000.0, 8000.0, 10000.0, 12500.0, 14000.0, 16000.0 };
    private static readonly double[] NormalDb = { 22.1, 11.4, 4.4, 2.4, -1.3, -5.8, -5.4, 4.3, 12.6, 13.9, 12.3, 18.4, 40.2 };

    public static double NormalThresholdDb(double hz)
    {
        if (hz <= NormalHz[0]) return NormalDb[0];
        int last = NormalHz.Length - 1;
        if (hz >= NormalHz[last]) return NormalDb[last];
        int i = 0;
        while (hz > NormalHz[i + 1]) i++;
        double t = Math.Log(hz / NormalHz[i]) / Math.Log(NormalHz[i + 1] / NormalHz[i]);
        return NormalDb[i] + (NormalDb[i + 1] - NormalDb[i]) * t;
    }

    /// <summary>Half of the ear's departure from normal hearing (relative to 1 kHz); −12…+6 dB, bass ≤ +3 dB.</summary>
    public static double[] CorrectionDb(double[] frequenciesHz, double[] thresholdsDb)
    {
        if (frequenciesHz.Length != thresholdsDb.Length) throw new ArgumentException("length mismatch");
        int r = ReferenceIndex(frequenciesHz);
        double nRef = NormalThresholdDb(frequenciesHz[r]);
        var g = new double[frequenciesHz.Length];
        for (int i = 0; i < g.Length; i++)
        {
            double deviation = (thresholdsDb[i] - thresholdsDb[r]) - (NormalThresholdDb(frequenciesHz[i]) - nRef);
            double maxBoost = frequenciesHz[i] < BassLimitHz ? MaxBassBoostDb : MaxBoostDb;
            double maxCut = frequenciesHz[i] >= PresenceLoHz && frequenciesHz[i] <= PresenceHiHz ? MaxPresenceCutDb : MaxCutDb;
            g[i] = Compat.Clamp(0.5 * deviation, maxCut, maxBoost);
        }
        return g;
    }

    /// <summary>Returns { left dB, right dB }.</summary>
    public static double[] BalanceDb(double leftRefThresholdDb, double rightRefThresholdDb)
    {
        double g = Compat.Clamp(0.25 * (leftRefThresholdDb - rightRefThresholdDb), -MaxBalanceDb, MaxBalanceDb);
        return new[] { g, -g };
    }

    public static EqBand[] Bands(double[] frequenciesHz, double[] gainsDb)
    {
        int n = Math.Min(frequenciesHz.Length, ParametricEqualizer.MaxBands);
        var b = new EqBand[n];
        for (int i = 0; i < n; i++)
        {
            if (i == 0) b[i] = new EqBand(BiquadType.LowShelf, frequenciesHz[i], gainsDb[i], 0.707);
            else if (i == n - 1) b[i] = new EqBand(BiquadType.HighShelf, frequenciesHz[i], gainsDb[i], 0.707);
            else
            {
                double bw = 0.5 * (Log2(frequenciesHz[i] / frequenciesHz[i - 1]) + Log2(frequenciesHz[i + 1] / frequenciesHz[i]));
                b[i] = new EqBand(BiquadType.Peaking, frequenciesHz[i], gainsDb[i], QForBandwidth(bw));
            }
        }
        return b;
    }

    public static double QForBandwidth(double octaves)
    {
        double p = Math.Pow(2.0, Math.Max(octaves, 0.1));
        return Math.Sqrt(p) / (p - 1.0);
    }

    private static double Log2(double x) => Math.Log(x) / Math.Log(2.0);
}

/// <summary>Per-ear correction equalizer. Zero allocation while processing.</summary>
public sealed class SoundFitEqualizer
{
    private readonly BiquadFilter[] _left = new BiquadFilter[ParametricEqualizer.MaxBands];
    private readonly BiquadFilter[] _right = new BiquadFilter[ParametricEqualizer.MaxBands];
    private int _nLeft, _nRight;
    private float _gainLeft = 1f, _gainRight = 1f;

    public SoundFitEqualizer(int sampleRate)
    {
        SampleRate = sampleRate;
        for (int i = 0; i < _left.Length; i++) { _left[i] = new BiquadFilter(1); _right[i] = new BiquadFilter(1); }
    }

    public int SampleRate { get; }
    public bool IsActive => _nLeft > 0 || _nRight > 0;

    public void SetProfile(double[] frequenciesHz, double[] thresholdsLeftDb, double[] thresholdsRightDb)
    {
        var gl = SoundFit.CorrectionDb(frequenciesHz, thresholdsLeftDb);
        var gr = SoundFit.CorrectionDb(frequenciesHz, thresholdsRightDb);
        int r = SoundFit.ReferenceIndex(frequenciesHz);
        var bal = SoundFit.BalanceDb(thresholdsLeftDb[r], thresholdsRightDb[r]);
        SetCurves(frequenciesHz, gl, gr, bal[0], bal[1]);
    }

    public void SetCurves(double[] frequenciesHz, double[] gainsLeftDb, double[] gainsRightDb, double balanceLeftDb, double balanceRightDb)
    {
        var bl = SoundFit.Bands(frequenciesHz, gainsLeftDb);
        var br = SoundFit.Bands(frequenciesHz, gainsRightDb);
        for (int i = 0; i < bl.Length; i++) _left[i].Configure(bl[i].Type, SampleRate, bl[i].FrequencyHz, bl[i].Q, bl[i].GainDb);
        for (int i = 0; i < br.Length; i++) _right[i].Configure(br[i].Type, SampleRate, br[i].FrequencyHz, br[i].Q, br[i].GainDb);
        _nLeft = bl.Length; _nRight = br.Length;
        _gainLeft = JslwAudioBuffer.DbToLinear(balanceLeftDb);
        _gainRight = JslwAudioBuffer.DbToLinear(balanceRightDb);
        Reset();
    }

    public void Clear() { _nLeft = 0; _nRight = 0; _gainLeft = 1f; _gainRight = 1f; Reset(); }

    public void Process(JslwAudioBuffer buffer)
    {
        if (!IsActive || buffer.ChannelCount < 2) return;
        Span<float> l = buffer.GetChannelSpan(0), r = buffer.GetChannelSpan(1);
        if (_gainLeft != 1f) for (int i = 0; i < l.Length; i++) l[i] *= _gainLeft;
        if (_gainRight != 1f) for (int i = 0; i < r.Length; i++) r[i] *= _gainRight;
        for (int b = 0; b < _nLeft; b++) _left[b].ProcessChannel(0, l);
        for (int b = 0; b < _nRight; b++) _right[b].ProcessChannel(0, r);
    }

    public double ResponseDb(int ear, double frequency)
    {
        var f = ear == 0 ? _left : _right;
        int n = ear == 0 ? _nLeft : _nRight;
        double db = JslwAudioBuffer.LinearToDb(ear == 0 ? _gainLeft : _gainRight);
        for (int b = 0; b < n; b++) db += f[b].MagnitudeDb(frequency, SampleRate);
        return db;
    }

    public void Reset() { foreach (var f in _left) f.Reset(); foreach (var f in _right) f.Reset(); }
}

/// <summary>Test tone: three soft pips (220 ms on / 180 ms off, 15 ms raised-cosine edges).</summary>
public static class ToneBurst
{
    public const double OnSeconds = 0.220;
    public const double OffSeconds = 0.180;
    public const double RampSeconds = 0.015;
    public const int Pips = 3;

    public static int Frames(int sampleRate) => Pips * (SecondsToFrames(OnSeconds, sampleRate) + SecondsToFrames(OffSeconds, sampleRate));

    /// <summary>Writes the pips from frame 0 (silence elsewhere). ear: 0 = left, 1 = right, 2 = both.</summary>
    public static void Render(JslwAudioBuffer buffer, double frequencyHz, double levelDbfs, int ear)
    {
        int fs = buffer.SampleRate;
        int on = SecondsToFrames(OnSeconds, fs), off = SecondsToFrames(OffSeconds, fs), ramp = SecondsToFrames(RampSeconds, fs);
        double a = JslwAudioBuffer.DbToLinear(levelDbfs);
        double w = 2.0 * Math.PI * frequencyHz / fs;
        for (int c = 0; c < buffer.ChannelCount; c++) buffer.GetChannelSpan(c).Clear();
        int n = buffer.FrameCount;
        for (int p = 0; p < Pips; p++)
        {
            int start = p * (on + off);
            for (int i = 0; i < on; i++)
            {
                int k = start + i;
                if (k >= n) break;
                double env = i < ramp ? 0.5 - 0.5 * Math.Cos(Math.PI * i / ramp)
                    : i >= on - ramp ? 0.5 - 0.5 * Math.Cos(Math.PI * (on - 1 - i) / ramp)
                    : 1.0;
                float v = (float)(a * env * Math.Sin(w * i));
                if (ear == 0 || ear == 2) buffer.GetChannelSpan(0)[k] = v;
                if ((ear == 1 || ear == 2) && buffer.ChannelCount > 1) buffer.GetChannelSpan(1)[k] = v;
            }
        }
    }

    private static int SecondsToFrames(double s, int fs) => (int)(s * fs + 0.5);
}

/// <summary>
/// Hearing-test procedure: shortened Hughson–Westlake staircase per ear and frequency (−10 dB while heard,
/// +5 dB after a miss; threshold = lowest level heard on two ascending presentations). Mirrors HearingTest (Kotlin).
/// </summary>
public sealed class HearingTest
{
    public readonly record struct Presentation(int Ear, double FrequencyHz, double LevelDbfs);

    public const double StartDbfs = -40.0, MinDbfs = -100.0, MaxDbfs = -10.0, StepDownDb = 10.0, StepUpDb = 5.0;
    public const int MaxPresentations = 14;

    public static HearingTest Quick() => new(SoundFit.QuickHz);
    public static HearingTest Full() => new(SoundFit.FullHz);

    private int _ear, _step, _presentations;
    private double _level = StartDbfs;
    private bool _lastMissed;
    private readonly List<double> _ascendingHeard = new();

    public HearingTest(double[] frequenciesHz)
    {
        FrequenciesHz = frequenciesHz;
        int r = SoundFit.ReferenceIndex(frequenciesHz);
        var order = new List<int> { r };
        for (int i = 0; i < frequenciesHz.Length; i++) if (i != r) order.Add(i);
        Order = order.ToArray();
        Thresholds = new[] { Fill(frequenciesHz.Length), Fill(frequenciesHz.Length) };
        NoResponse = new[] { new bool[frequenciesHz.Length], new bool[frequenciesHz.Length] };
    }

    private static double[] Fill(int n) { var a = new double[n]; Compat.Fill(a, double.NaN); return a; }

    public double[] FrequenciesHz { get; }
    public int[] Order { get; }
    public double[][] Thresholds { get; }
    public bool[][] NoResponse { get; }
    public bool IsDone => _ear >= 2;
    public int TotalPoints => 2 * FrequenciesHz.Length;
    public int PointsDone => IsDone ? TotalPoints : _ear * FrequenciesHz.Length + _step;

    public Presentation? Current() => IsDone ? null : new Presentation(_ear, FrequenciesHz[Order[_step]], _level);

    public void Answer(bool heard)
    {
        if (IsDone) return;
        _presentations++;
        if (heard)
        {
            if (_lastMissed)
            {
                _ascendingHeard.Add(_level);
                int same = 0; foreach (var v in _ascendingHeard) if (v == _level) same++;
                if (same >= 2) { FinishPoint(_level, false); return; }
            }
            if (_level <= MinDbfs) { FinishPoint(MinDbfs, false); return; }
            _lastMissed = false;
            _level = Math.Max(MinDbfs, _level - StepDownDb);
        }
        else
        {
            if (_level >= MaxDbfs) { FinishPoint(MaxDbfs + StepUpDb, true); return; }
            _lastMissed = true;
            _level = Math.Min(MaxDbfs, _level + StepUpDb);
        }
        if (_presentations >= MaxPresentations)
        {
            double t;
            if (_ascendingHeard.Count > 0) { t = double.PositiveInfinity; foreach (var v in _ascendingHeard) t = Math.Min(t, v); }
            else t = _lastMissed ? _level : _level + StepDownDb;
            FinishPoint(t, _ascendingHeard.Count == 0 && _lastMissed && _level >= MaxDbfs);
        }
    }

    private void FinishPoint(double thresholdDb, bool none)
    {
        int idx = Order[_step];
        Thresholds[_ear][idx] = thresholdDb;
        NoResponse[_ear][idx] = none;
        _presentations = 0; _lastMissed = false; _ascendingHeard.Clear(); _level = StartDbfs;
        _step++;
        if (_step >= Order.Length) { _step = 0; _ear++; }
    }
}
