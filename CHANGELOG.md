# Changelog

What changes in each version of Soft Color Calibrator (Windows) and SoftCal Camera (Android, iPhone and iPad). All the
apps share one version number. The newest version comes first.

## Unreleased

### Soft Color Calibrator (Windows 11)

- **Before you start**, a new first step: SoftCal shows what is on in Windows and disturbs a measurement (Night light,
  color filters, the NVIDIA overlay…), with a button to its settings. **Finish**, a new last step, helps you turn it back on.
- The window opens maximized.
- Clearer steps: each page says what to do next, and profiles are optional. When the monitor and the profile differ,
  **Next** asks which settings to start from.
- **Next** is grayed out while something is missing; its tooltip says what.
- The simulator is now called **Demo mode**. It shows a red frame and says that nothing is measured or changed, and no
  longer gets stuck on **Your monitor**.
- OLED screens: choose **OLED** as the panel type, and SoftCal keeps the light of the whole screen the same during the
  measurement, so that the screen's automatic dimming does not disturb it.
- Windows calibration file: Windows 11's hardware calibration, optional and experimental. Windows then applies the
  curves itself, without SoftCal's loader, where the graphics driver offers it.
- Laptop screens without a name show as "Built-in display".
- When SoftCal's folder cannot be written, the details of a crash are saved elsewhere, and the message says where.
- SoftCal now speaks Arabic, French, German, Japanese, Korean, Brazilian Portuguese, Russian, Simplified Chinese, Spanish
  and Turkish besides English. It starts in Windows' language; the list at the bottom of the menu changes it. The measurement log and saved reports
  stay in English.

### SoftCal Camera (Android, iPhone and iPad)

- The same languages, following the phone's. On Android 13 and later, the phone's settings can also give the app its
  own language.
- **Android:** an ad banner (Google AdMob) at the bottom of the screen. The
  [privacy policy](https://alexandrewillame.github.io/soft-color-calibrator/privacy.html) says what it collects.

## 0.1.2

### Soft Color Calibrator (Windows 11)

- A measurement no longer stops with "GetDeviceGammaRamp failed" when the graphics driver does not give the display's
  calibration curves, for example while a TV comes back from HDR. SoftCal waits for them up to 15 seconds, then
  measures without them and says so
  ([issue 3](https://github.com/alexandrewillame/soft-color-calibrator/issues/3)).
- After a crash, everything is put back even when another program (an antivirus, a second SoftCal) briefly holds one of
  SoftCal's recovery files open. Before, one such file could stop the remaining settings from being restored.
- SoftCal waits longer (10 seconds instead of 3) for Windows to switch HDR or Auto Color Management off and back on.

### SoftCal Camera (Android)

- **Email me the link** and **Share…** send the Windows app's download link to your PC. They show until a PC has
  connected once.
- The page scrolls when it is taller than the screen (small phones, large text).

## 0.1.1

### Soft Color Calibrator (Windows 11)

- **Test** in step 1 checks that SoftCal can change the monitor's settings over DDC/CI: the brightness changes for
  2 seconds and goes back, then SoftCal asks whether you saw it, and says what to do if not.
- Simulator: its demo monitor answers over DDC/CI like a real one, so **Let SoftCal change the monitor's settings**
  can be tried without hardware: SoftCal sets the demo monitor's Brightness, Contrast and Red, Green, Blue itself.

### SoftCal Camera (Android)

- New app ID, `com.softcal.app`, the one it has on Google Play. Android sees it as a different app from 0.1.0:
  uninstall SoftCal Camera 0.1.0 first.

## 0.1.0: first public preview

### Soft Color Calibrator (Windows 11)

- Four guided steps: your monitor, camera, measure (about 2 to 3 minutes), result.
- Monitor settings advice: brightness, contrast and RGB gains for the monitor's own menu, one change at a time, each
  judged by a new measurement; set over DDC/CI when the monitor allows it.
- White matching to another screen on the same PC.
- Full display report: tone curve and gamma, gray balance, black crush, white clipping, contrast, Full/Limited range,
  before/after comparisons (HTML and JSON).
- Windows calibration file: an ICC v2.4 profile with `vcgt` curves; create, try, install, check, verify and remove,
  with SoftCal's own loader keeping the curves in place.
- Profiles per monitor, each with its own settings and calibration.
- Measuring with a USB webcam (Media Foundation, locked and restored) or with a phone or tablet running SoftCal Camera
  (Android, iPhone, iPad).
- Safety: every change (graphics card curves, camera controls, DDC/CI values, HDR/ACM) is journaled and put back,
  by a guardian process if the app crashes.

### SoftCal Camera (Android 9 or later)

- Lends the phone's camera to Soft Color Calibrator over the local Wi-Fi network: found automatically, paired with a
  6-digit code.
- Measures from the camera's raw sensor data when the phone offers it; locks exposure, ISO, white balance, focus and
  processing while measuring, then puts the camera back to automatic.
- Shows what it sends to the PC and how often; the camera runs only while SoftCal needs it.

### SoftCal Camera (iPhone and iPad, iOS 16 or later)

- The same app for iPhone and iPad: lends the device's back camera to Soft Color Calibrator over the local Wi-Fi
  network, found automatically, paired with a 6-digit code.
- Locks exposure, ISO, white balance (gains for D65), focus and video HDR while measuring, with one tone curve for the
  whole picture, then puts the camera back to automatic. iOS offers no raw frames to stream, so it measures the
  processed picture.
- Shows what it sends to the PC and how often; the camera runs only while SoftCal needs it.
