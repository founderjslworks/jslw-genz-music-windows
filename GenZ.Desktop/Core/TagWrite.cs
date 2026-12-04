/*
 * Copyright (c) 2026 JSL WORKS PVT LTD. All rights reserved.
 * Product of JSL WORKS PVT LTD — www.jslworks.in
 * Proprietary and Confidential. Unauthorized copying or distribution is strictly prohibited.
 */
using System;
using System.IO;

namespace GenZ.Core
{
    /// <summary>Writes covers found online into the music file itself (MP3, FLAC, Opus / Ogg, M4A …), so every app sees them.</summary>
    public static class TagWrite
    {
        /// <summary>Embeds <paramref name="jpgFile"/> as the front cover when the song has none (or only a small one). Other tags are kept.</summary>
        public static bool EmbedCover(Song s, string jpgFile, bool replaceSmall)
        {
            if (s == null || !File.Exists(jpgFile)) return false;
            int w = Covers.EmbeddedWidth(s);
            if (w > 0 && !(replaceSmall && w < 600)) return false;
            bool ok = false;
            try
            {
                var data = File.ReadAllBytes(jpgFile);
                Player.WithFileReleased(s.Path, () =>
                {
                    using (var f = TagLib.File.Create(s.Path))
                    {
                        f.Tag.Pictures = new TagLib.IPicture[]
                        {
                            new TagLib.Picture(new TagLib.ByteVector(data)) { Type = TagLib.PictureType.FrontCover, MimeType = "image/jpeg", Description = "Cover" }
                        };
                        f.Save();
                    }
                });
                try { s.Modified = File.GetLastWriteTimeUtc(s.Path).Ticks; } catch { }
                Covers.Forget(s);
                ok = true;
            }
            catch { }
            return ok;
        }
    }
}
