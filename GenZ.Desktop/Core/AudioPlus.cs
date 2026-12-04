/*
 * Copyright (c) 2026 JSL WORKS PVT LTD. All rights reserved.
 * Product of JSL WORKS PVT LTD — www.jslworks.in
 * Proprietary and Confidential. Unauthorized copying or distribution is strictly prohibited.
 */
using System;
using CSCore;
using JslWorks.SoundEngine.Core;
using JslWorks.SoundEngine.Dsp;

namespace GenZ.Core
{
    /// <summary>A SoundFit ("Tune to my ears") result for one output device.</summary>
    public class SoundFitProfile
    {
        public bool On { get; set; } = true;
        public bool Full { get; set; }
        public long Time { get; set; }
        public double[] Hz { get; set; }
        public double[] Left { get; set; }
        public double[] Right { get; set; }

        public bool Valid => Hz != null && Left != null && Right != null && Hz.Length > 0 && Left.Length == Hz.Length && Right.Length == Hz.Length;
    }

    /// <summary>
    /// JSLW Audio+ for Windows – the JSLW Audio Engine stages around GEN-Z's Home Theater, in the same order as on
    /// Android: <see cref="AudioPlusPre"/> (Detail Restore, Dynamic Restore, SoundFit) before the equalizer, and
    /// <see cref="AudioPlusPost"/> (K-weighted level matching + look-ahead limiter at −1 dBFS) after the Home Theater.
    /// All processing is 32-bit float and happens only inside GEN-Z.
    /// </summary>
    public static class AudioPlus
    {
        /// <summary>Audio+ plays +1.5 dB above the original's loudness (K-weighted); it yields whenever the limiter works hard.</summary>
        public const double LoudnessLift = 1.189;
        public const double MaxMakeup = 1.78;   // +5 dB

        /// <summary>Name of the output SoundFit profiles are kept for (the Windows default playback device).</summary>
        public static string DeviceKey
        {
            get
            {
                if ((DateTime.UtcNow - keyAt).TotalSeconds > 5)
                {
                    try { key = AudioDevice.Read(false).Name ?? "PC"; } catch { key = "PC"; }
                    keyAt = DateTime.UtcNow;
                }
                return key;
            }
        }
        static string key = "PC";
        static DateTime keyAt;
        public static void DeviceChanged() => keyAt = DateTime.MinValue;

        public static SoundFitProfile Profile(string device = null)
        {
            var d = device ?? DeviceKey;
            return Settings.Current.SoundFit != null && Settings.Current.SoundFit.TryGetValue(d, out var p) && p != null && p.Valid ? p : null;
        }

        public static SoundFitProfile Active() { var p = Profile(); return p != null && p.On ? p : null; }

        /// <summary>Live figures for the Sound page ("Detail ↑16 kHz").</summary>
        public static volatile float LiveCutoffHz = -1;
        public static volatile float LiveCrestDb = -1;
        public static volatile float LiveMakeupDb;

        /// <summary>Bumped when a setting changes so the running stages pick it up at the next block.</summary>
        public static volatile int Generation;
        public static void Changed() => Generation++;

        internal sealed class KWeight
        {
            readonly BiquadFilter hs = new BiquadFilter(2), hp = new BiquadFilter(2);
            public KWeight(int rate)
            {
                hs.Configure(BiquadType.HighShelf, rate, 1681.974450955533, 0.7071752369554196, 3.999843853973347);
                hp.Configure(BiquadType.HighPass, rate, 38.13547087602444, 0.5003270373238773, 0.0);
            }
            public double Weigh(int ch, double x) => hp.ProcessSample(ch, hs.ProcessSample(ch, x));
        }

        /// <summary>Shared between the two stages of one song: K-weighted input power, measured before any processing.</summary>
        internal sealed class Meter { public double PIn; }

        /// <summary>Copies an interleaved block into the engine's planar buffer (reused while the block size stays the same).</summary>
        internal static JslwAudioBuffer Planar(ref JslwAudioBuffer b, float[] buf, int offset, int frames, int rate)
        {
            if (b == null || b.FrameCount != frames) b = new JslwAudioBuffer(2, frames, rate);
            var l = b.GetChannelArray(0); var r = b.GetChannelArray(1);
            for (int i = 0, k = offset; i < frames; i++, k += 2) { l[i] = buf[k]; r[i] = buf[k + 1]; }
            return b;
        }

        internal static void Interleave(JslwAudioBuffer b, float[] buf, int offset, int frames)
        {
            var l = b.GetChannelArray(0); var r = b.GetChannelArray(1);
            for (int i = 0, k = offset; i < frames; i++, k += 2) { buf[k] = l[i]; buf[k + 1] = r[i]; }
        }
    }

    /// <summary>First stage: measures the original's loudness, then Detail Restore, Dynamic Restore and SoundFit.</summary>
    public sealed class AudioPlusPre : ISampleSource
    {
        readonly ISampleSource src;
        readonly int rate;
        readonly bool stereo;
        readonly DetailRestore detail;
        readonly DynamicRestore dynamics;
        readonly AudioPlus.KWeight kIn;
        internal readonly AudioPlus.Meter Meter = new AudioPlus.Meter();
        SoundFitEqualizer fit;
        int gen = -1;
        JslwAudioBuffer block;

