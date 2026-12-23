# Measuring with a phone: SoftCal Camera

**SoftCal Camera** lets SoftCal measure with a phone's or tablet's camera instead of a USB webcam. The phone locks its
camera when SoftCal asks and sends what the camera reads to the PC over your Wi-Fi. Everything else happens on the PC,
exactly as with a webcam.

## Using it

1. **Install SoftCal Camera.**
   - **Android:** install `SoftCalCamera-<version>.apk` from the
     [latest release](https://github.com/alexandrewillame/soft-color-calibrator/releases/latest) (allow installing apps
     from that source when Android asks). Google Play: coming soon.
   - **iPhone and iPad:** App Store coming soon (TestFlight on invitation until then).
2. **Open it** on the phone, on the same Wi-Fi as the PC, and allow the camera (and on iOS, the local network). It
   shows a 6-digit code. SoftCal not on the PC yet? On Android, **Email me the link** prepares an email with the
   download link: send it to yourself and open it on the PC. **Share…** sends the same link another way.
3. **In SoftCal, step 3:** choose **Phone**, pick the phone from the list, type the code, click **Connect**.
4. **Place the phone:** tape a short black paper tube around the main back camera (step 3 gives the length for your
   phone, 3–5 cm), rest it flat against the screen and prop the phone up so the camera looks straight at the screen.
5. **Keep SoftCal Camera open and in front** until the end, and keep the room light as it is. Phones lend the camera
   only to the app on screen; on iOS, leaving the app ends the link (reconnect with the new code).

### What a phone needs

- **Android 9 or later**, with a back camera that lets apps set its exposure (Camera2 `MANUAL_SENSOR`; most phones from
  the last several years). SoftCal says so when a phone lacks it.
- **Or iOS / iPadOS 16 or later** (iPhone 8 or later).

### When it does not connect

- **Phone not listed:** type the address the phone shows instead. If that fails too, the network keeps devices apart
  (guest Wi-Fi, "AP isolation"): use another network or the phone's hotspot. On iOS, check Settings › Privacy &
  Security › Local Network.
- **"Wrong code":** type the code shown now; after 5 wrong tries the phone picks a new one.
- **"Sees the screen's finest lines sharply":** the phone is too far from the screen. Shorten the tube to the length
  SoftCal gives and measure again.
- **"The phone's camera stopped":** another app took the camera, or SoftCal Camera left the screen. Bring it back to
  the front.

## How the camera is locked

While measuring, the phone sets its camera by hand, so every reading is taken the same way:

- **Exposure** set by SoftCal (automatic exposure off), lowest ISO.
- **White balance** fixed at daylight (D65).
- **Focus** at the farthest, so the screen a few centimetres away is blurred. SoftCal checks the blur in the picture
  before measuring and tries other focus settings if needed, since some phones (a Galaxy S23 Ultra) report a focus
  they do not reach.
- **Processing off** where the phone allows it: sharpening, noise reduction, stabilization, HDR.
- **Raw sensor data** when the camera offers it (Camera2 `RAW` capability, most recent Android phones): SoftCal then
  reads the sensor's values before any of the phone's processing. Otherwise it reads the processed picture, whose tone
  curve may follow the scene on some phones. iPhones and iPads always use the processed picture: iOS gives no raw
  frames while the camera streams.

The lock report in SoftCal's log shows what each control was asked for and what the camera reports. When the link drops
or the measurement ends, the phone puts its camera back in automatic.

**Will my phone work?** Android with `MANUAL_SENSOR` and `RAW` gives the most reliable readings. Without `RAW`, or on
iOS, it still measures, through the phone's own tone curve; SoftCal only compares readings with each other, so this
mostly matters on phones whose curve changes with what the camera sees.

## Building the phone app

The Android app shows an ad banner (Google AdMob). Debug builds, and any build with
`-p:SoftCalTestAds=true`, use Google's test ads: never test with the real ones, AdMob suspends accounts for it.

**Android** (`src/SoftCal.Phone`, .NET for Android): needs `dotnet workload install android`, Microsoft's OpenJDK 17 in
`%USERPROFILE%\Android\openjdk` and the Android SDK (platform 36) in `%USERPROFILE%\Android\Sdk` (other paths:
`-p:JavaSdkDirectory=…` and `-p:AndroidSdkDirectory=…`). Then run `build.bat android`: it leaves
`SoftCalCamera-<version>.apk` (to install) and `SoftCalCamera-<version>.aab` (for Google Play) in `dist`. The signing key is made on the first
build and kept in `%USERPROFILE%\Android`: **back it up**, or later builds will not install over the current one.

**iOS** (`src/SoftCal.Phone.iOS`, .NET for iOS) builds only on a Mac: `bash build-ios.sh check` (simulator build),
`ipa` (signed app) or `upload` (to App Store Connect). Without a Mac, `.github/workflows/ios.yml` does the same on
GitHub's Macs; its comments list the secrets it needs.

Both apps share the protocol code (`src/SoftCal.Remote`) and the translations (`src/SoftCal.Languages`) with the PC, and take their version from `Directory.Build.props`.
