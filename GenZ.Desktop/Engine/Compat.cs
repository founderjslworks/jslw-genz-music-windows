/*
 * Copyright (c) 2026 JSL WORKS PVT LTD. All rights reserved.
 * Product of JSL WORKS PVT LTD — www.jslworks.in
 * Proprietary and Confidential. Unauthorized copying or distribution is strictly prohibited.
 */

// The JSLW Audio Engine targets modern .NET; GEN-Z for Windows runs on .NET Framework 4.8 (Windows 7 onward).
// These helpers stand in for the few newer APIs the engine uses, so its DSP files compile unchanged in meaning.
using System;

namespace JslWorks.SoundEngine.Core
{
    internal static class Compat
    {
        public static double Clamp(double v, double lo, double hi) => v < lo ? lo : v > hi ? hi : v;
        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
        public static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
        public static bool IsFinite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
        public static void Fill<T>(T[] a, T v) { for (int i = 0; i < a.Length; i++) a[i] = v; }
        public static void ThrowIfLessThan(int v, int min, string name) { if (v < min) throw new ArgumentOutOfRangeException(name); }
        public static void ThrowIfNegative(int v, string name) { if (v < 0) throw new ArgumentOutOfRangeException(name); }
    }
}

namespace System.Runtime.CompilerServices
{
    // lets C# 10 records compile on .NET Framework
    internal static class IsExternalInit { }
}