        public AudioPlusPre(ISampleSource source)
        {
            src = source;
            rate = source.WaveFormat.SampleRate;
            stereo = source.WaveFormat.Channels == 2;
            if (!stereo) return;
            detail = new DetailRestore(rate) { Amount = 0.6 };
            dynamics = new DynamicRestore(rate) { Amount = 0.5 };
            kIn = new AudioPlus.KWeight(rate);
        }

        public WaveFormat WaveFormat => src.WaveFormat;
        public bool CanSeek => src.CanSeek;
        public long Position { get => src.Position; set => src.Position = value; }
        public long Length => src.Length;

        void Sync()
        {
            if (gen == AudioPlus.Generation) return;
            gen = AudioPlus.Generation;
            var p = AudioPlus.Active();
            if (p == null) { fit = null; return; }
            try { var e = new SoundFitEqualizer(rate); e.SetProfile(p.Hz, p.Left, p.Right); fit = e; } catch { fit = null; }
        }

        public int Read(float[] buffer, int offset, int count)
        {
            int n = src.Read(buffer, offset, count);
            if (!stereo || n < 2) return n;
            Sync();
            int frames = n / 2;
            const double avg = 0.02;
            double s = 0;
            for (int i = 0, k = offset; i < frames; i++, k += 2)
            {
                double a = kIn.Weigh(0, buffer[k]), b = kIn.Weigh(1, buffer[k + 1]);
                s += a * a + b * b;
            }
            Meter.PIn += (s / frames - Meter.PIn) * avg;
            var c = Settings.Current;
            if (!c.HqDetail && !c.HqDynamics && fit == null) { AudioPlus.LiveCutoffHz = -1; AudioPlus.LiveCrestDb = -1; return n; }
            var x = AudioPlus.Planar(ref block, buffer, offset, frames, rate);
            if (c.HqDetail) { detail.Process(x); AudioPlus.LiveCutoffHz = (float)detail.CutoffHz; } else AudioPlus.LiveCutoffHz = -1;
            if (c.HqDynamics) { dynamics.Process(x); AudioPlus.LiveCrestDb = (float)dynamics.CrestDb; } else AudioPlus.LiveCrestDb = -1;
            fit?.Process(x);
            AudioPlus.Interleave(x, buffer, offset, frames);
            return n;
        }

        public void Dispose() => src.Dispose();
    }

    /// <summary>
    /// Last stage: brings the processed song back to the original's loudness (+1.5 dB), measured K-weighted like a
    /// loudness meter, then a look-ahead limiter at −1 dBFS so nothing ever clips.
    /// </summary>
    public sealed class AudioPlusPost : ISampleSource
    {
        readonly ISampleSource src;
        readonly AudioPlus.Meter meter;
        readonly int rate;
        readonly bool stereo;
        readonly AudioPlus.KWeight kOut;
        readonly PeakLimiter limiter;
        double pOut;
        float makeup = 1f;
        JslwAudioBuffer block;

        internal AudioPlusPost(ISampleSource source, AudioPlus.Meter shared)
        {
            src = source; meter = shared;
            rate = source.WaveFormat.SampleRate;
            stereo = source.WaveFormat.Channels == 2;
            if (!stereo) return;
            kOut = new AudioPlus.KWeight(rate);
            limiter = new PeakLimiter(2, rate, -1.0);
        }

        public WaveFormat WaveFormat => src.WaveFormat;
        public bool CanSeek => src.CanSeek;
        public long Position { get => src.Position; set => src.Position = value; }
        public long Length => src.Length;

        public int Read(float[] buffer, int offset, int count)
        {
            int n = src.Read(buffer, offset, count);
            if (!stereo || n < 2 || !Settings.Current.LevelMatch) { AudioPlus.LiveMakeupDb = 0; return n; }
            int frames = n / 2;
            const double avg = 0.02;
            if (makeup != 1f) for (int k = offset; k < offset + frames * 2; k++) buffer[k] *= makeup;
            double s = 0;
            for (int i = 0, k = offset; i < frames; i++, k += 2)
            {
                double a = kOut.Weigh(0, buffer[k]), b = kOut.Weigh(1, buffer[k + 1]);
                s += a * a + b * b;
            }
            var x = AudioPlus.Planar(ref block, buffer, offset, frames, rate);
            limiter.Process(x);
            AudioPlus.Interleave(x, buffer, offset, frames);
            double blockOut = s / frames;
            if (meter.PIn > 1e-7)
            {
                pOut += (blockOut - pOut) * avg;
                if (limiter.GainReductionDb < -1.5) makeup = Math.Max(1f, makeup * 0.98f);   // yield to the limiter: no pumping
                else if (pOut > 1e-9)
                {
                    // pOut was measured after this block's makeup: aim for the original's loudness, +1.5 dB
                    double want = Math.Max(0.89, Math.Min(AudioPlus.MaxMakeup, makeup * Math.Sqrt(meter.PIn / pOut) * AudioPlus.LoudnessLift));
                    makeup += (float)((want - makeup) * 0.03);
                }
            }
            AudioPlus.LiveMakeupDb = (float)(20 * Math.Log10(makeup));
            return n;
        }

        public void Dispose() => src.Dispose();
    }
}
