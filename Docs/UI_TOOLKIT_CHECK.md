# UI Toolkit check (A01.07)

Probe screen: `Assets/_Project/Scenes/UiProbe.unity`, UXML `UI/Screens/UiProbe.uxml`, USS `UI/Screens/UiProbe.uss` and
`UI/Theme/Tokens.uss`, code `Presentation/Screens/UiProbeView.cs` (logic) and `UiProbeScreen.cs` (MonoBehaviour).
Text comes from `Localization/UIStrings.csv` through `CsvLocalizationProvider` and `RD.Localization`. The screen holds a
title, a Cyrillic sample, a press counter, the last pointer type, the panel size, two buttons (counter and language cycle)
and a 100-row `ListView`.

## Status

| Platform | Build | Result |
|----------|-------|--------|
| Editor (Play mode) | n/a | Layout, Noto font, Ukrainian and Russian text, button presses and language cycle verified; 6 PlayMode and 89 EditMode tests pass |
| Windows standalone | `Builds/UiProbe-Windows` built, 134 MB | Starts and stays running; the player log has no exception. Pointer and scroll were not exercised by hand |
| Web | not built | Pending: needs a WebGL platform switch of the open Editor and a browser check |
| Android | not built | Pending: needs an Android build and a real touch device |

A01.07 stays open until Web and Android builds are checked with mouse, touch and scrolling.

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
- **VContainer.** `VContainerSettings.DisableScriptModifier` must stay on: the modifier rewrites `LifetimeScope`
  subclasses into empty stubs on import.
- **Localization.** The language persists across scene loads because the service lives in the application scope. Tests
  reset it to English before each run.
- **Unity Editor.** An unfocused Editor does not tick Play mode. `unity command editor set_auto_tick` fixes that for
  automated checks, and the first Windows player build took about 15 minutes.
- **Player.** The log shows `Curl error 6` for `config.uca.cloud.unity3d.com` and `cdp.cloud.unity3d.com` when offline.
  This is the Unity Analytics and Cloud Diagnostics init, not project code; review it before release.
- **Editor console.** `AssetDatabase.Refresh` printed one API Updater error for the `GoogleMobileAds` DLLs
  (`The path is empty`). It is not caused by this task.
