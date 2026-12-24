<p align="center">
  <img src="docs/assets/banner.png" alt="Soft Color Calibrator, a free screen color calibrator for Windows: calibrate your monitor with a webcam or your phone. It sets the monitor itself over DDC/CI, no color profile needed" width="100%">
</p>

<p align="center">
  <a href="https://github.com/alexandrewillame/soft-color-calibrator/releases/latest"><img alt="Latest release" src="https://img.shields.io/github/v/release/alexandrewillame/soft-color-calibrator?label=download"></a>
  <a href="https://github.com/alexandrewillame/soft-color-calibrator/actions/workflows/windows.yml"><img alt="Build" src="https://github.com/alexandrewillame/soft-color-calibrator/actions/workflows/windows.yml/badge.svg"></a>
  <img alt="Windows 11" src="https://img.shields.io/badge/Windows-11-0078D4">
  <a href="LICENSE"><img alt="License: GPL-3.0" src="https://img.shields.io/badge/license-GPL--3.0-blue"></a>
</p>

# Soft Color Calibrator

**A free screen color calibrator for Windows that uses a camera you already own: your smartphone or a USB webcam.**
Soft Color Calibrator (SoftCal) calibrates your monitor and makes its white match another screen's. It measures the
screen, then **changes the monitor's own settings** (brightness, contrast, red, green and blue) over DDC/CI. The
correction is saved in the monitor settings directly: nothing runs at startup, and it stays when you plug the monitor
into another computer.

