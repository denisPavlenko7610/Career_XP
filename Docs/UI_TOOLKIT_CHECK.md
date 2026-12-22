# UI Toolkit check (A01.07)

Probe screen: `Assets/_Project/Scenes/UiProbe.unity`, UXML `UI/Screens/UiProbe.uxml`, USS `UI/Screens/UiProbe.uss` and
`UI/Theme/Tokens.uss`, code `Presentation/Screens/UiProbeView.cs` (logic) and `UiProbeScreen.cs` (MonoBehaviour).
Text comes from `Localization/UIStrings.csv` through `CsvLocalizationProvider` and `RD.Localization`. The screen holds a
title, a Cyrillic sample, a press counter, the last pointer type, the panel size, two buttons (counter and language cycle)
and a 100-row `ListView`.

## Status

| Platform | Build | Result |
|----------|-------|--------|
| Editor (Play mode) | n/a | Layout, Noto font, Ukrainian and Russian text, button presses and language cycle verified; 501 EditMode and PlayMode tests pass |
| Windows standalone | `Builds/UiProbe-Windows` built, 134 MB | Starts and stays running; the player log has no exception. Pointer and scroll were not exercised by hand |
| Web | `Builds/Web` (Brotli; provenance: 2026-12-16, Unity 7000.0.0b1, Pipeline 1.1.0); `Builds/Verification/IssueAudit-20261217/WebGL-Addressables-Verified` | Mouse click and wheel were verified on the earlier build; the new build contains the WebGL GameData bundle. Touch not exercised |
| Android | `Builds/Verification/IssueAudit-20261217/Android-UiProbe-Restored.apk` (53,689,869 bytes) | Project `BuildCommand` succeeded; Unity’s bundled ADB 37.0.1 runs, but no device is attached and no emulator executable is installed; touch and scrolling remain untested |

A01.07 stays open until Windows pointer/scroll, Android touch/scroll and Web touch are checked on real test builds.

Workspace check on 2026-12-18: Unity CLI 1.4.0 is current, `unity status` returned `STATUS_NO_INSTANCES`, and
PowerShell could not resolve `adb` on `PATH`. No new build or interactive input check was performed; the existing build
results above remain the latest recorded evidence, and A01.07 remains open.

Workspace check on 2026-12-22: the Career_XP Editor (Unity 7000.0.0b2, Pipeline 1.2.0) is running in Edit mode and
reachable through Unity Pipeline. The Windows executable and Web index currently on disk are dated 2026-12-16; Web
provenance records Unity 7000.0.0b1 and Pipeline 1.1.0. `adb` is not on `PATH`, and neither `ANDROID_HOME` nor
`ANDROID_SDK_ROOT` is set; however, Unity’s bundled Android SDK contains ADB 37.0.1. Its `devices -l` query returned
no attached devices, and that SDK has no emulator executable. The focused Editor PlayMode run of `UiProbeSceneTests`
passed 10/10 tests; Console ground truth reported zero errors and no compilation failure. No fresh test build or
real-build interaction check was performed in this workspace session; Windows pointer/scroll, Web touch, and Android
touch/scroll remain pending, and A01.07 stays open.

## Web findings

- **Server.** The Web build is Brotli compressed: the host must send `Content-Encoding: br` for `.br` files and the
  right MIME types (`application/wasm`, `application/javascript`). A plain static server fails to start the player.
- **Addressables.** A generic Pipeline `build run` bypasses the project's `BuildCommand`, so it can leave `GameData`
  bundles built for `StandaloneWindows64` and cause a Web player 404. Run `Tools/Invoke-Check.ps1` with
  `-Task Build -Target WebGL`; it invokes `BuildCommand`, which validates GameData and builds Addressables for the
  active target before the player. The probe screen does not load GameData.
- **Panel size.** The panel reports 1600 x 999 inside a canvas about 750 px wide: the DPI fallback makes the physical
  size scaling differ from the Editor. Same open scaling decision as in the panel scale finding above.
- **Wheel.** Five wheel ticks move the list by about two rows; tune the scroll step with the list tokens.
- **Burst.** The WebGL build writes `Data/Plugins/lib_burst_generated.*` in the project root; it is ignored in Git.

## Findings

- **Panel scale.** `PanelSettings` uses `ConstantPhysicalSize`, reference DPI 160, fallback DPI 160. The Editor reports
  its real DPI (110 here), so the same USS pixels render about 30% smaller there than on a 160 DPI device. Decide the
  scaling policy (physical size or screen-size scaling) with the visual tokens (UI-A01.05) before real screens.
- **Fonts.** Dynamic `FontAsset` files built from Noto Sans render all Ukrainian and Russian letters. `-unity-font-definition`
  must be written as a literal `url(...)` in each rule: a `var()` holding the `url` resolved to no font.
- **Layout.** The UXML root is the full-size flex column. The `PanelSettings` clear color is set because the Game view
  shows nothing behind the panel otherwise. The safe area is applied as padding from `Screen.safeArea`; it is untested on
  a device with a notch.
- **Input.** `PointerDownEvent.pointerType` reports `mouse`, `touch` or `pen` and is shown on the screen. Buttons take
  navigation submit events, so keyboard and gamepad activation work with the same handler.
- **Dependency injection.** The active composition root uses `RD.DependencyInjection` lifetime scopes; there is no
  project requirement for the former script-modifier workaround.
- **Localization.** The language persists across scene loads because the service lives in the application scope. Tests
  reset it to English before each run.
- **Unity Editor.** An unfocused Editor does not tick Play mode. `unity command editor set_auto_tick` fixes that for
  automated checks, and the first Windows player build took about 15 minutes.
- **Player.** The log shows `Curl error 6` for `config.uca.cloud.unity3d.com` and `cdp.cloud.unity3d.com` when offline.
  This is the Unity Analytics and Cloud Diagnostics init, not project code; review it before release.
- **Android plugin.** The missing Google Mobile Ads v11.7.0 Android plugin files were restored from the official UPM
  archive; its SHA-256 matched the published release hash, and the project Android build completed successfully.
