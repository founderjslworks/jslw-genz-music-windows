/*
 * Copyright (c) 2026 JSL WORKS PVT LTD. All rights reserved.
 * Product of JSL WORKS PVT LTD — www.jslworks.in
 * Proprietary and Confidential. Unauthorized copying or distribution is strictly prohibited.
 */
using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace GenZ.Core
{
    /// <summary>
    /// Songs saved from YouTube / YouTube Music keep the video description ("Provided to YouTube by …") in their
    /// comment: it holds title · artist, the album and the release date. Same parser as GEN-Z for Android.
    /// </summary>
    public static class YtDescription
    {
        public class Info { public string Title, Artist, Album, Label; public int Year; }

        public static Info Parse(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || text.IndexOf("Provided to YouTube by", StringComparison.OrdinalIgnoreCase) < 0) return null;
            var blocks = Regex.Split(text.Replace("\r", ""), @"\n\s*\n").Select(b => b.Trim()).Where(b => b.Length > 0).ToList();
            int first = blocks.FindIndex(b => b.StartsWith("Provided to YouTube by", StringComparison.OrdinalIgnoreCase));
            if (first < 0) return null;
            var info = new Info();
            int by = blocks[first].IndexOf(" by", StringComparison.OrdinalIgnoreCase);
            if (by >= 0) info.Label = blocks[first].Substring(by + 3).Trim();
            if (first + 1 < blocks.Count)
            {
                var parts = blocks[first + 1].Split(new[] { " · " }, StringSplitOptions.None).Select(p => p.Trim()).Where(p => p.Length > 0).ToList();
                if (parts.Count > 0) info.Title = parts[0];
                if (parts.Count > 1) info.Artist = string.Join(", ", parts.Skip(1));
            }
            if (first + 2 < blocks.Count)
            {
                var b = blocks[first + 2];
                if (!b.StartsWith("℗") && !b.StartsWith("©") && !b.StartsWith("Released on", StringComparison.OrdinalIgnoreCase) && !b.Contains("\n")) info.Album = b;
            }
            var m = Regex.Match(text, @"Released on:\s*(\d{4})");
            if (!m.Success) m = Regex.Match(text, @"[℗©]\s*(\d{4})");
            if (m.Success) info.Year = int.Parse(m.Groups[1].Value);
            return info.Title == null && info.Album == null ? null : info;
        }

        /// <summary>The description text of a file, if it has one (Opus / Ogg / FLAC comments, MP3 / M4A comment).</summary>
        public static string Of(TagLib.File f)
        {
            try
            {
                if (f.GetTag(TagLib.TagTypes.Xiph, false) is TagLib.Ogg.XiphComment x)
                    foreach (var k in new[] { "DESCRIPTION", "COMMENT", "SYNOPSIS", "PURL" })
                    {
                        var v = x.GetFirstField(k);
                        if (!string.IsNullOrWhiteSpace(v) && v.IndexOf("Provided to YouTube", StringComparison.OrdinalIgnoreCase) >= 0) return v;
                    }
            }
            catch { }
            return f.Tag?.Comment;
        }
    }
}