**[Download for Windows](https://github.com/alexandrewillame/soft-color-calibrator/releases/latest)** ·
[Report a problem](https://github.com/alexandrewillame/soft-color-calibrator/issues)

<table>
  <tr>
    <td width="50%"><img src="docs/assets/screens/result.png" alt="The Result step: Brightness kept at 90, Contrast 70 to 50, Red, Green and Blue 100/100/100 to 96/90/99, set on the monitor"><br><b>Result:</b> the settings SoftCal changed on the monitor, each with the reason.</td>
    <td width="50%"><img src="docs/assets/screens/report.png" alt="The full display report of a BenQ ZOWIE XL: its tone curve against gamma 2.2 and an earlier report, with findings on gamma, gray balance and dynamic contrast"><br><b>Full display report:</b> the monitor's measured tone curve against gamma 2.2.</td>
  </tr>
</table>

## Screen calibration, set in the monitor itself

<p align="center"><img src="docs/assets/screens/sets-the-monitor.png" alt="SoftCal, on the PC, writes over DDC/CI through the display cable to the monitor's own settings: Contrast 70 to 50, Red, Green and Blue 100 to 96, 90 and 99. No color profile to install, every app and game sees it, put back if a run stops" width="100%"></p>

SoftCal changes the monitor's **Brightness**, **Contrast** and **Red, Green, Blue** over DDC/CI, the control channel in
your display cable, as the monitor's buttons would. Each value is measured again after it is set, and everything
SoftCal changes is put back if a run stops, even after a crash.

## When to calibrate your screen

- **Two monitors that don't match.** Different models, or the same model from another batch: one looks bluer or
  yellower than the other. SoftCal sets the second monitor's red, green and blue until its white matches the first
  (or your laptop's screen, or any screen you trust).
- **A monitor that lost its settings.** A firmware update, a factory reset or someone playing with the menu wiped the
  values you had. SoftCal brings its white back in line with your other screen, and its contrast and brightness back
  to sound values. Save a **profile** once it is right, and next time it is one click.
- **A monitor whose colors drifted with age.** Backlights yellow and dim over the years; SoftCal matches it to a screen
  you trust again.
- **A new or second-hand monitor with odd defaults.** Contrast so high that whites clip, shadows crushed to black, a
  gamma preset far from 2.2, a dynamic contrast mode left on: SoftCal finds each and fixes what the monitor's settings
  can.
- **Dark scenes you can't see into** in games or films: SoftCal sets brightness so the darkest grays stay apart from
  black.

Matching the white needs a reference screen on the same PC. The brightness, contrast and gamma checks need only the
monitor itself.

## SoftCal vs a colorimeter

A hardware screen calibrator (Calibrite Display, Datacolor Spyder and the likes) is a colorimeter: it measures absolute
color and brightness. A camera cannot, so SoftCal compares instead.

| | Colorimeter | SoftCal |
|---|---|---|
| **White point** | ✅ Set to a standard (D65 / 6500 K) | 🟡 Copied from your reference screen: as accurate as that screen |
| **Gamma and tone curve** | ✅ Measured | ✅ Measured on the monitor alone, no reference screen needed |
| **Brightness in cd/m²** | ✅ Measured and set to a target (e.g. 120 cd/m²) | ❌ Not measured |
| **Color accuracy (ΔE)** | ✅ Measured on many colors | ❌ Not measured |
| **Color gamut** (sRGB, DCI-P3 coverage) | ✅ Measured | ❌ Not measured; the optional profile uses the primaries stored in the monitor |
| **Black level and contrast ratio** | ✅ Measured | 🟡 A lower bound only ("at least N:1"): the camera cannot see very dark blacks |
| **Uniformity across the screen** | ✅ With most software | ❌ Not measured: only the center is read |
| **HDR** | ✅ Recent models | ❌ SDR only |

What SoftCal does measure, it measures repeatably: on the development monitors, repeated runs found the same tone
curve to within a tenth of a step (of 255) and the same gamma to within 0.02.

**Use a colorimeter** when the color has to meet a standard on its own: a known white point and brightness, verified
color accuracy, a print or video workflow, a wide-gamut or HDR monitor.

## How it works

SoftCal locks the camera (exposure, white balance, focus, gain) so every reading is taken the same way, and builds every
measurement out of comparisons, so the camera's own colors and response never enter the result:

- **Tone curve.** A pattern of thin black and white lines gives exactly half the light of full white. The camera rests
  close to the screen and out of focus, so it sees the lines as an even patch. SoftCal alternates the lines with a
  plain gray and changes the gray until the camera sees no difference: that gray is the monitor's "half of white".
  Darker patterns give a quarter, an eighth, and so on, down into the shadows. The result is the monitor's real tone
  curve: its gamma, and how far the shadows stay apart from black.
- **White.** The same locked camera reads the reference screen's white, then the monitor's. The difference between
  them belongs to the screens, not to the camera.

### A run

Measuring takes about 2 to 3 minutes. SoftCal guides you through six steps:

1. **Before you start:** SoftCal shows what is on in Windows and disturbs a measurement, such as Night light, with a
   button to its settings, and what to check on the monitor and in the room.
2. **Your monitor:** choose the monitor and, in **Match its white to**, optionally the reference screen. Check its
   settings, read over DDC/CI or copied from its menu.
3. **Camera:** rest the camera, in its paper tube, flat against the screen. A live view shows when it is on the
   measuring area and straight. Keep the room light as it is until the end.
4. **Measure:** SoftCal goes through the settings one at a time, measuring after each change:
   - **Picture-dependent brightness:** checks that the monitor keeps a steady light whatever is on screen (dynamic
     contrast and ECO modes would skew every reading) and asks you to turn it off if not.
   - **Contrast:** lowered until the brightest steps of red, green and blue stay apart (no clipped whites), then raised
     back as far as that allows.
   - **Gamma preset** (if the monitor has them): each one is measured and the closest to gamma 2.2 is kept.
   - **Brightness:** set so the darkest steps stay apart from black (no crushed shadows). On a monitor where Brightness
     only dims the backlight, it is left as you like it, and a black boost (if the monitor has one) is raised instead.
   - **White** (with a reference screen): you move the camera to the reference screen, then back. SoftCal changes
     the monitor's red, green and blue until both whites read the same, within about 1 to 2.5 %, roughly one step of
     those settings.
5. **Result:** every setting before and after, with the reason, and what the settings could not fix (for example
   shadows that no setting lifts). The new values are already on the monitor.
6. **Finish:** turn Night light and the like back on. The new color settings stay.

The white ends up as correct as the reference: a laptop, or a monitor in its sRGB or 6500 K mode, makes a good one.
Without a reference, the result's color row says "Not measured".

## More tools

Under **Advanced** in the app's menu:

- **Full display report** (about 3 minutes): the tone curve against gamma 2.2, the effective gamma, gray balance
  (darker or lighter grays tinted), crushed blacks, clipped whites, Full or Limited RGB range, a lower bound on the
  contrast ratio, and a comparison with an earlier report.
- **Windows calibration file:** for what the monitor's settings cannot fix, such as a gamma of 2.4 or yellowish dark
  grays. SoftCal creates an ICC profile with graphics-card curves to gamma 2.2 (or sRGB) and neutral grays, lets you
  try it before installing, and checks it by measuring again. Unlike the monitor settings, this lives on the PC: a small
  startup loader keeps the curves in the graphics card (Windows resets them after sign-in, sleep and display changes).
  **Remove** takes it all out again. Optionally (experimental, off by default), Windows 11's hardware calibration
  applies the curves instead of the loader, where the graphics driver offers it.
- **Profiles:** save the monitor's settings for day, night or games and load them back onto the monitor with one
  button.
- **Demo mode** (Advanced › Demo mode): try the whole app without a camera, on a pretend monitor. Nothing is measured and none of your settings
  change; a red frame shows that it is on.

**Languages:** English, العربية, Deutsch, Español, Français, 日本語, 한국어, Português (Brasil), Русский, Türkçe and
简体中文. SoftCal starts in Windows' language; the list at the bottom of the menu changes it. SoftCal Camera follows the phone's language. Something reads
wrong? [Correct a translation or add a language](CONTRIBUTING.md#translations).

<details>
<summary><b>More screenshots</b></summary>
<br>
<table>
  <tr>
    <td width="50%"><img src="docs/assets/screens/measure.png" alt="The Measure step: SoftCal has set Contrast to 60, then 50, then 55 over DDC/CI, measuring after each"><br><b>Measure:</b> each value set on the monitor, then measured again.</td>
    <td width="50%"><img src="docs/assets/screens/white.png" alt="White matching: SoftCal sets Red, Green and Blue over DDC/CI, 93/87/99, then 98/91/100, then 96/90/99, reading the white after each"><br><b>White matching:</b> red, green and blue set until the white matches the reference.</td>
  </tr>
  <tr>
    <td><img src="docs/assets/screens/calibration.png" alt="The Windows calibration file: gamma 2.43 to 2.20, yellowish grays to neutral"><br><b>Windows calibration file:</b> the display with and without the curves.</td>
    <td><img src="docs/assets/screens/monitor.png" alt="A profile beside the monitor's settings, read over DDC/CI"><br><b>Your monitor:</b> its settings read over DDC/CI, kept in profiles.</td>
  </tr>
</table>
<p align="center"><img src="docs/assets/screens/phones.png" alt="SoftCal Camera on Android, showing its pairing code, and on an iPhone, placed on SoftCal's aiming grid" width="480"></p>
<sub>The report and the monitor page come from a real monitor; the other screens from SoftCal's demo mode. The phone
screens are drawn from SoftCal Camera's layout.</sub>
</details>

## Requirements

- **Windows 11** (22H2 or later), and a second screen while measuring (a laptop's own screen counts): SoftCal's window
  moves there while the camera covers the measured one. If you trust its colors, it can also be the reference.
- **A camera:**
  - a USB webcam that lets apps set its exposure (a Logitech C920e works well), or
  - an Android phone or tablet (Android 9 or later) running **SoftCal Camera**, on the same Wi-Fi as the PC. iPhone
    and iPad: coming soon.
- **A black paper tube** around the camera (step 3 gives the length) to keep the room's light off the measured spot,
  and something to hold the camera still against the screen, like a stack of books.
- **DDC/CI** on the monitor, so SoftCal can set its values itself: most external monitors have it, some need it turned
  on in their menu. Without it, SoftCal gives each value to set by hand.

## Install

1. Download `SoftColorCalibrator-<version>-win-x64.zip` from the
   [latest release](https://github.com/alexandrewillame/soft-color-calibrator/releases/latest) and extract it to a
   folder where it will stay (an installed calibration file starts SoftCal's loader from there).
2. Run `SoftColorCalibrator.exe`. If Windows says it protected your PC: **More info**, then **Run anyway** (the app
   is not signed with a paid certificate; its source is all here). Nothing else to install.
3. **To calibrate your screen with a phone:** install `SoftCalCamera-<version>.apk` from the same release on the phone (Google Play
   and the App Store are coming soon), open it, and in SoftCal choose **Phone** in the Camera step and type the code it
   shows. [More about the phone app](docs/phone-link.md).

## Privacy

No account, no telemetry. Measurements, reports and profiles stay on your PC; SoftCal Camera sends its measurements only
to SoftCal, on your local network. The Android app shows an ad banner (Google AdMob); the
Windows, iPhone and iPad apps have no ads. [Privacy policy](https://alexandrewillame.github.io/soft-color-calibrator/privacy.html).

## Build from source

With the [.NET 10 SDK](https://dotnet.microsoft.com/download) (pinned in `global.json`), no Visual Studio needed:

```bash
dotnet build SoftColorCalibrator.slnx
```

```bash
dotnet test
```

[CONTRIBUTING.md](CONTRIBUTING.md) covers the hardware tests, the phone apps and how the code is written.

## License

Copyright © 2026 Alexandre Willame. Soft Color Calibrator and SoftCal Camera are free software under the
[GNU General Public License v3](LICENSE): you may use, study, share and change them; versions you distribute must stay
under the same license, with their source. They come with no warranty.
