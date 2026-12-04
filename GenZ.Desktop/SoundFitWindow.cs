/*
 * Copyright (c) 2026 JSL WORKS PVT LTD. All rights reserved.
 * Product of JSL WORKS PVT LTD — www.jslworks.in
 * Proprietary and Confidential. Unauthorized copying or distribution is strictly prohibited.
 */
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CSCore;
using CSCore.SoundOut;
using GenZ.Core;
using JslWorks.SoundEngine.Core;
using JslWorks.SoundEngine.Dsp;

namespace GenZ
{
    /// <summary>
    /// SoundFit – "Tune to my ears": a short hearing test per ear (JSLW Audio Engine HearingTest, the same procedure
    /// as on Android) that gives these headphones a correction curve. Kept per output device.
    /// </summary>
    public class SoundFitWindow : Window
    {
        const int Rate = 48000;
        readonly string device;
        readonly StackPanel body = new StackPanel();
        HearingTest test;
        ISoundOut tone;
        bool busy;

        public bool Changed { get; private set; }

        public SoundFitWindow(Window owner)
        {
            device = AudioPlus.DeviceKey;
            Owner = owner; WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Title = "SoundFit – Tune to my ears";
            Width = 580; SizeToContent = SizeToContent.Height; MinHeight = 420; ResizeMode = ResizeMode.NoResize;
            SetResourceReference(BackgroundProperty, "BgBrush");
            SetResourceReference(FontFamilyProperty, "BodyFont");
            try { Icon = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Assets/genz.png")); } catch { }
            body.Margin = new Thickness(28, 24, 28, 24);
            Content = body;
            KeyDown += OnKey;
            Closed += (s, e) => StopTone();
            Intro();
        }

        static TextBlock Text(string t, double size, bool bold = false, string brush = "TextBrush")
        {
            var tb = new TextBlock { Text = t, FontSize = size, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) };
            if (bold) tb.FontWeight = FontWeights.Bold;
            tb.SetResourceReference(TextBlock.ForegroundProperty, brush);
            return tb;
        }

