# Contributing

Thanks for helping. Problem reports are the most useful contribution: open an
[issue](https://github.com/alexandrewillame/soft-color-calibrator/issues) with the run's log (the issue form says
where it is). For a larger change, open an issue first so we can agree on the approach.

## Build and run

You need Windows 11 and the [.NET 10 SDK](https://dotnet.microsoft.com/download) (the version is pinned in
`global.json`). No Visual Studio needed.

```bash
dotnet build SoftColorCalibrator.slnx
```

```bash
dotnet test
```

`build.bat` builds the apps into `dist` (`build.bat windows`: the Windows app only); `run.bat` starts the Windows one. **Advanced › Simulator** runs everything with a
pretend monitor and camera: nothing on the PC changes, and no camera is needed.

Tests that use real hardware skip themselves unless asked for:

| Variable | Runs |
|---|---|
| `SOFTCAL_HARDWARE=1` | Reading the displays and the webcam |
| `SOFTCAL_HARDWARE_WRITE=1` (with the one above) | Changing graphics card curves and camera controls, always put back |
| `SOFTCAL_NETWORK=1` | The phone link over the local network |

Only those: `dotnet test -- --filter-trait "Category=Hardware"`.

The phone apps are not in the solution: `build.bat android` builds the Android one, `build-ios.sh` (on a Mac, or GitHub's Macs through
`.github/workflows/ios.yml`) for iPhone and iPad. [docs/phone-link.md](docs/phone-link.md) explains both.

`tools/SoftCal.FeasibilityHarness` is a command-line tool for testing the camera, displays and safety journal by hand:
`dotnet run --project tools/SoftCal.FeasibilityHarness` lists its commands.

## How the code is written

- **Warnings are errors**, with .NET's analyzers on (`Directory.Build.props`, `.editorconfig`). Measurement data never
  depends on the user's culture: format and parse with the invariant culture.
- **Everything SoftCal changes is put back.** A change to the system (graphics card curves, monitor values over
  DDC/CI, camera controls, HDR) goes through the safety journal, so the guardian process restores it even after a
  crash. Look at how `AppSafety` and the existing restorers do it.
- **On-screen text is short.** A label says what is true in every state; explanations go in a tooltip or an (i) icon;
  a button sits next to what it acts on.
- **Comments say why**, in plain sentences.
- Tests use xUnit v3 and AwesomeAssertions; the simulator (`SoftCal.Instruments.Simulated`) stands in for a display
  and a camera.

## Translations

The PC and phone apps share one file per language: `src/SoftCal.Languages/Languages/<code>.json`, with the English text
on the left and its translation on the right.

- **To correct one**, change the text on the right. Keep the places (`{0}`, `{1}`): SoftCal puts values there, and they
  can move within the sentence. Corrections from native speakers are very welcome.
- **To add a language**, copy a file, translate it, and add the language to the list in `src/SoftCal.Languages/Texts.cs`
  and to the phone apps: `Resources/values-<code>/language.xml` and `Resources/xml/languages.xml` (Android),
  `Info.plist` (iOS).
- **New text in the code** is written in English and shown with `Tr("…")`, or `TrFormat("… {0}", value)`; text in XAML is
  translated by itself. `dotnet test` lists every text that lacks a translation.

The measurement log and saved reports stay in English, so that a problem report can be read by everyone.

## Project page and privacy policy

GitHub Pages publishes `docs/`: the project page (`index.html`, whose pictures the README shows too) and the phone
apps' privacy policy (`privacy.html`), which Google Play and the App Store require at a public address.

## License

By contributing, you agree that your contribution is released under the project's
[GNU General Public License v3](LICENSE).
