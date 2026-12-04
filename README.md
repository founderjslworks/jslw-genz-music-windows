# GEN-Z Music for Windows

**Offline music player for Windows 7, 8, 8.1, 10 and 11**, by **JSL WORKS PVT LTD**.
Designed & developed by Partho Ghosh · Made in India with ♥ · [www.jslworks.in](https://www.jslworks.in/)

The Windows edition of [GEN-Z Music for Android](https://github.com/founderjslworks/jslw-genz-music-player): the same 44 themes, fonts and animations, built natively with WPF.

![GEN-Z Music for Windows](docs/screenshots/hero.jpg)

![What's new in 1.7.0 – the JSLW Audio Engine on Windows](docs/screenshots/whats_new.jpg)

[![DOI](https://zenodo.org/badge/DOI/10.5281/zenodo.23683851.svg)](https://doi.org/10.5281/zenodo.23683851)

**Official Zenodo DOI:** [10.5281/zenodo.23683851](https://doi.org/10.5281/zenodo.23683851)  
**Developer:** Partho Ghosh  
**Organization:** JSL WORKS PVT LTD  
**ORCID:** [0009-0000-0061-2451](https://orcid.org/0009-0000-0061-2451)

**Project JSLW "GEN-Z" Music Player — Windows Edition v1.5.4** · by Partho Ghosh · © 2026 JSL WORKS PVT LTD

## Download

Get the latest **GEN-Z-Music-Setup-x.y.z.exe** from [Releases](../../releases) or from [www.jslworks.in/android-devlopment](https://www.jslworks.in/android-devlopment).

1. Run the Setup file.
2. If Windows shows *"Windows protected your PC"*, click **More info › Run anyway** (the app is not code-signed yet).
3. Accept the Terms and Conditions, choose *for me only* (no admin needed) or *all users*, and install.

GEN-Z Music then appears in the Start menu and in **Settings › Apps**, where it can be uninstalled.
A portable zip is also available; it runs from any folder without installing.

📘 **User guide:** [GEN-Z Music for Windows – The Complete User Guide (PDF)](docs/GEN-Z-Music-for-Windows-User-Guide.pdf)

## What's new in 1.7.0

- **JSLW Audio Engine** – the Sound page now runs the same engine as GEN-Z for Android (JSLW Audio Engine 0.5.0):
  - **JSLW Audio+**: **Detail Restore** (brings back the treble that YouTube, Opus and low-bitrate MP3 lose), **Dynamic Restore** (brings back the punch of squashed masters) and **level matching** (K-weighted, +1.5 dB, with a look-ahead limiter at −1 dBFS so nothing clips)
  - **SoundFit – tune to my ears**: a short hearing test per ear that gives your headphones a gentle correction for your ears, kept per device
  - Tuned like Android 1.9.24: clearer vocals, tighter bass, a wider and more open stage
- **Covers go into your songs** – covers found online are written into the music file itself by default (MP3, FLAC, Opus / Ogg, M4A), so your phone and every app see them
- **YouTube downloads** – the album and year saved in a song's YouTube description fill what its tags miss
- **A beautiful "Saved" card** – cover, title and a tick that draws itself
- **Glowing tools** – lyrics and the sleep timer glow in your theme colour while they're on
- **Playing on** strip – real battery gauges (charging bolt, time left on battery) and the format Windows plays at (e.g. 48 kHz · 32-bit float)
- **WhatsApp Audio is shown** – songs people send you on WhatsApp are now in your library; voice notes stay hidden (separate switch)
- **Library check** (Settings) – how many audio files were found, and how many are hidden and why

## What's new in 1.6.0

- **Sound** (was Equalizer): the GEN-Z Home Theater is now the **JSLW Sound Engine**, the same as on Android
  - New Night profile; Tune for Auto-detect, Headphones, Speakers or **Soundbar mode** (Auto-detect reads the Windows output device)
  - **Room presets**: Bedroom, Living room, Studio, Home theatre, Club, Concert hall, Stadium
  - **29 equalizer presets** sorted into Popular, Indian, Chill, Tone and Situations (Bollywood, Bhangra, Indian Classical, Sufi & Ghazal, Devotional, Lo-fi, Podcast, Gaming, Car, Small Speakers…)
  - Icon tiles and a compact Fine tuning card that folds to a one-line summary
  - **Playing on** strip (Sound page and Now Playing): the soundbar / Bluetooth device's name, its battery when Windows reports it, and your laptop's battery
- **Album Flow styles**: 3D carousel ring, card stack, wave, fan of cards, record crate and depth tunnel, plus classic. Each theme suggests one; switch with the Style button. The centre cover pops in and the playing album breathes with the music
- **Hidden folders**: call recordings and WhatsApp Audio stay out of the library; right-click a folder to hide it
- **Delete from PC…** moves songs to the Recycle Bin
- **Sidebar**: choose which entries it shows (Settings)
- **Themes**: share a theme as a .genzskin.zip (opens in GEN-Z for Android too), import themes shared from Android, mini previews on theme cards
- .opus and .ogg files are listed and play where Windows has the decoder (Windows 10 / 11 with the Web Media Extensions)

## System requirements

| | Minimum (older PCs) | Recommended |
|---|---|---|
| Windows | 7 SP1, 8 or 8.1 (32- or 64-bit) | 10 or 11 |
| .NET | Framework 4.8 (Setup links to it if missing) | built into Windows 10 (1903+) and 11 |
| Processor | 1 GHz, 1–2 cores | 2 GHz, 4 cores or more |
| Memory | 2 GB RAM | 4 GB or more |
| Graphics | any – software drawing works without a graphics card | DirectX 9 or later (WDDM) |
| Screen | 1024 × 768 | 1920 × 1080 or more · 4K and 120/144/240 Hz supported |
| Disk | about 15 MB | – |

On older PCs GEN-Z switches itself to **Light mode** (Settings & About › Performance & older PCs): no star field or scroll effects, simple fades, capped frame rate and lighter cover scaling. A **software-drawing safe mode** helps with old or faulty graphics drivers (or start once with `--safe`).

## Features

- **Library:** songs, albums, artists, genres, folders, favourites, recently played, most played, search
- **Album Flow:** the 3D album carousel from Android – tilted covers with reflections, mouse wheel / drag / arrow keys, a *slide to album* bar, flip a cover to see and play its songs. Hiding Now Playing brings it to the centre.
- **View options on every page:** songs as list, compact, with covers or details (sortable columns); albums, artists, genres and folders as large grid, small grid, list or details; themes as cards, small cards or list, with theme search
- **Playlists:** create, rename, delete, drag songs onto them, import/export M3U & M3U8
- **Up next:** play next, add to queue, drag to reorder, save as playlist, resume where you left off
- **Synced lyrics:** `.lrc` files, lyrics in the tags or (optional) online; click a line to jump there
- **Tag editor:** title, artist, album, album artist, genre, year, track, lyrics, high-quality cover
- **Sound:** GEN-Z Home Theater (Movie, Music, Game, Voice, Custom – surround width, room, dialogue, leveller) and a 10-band equalizer with 12 presets and automatic headroom
- **Optional online look-ups:** high-quality cover art, synced lyrics and track info (iTunes Search, MusicBrainz / Cover Art Archive, LRCLIB) – off by default
- **44 themes** shared with the Android app, each with its own fonts and progress bar
- **Android motion set** at your monitor's refresh rate (60–240 Hz): screen transitions, 13 list scroll animations, like celebrations (particle explosion, 3D heart frame, glitter heart), sidebar space effects, live volume sliders with particles
- **Mini player:** picture-in-picture, always on top, animated cover
- **Desktop integration:** media keys, taskbar buttons and progress, "Open with GEN-Z Music", drag & drop from Explorer
- **Sharp everywhere:** per-monitor DPI and automatic interface size, crisp on 4K
- **Formats:** MP3, FLAC (incl. 24-bit hi-res), WAV, AIFF, M4A/AAC, WMA
- **Privacy:** works offline, no ads, no tracking, no account

| | |
|---|---|
| ![Album Flow](docs/screenshots/album_flow.jpg) | ![Album Flow – songs](docs/screenshots/album_flow_tracks.jpg) |
| ![Equalizer and Home Theater](docs/screenshots/equalizer.jpg) | ![Themes](docs/screenshots/themes_cards.jpg) |
| ![Like celebration](docs/screenshots/like_explosion.jpg) | ![Settings](docs/screenshots/settings.jpg) |
| ![JSLW Audio+](docs/screenshots/audio_plus.jpg) | ![Saved card](docs/screenshots/saved_card.jpg) |
| ![Songs with covers](docs/screenshots/songs_covers.jpg) | ![SoundFit – tune to my ears](docs/screenshots/soundfit.jpg) |

## Keyboard

| Keys | Action |
|---|---|
| Space | Play / pause |
| Ctrl + → / ← | Next / previous |
| Ctrl + F | Search |
| Ctrl + L | Lyrics |
| Ctrl + I | Song info & tags |
| Ctrl + N | New playlist |
| Ctrl + P | Mini player |
| Delete | Remove from Up next / playlist |
| Alt + ← / mouse back button | Back |
| ← → Home End · Enter · Esc | Album Flow: browse · flip / play (Ctrl+Enter) · flip back |

## Building from source

Requires Windows with the .NET SDK (6 or later) and the .NET Framework 4.8 developer pack.

```
dotnet build GenZ.Desktop/GenZ.Desktop.csproj -c Release
```

The installer is built with [Inno Setup 6.7+](https://jrsoftware.org/isinfo.php): `ISCC /DAppVersion=1.5.4 installer\genz.iss` (output in `dist\`).

**GitHub Actions** (`.github/workflows/build.yml`): every push to `main` builds the app, starts it once as a smoke test, and packages the portable zip and the installer (*Actions* tab → latest run → *Artifacts*).
To publish a release, tag the version: `git tag v1.5.4 && git push --tags` – the installer and zip are attached to a new GitHub release.
`guide-shots.yml` (run manually) builds a demo library with invented songs and covers and captures every screen for the user guide.

### Project layout

| Folder | Contents |
|---|---|
| `GenZ.Desktop/` | WPF app (C#, .NET Framework 4.8) |
| `installer/` | Inno Setup script, Terms and Conditions (EULA), third-party notices, golden-horizon wizard art |
| `shared/` | Themes, fonts and licences shared with the Android app |
| `tools/` | Demo library generator for screenshots (invented songs, art and lyrics) |
| `docs/` | User guide (PDF) and screenshots |

[![DOI](https://zenodo.org/badge/DOI/10.5281/zenodo.23683851.svg)](https://doi.org/10.5281/zenodo.23683851)

## Licence

Proprietary – © 2026 JSL WORKS PVT LTD. All rights reserved. The source is published for viewing only; see [LICENSE](LICENSE).
Open-source components (CSCore – MS-PL, TagLib# – LGPL-2.1, Newtonsoft.Json – MIT, Google Fonts – OFL 1.1, XuiMod animations – Apache 2.0) are listed in `installer/THIRD-PARTY.txt` and in the app under Settings & About › Licences.