        /// <summary>Gradient icon tile + title + device, like the Sound page cards.</summary>
        static FrameworkElement Header(string title, string sub)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 16) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition());
            var tile = new Border { Width = 48, Height = 48, CornerRadius = new CornerRadius(14) };
            tile.SetResourceReference(Border.BackgroundProperty, "HeaderBrush");
            var ic = new System.Windows.Shapes.Path { Stretch = Stretch.Uniform, Margin = new Thickness(11), Fill = Brushes.White };
            ic.SetResourceReference(System.Windows.Shapes.Path.DataProperty, "IcHeadphones");
            tile.Child = ic;
            g.Children.Add(tile);
            var sp = new StackPanel { Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            var t = Text(title, 22, true); t.Margin = new Thickness(0);
            var s2 = Text(sub, 13, false, "AccentBrush"); s2.Margin = new Thickness(0, 2, 0, 0);
            sp.Children.Add(t); sp.Children.Add(s2);
            Grid.SetColumn(sp, 1); g.Children.Add(sp);
            return g;
        }

        static Button Btn(string t, RoutedEventHandler click, bool accent = false)
        {
            var b = new Button { Content = t, Margin = new Thickness(0, 6, 10, 0), MinWidth = 150 };
            b.SetResourceReference(StyleProperty, accent ? "PillButton" : "GhostPill");
            b.Click += click;
            return b;
        }

        void Intro()
        {
            body.Children.Clear();
            body.Children.Add(Header("Tune to my ears", "Playing on " + device));
            body.Children.Add(Text("SoundFit plays short beeps in each ear, from soft to very quiet. Answer whether you hear them. " +
                "GEN-Z then shapes the sound for these headphones and your ears – gently: at most +3 dB of bass and +6 dB elsewhere.", 14));
            body.Children.Add(Text("•  Sit somewhere quiet and wear the headphones properly.\n•  Set Windows' volume to about half and keep it there.\n" +
                "•  Keys: Space = I hear it,  N = I don't.", 13.5, false, "Text2Brush"));
            var row = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
            row.Children.Add(Btn("Quick test (≈ 2 min)", (s, e) => Start(false), true));
            row.Children.Add(Btn("Full test (≈ 4 min)", (s, e) => Start(true)));
            body.Children.Add(row);
            var p = AudioPlus.Profile(device);
            if (p != null)
            {
                body.Children.Add(Text("A SoundFit profile is saved for these headphones (" + DateTime.FromBinary(p.Time).ToString("d MMM yyyy") + ").", 13, false, "Text2Brush"));
                var r2 = new WrapPanel();
                var on = new CheckBox { Content = "Use it", IsChecked = p.On, Margin = new Thickness(0, 8, 18, 0), VerticalAlignment = VerticalAlignment.Center };
                on.SetResourceReference(ForegroundProperty, "TextBrush");
                on.Checked += (s, e) => { p.On = true; Save(); };
                on.Unchecked += (s, e) => { p.On = false; Save(); };
                r2.Children.Add(on);
                r2.Children.Add(Btn("Delete profile", (s, e) => { Settings.Current.SoundFit.Remove(device); Save(); Intro(); }));
                body.Children.Add(r2);
            }
        }

        void Save() { Settings.Save(); AudioPlus.Changed(); Changed = true; }

        void Start(bool full)
        {
            Player.Pause(true);
            test = full ? HearingTest.Full() : HearingTest.Quick();
            Ask();
        }

        TextBlock where, progress;
        ProgressBar bar;

        void Ask()
        {
            var cur = test.Current();
            if (cur == null) { Finish(); return; }
            var p = cur.Value;
            if (where == null || !body.Children.Contains(where))
            {
                body.Children.Clear();
                body.Children.Add(Header("Listen…", "SoundFit · " + device));
                where = Text("", 15, false, "AccentBrush"); body.Children.Add(where);
                bar = new ProgressBar { Height = 6, Maximum = test.TotalPoints, Margin = new Thickness(0, 6, 0, 6) };
                body.Children.Add(bar);
                progress = Text("", 12.5, false, "Text2Brush"); body.Children.Add(progress);
                var row = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) };
                row.Children.Add(Btn("I hear it  (Space)", (s, e) => Answer(true), true));
                row.Children.Add(Btn("I don't  (N)", (s, e) => Answer(false)));
                row.Children.Add(Btn("Play again", (s, e) => Play()));
                body.Children.Add(row);
            }
            where.Text = (p.Ear == 0 ? "Left ear" : "Right ear") + " · " + (p.FrequencyHz >= 1000 ? (p.FrequencyHz / 1000) + " kHz" : p.FrequencyHz + " Hz");
            bar.Value = test.PointsDone;
            progress.Text = test.PointsDone + " of " + test.TotalPoints + " done";
            Play();
        }

        void Answer(bool heard)
        {
            if (test == null || test.IsDone || busy) return;
            test.Answer(heard);
            Ask();
        }

        void OnKey(object s, KeyEventArgs e)
        {
            if (test == null || test.IsDone) return;
            if (e.Key == Key.Space) { Answer(true); e.Handled = true; }
            else if (e.Key == Key.N) { Answer(false); e.Handled = true; }
        }

        void Play()
        {
            var cur = test?.Current();
            if (cur == null) return;
            StopTone();
            try
            {
                var b = new JslwAudioBuffer(2, ToneBurst.Frames(Rate), Rate);
                ToneBurst.Render(b, cur.Value.FrequencyHz, cur.Value.LevelDbfs, cur.Value.Ear);
                var src = new BufferSource(b.ToInterleavedFloat(), new WaveFormat(Rate, 32, 2, AudioEncoding.IeeeFloat));
                tone = WasapiOut.IsSupportedOnCurrentPlatform ? (ISoundOut)new WasapiOut() : new DirectSoundOut();
                tone.Initialize(src.ToWaveSource());
                tone.Play();
            }
            catch { }
        }

        void StopTone()
        {
            try { tone?.Stop(); tone?.Dispose(); } catch { }
            tone = null;
        }

        void Finish()
        {
            StopTone();
            var p = new SoundFitProfile
            {
                On = true, Full = test.FrequenciesHz.Length > 6, Time = DateTime.Now.ToBinary(),
                Hz = test.FrequenciesHz, Left = test.Thresholds[0], Right = test.Thresholds[1],
            };
            Settings.Current.SoundFit[device] = p;
            Save();
            test = null; where = null;
            body.Children.Clear();
            body.Children.Add(Header("Tuned to your ears ✓", device));
            body.Children.Add(Text("SoundFit is now on for " + device + ". Play a song you know well – switch it off any time in Sound › SoundFit.", 14));
            body.Children.Add(Btn("Done", (s, e) => Close(), true));
        }

        /// <summary>Plays a rendered tone once.</summary>
        sealed class BufferSource : ISampleSource
        {
            readonly float[] data; int pos;
            public BufferSource(float[] d, WaveFormat f) { data = d; WaveFormat = f; }
            public WaveFormat WaveFormat { get; }
            public bool CanSeek => true;
            public long Position { get => pos; set => pos = (int)value; }
            public long Length => data.Length;
            public int Read(float[] buffer, int offset, int count)
            {
                int n = Math.Min(count, data.Length - pos);
                if (n <= 0) return 0;
                Array.Copy(data, pos, buffer, offset, n); pos += n;
                return n;
            }
            public void Dispose() { }
        }
    }
}
