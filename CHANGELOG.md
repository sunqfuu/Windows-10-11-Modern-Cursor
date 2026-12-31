# Changelog

All notable changes to **Windows 10/11 Modern Cursor & Cursor Studio** will be documented in this file.

## [2.0.1] — Live Cursor Scaling Fix & Custom Pack Management

### Fixed
- **Windows Cursor Scale (32 / 48 / 64 px):** Fixed an issue where selecting 48px or 64px only applied the default 32px size. `WindowsCursorApplier` now synchronizes both `HKCU\Control Panel\Cursors\CursorBaseSize` and `HKCU\Software\Microsoft\Accessibility\CursorSize`, and invokes Win32 `SPI_SETCURSORSIZE (0x2029)` + `SPI_SETCURSORS (0x0057)` so cursor scaling applies live immediately and persists when applying new packs.

### Added
- **Delete Custom-Generated Cursor Packs:** Added inline `×` delete buttons on custom color swatches and a header **🗑 Delete** button when a custom pack is selected, with confirmation dialog, automatic favorites cleanup, built-in pack protection, and full 6-language localization.
- **Active Scale Indicator:** Highlighted the currently active Windows cursor scale button (`32` / `48` / `64 px`) in the sidebar.

## [2.0.0] — Major Studio & Multi-Style Expansion

### Added
- **Modern Cursor Studio (Native Windows 10/11 WPF Desktop App)**
  - One-click instant OS-wide cursor switching via Win32 `SPI_SETCURSORS` (no admin rights or reboot required).
  - Live 30 FPS animated preview of all 17 Windows cursors (`working.ani` & `busy.ani`).
  - **Interactive Test Playground** loading real `.cur` / `.ani` files via `LoadCursorFromFile` so you can test-drive cursors before applying.
  - **Hotspot & Multi-DPI Inspector** displaying live hotspot coordinates, crosshair overlay, frame counts, and DPI layers (`32 / 48 / 64 / 96 px`).
  - **In-App Custom Color Studio** to generate custom gradient packs on the fly for **Bubbly (Ref)**, **Neon Cyber**, and **Bubbly Pastel**.
  - **6-Language Live Localization**: Türkçe, English, Deutsch, Français, Español, 日本語 (instant switch, auto-detects Windows UI language).
  - **Favorites (★)**, **Random Picker (🎲)**, **Windows Cursor Scale (32 / 48 / 64 px)**, **One-Click Reset to Default**, and persistent user settings (`%LOCALAPPDATA%\ModernCursorStudio\settings.json`).
- **5 Brand-New Cursor Collections (168 New Packs + 42 Original = 210 Total Packs)**
  - **✨ Bubbly (Ref Edition)** — 72 packs (Light & Dark, Regular & Small, 18 animated spinner colors, all 17 Windows cursors).
  - **🎨 Bubbly Pastel** — 16 packs (8 full-body pastel themes with tinted outlines, Regular & Small).
  - **⚡ Neon Cyber** — 16 packs (8 dark-core glowing neon themes with colored outer bloom including dual-hue Synthwave, Regular & Small).
  - **💎 Sharp Minimal** — 32 packs (100% new architectural vector geometry + 24-frame comet-ring animations, Light & Dark, Regular & Small, 8 accents).
  - **🫧 Glass Frosted** — 32 packs (translucent frosted glass with specular rim, Light & Dark, Regular & Small, 8 jewel-tone spinners).
- **Procedural Cursor Generator (`CursorCore` + `CursorGeneratorCli`)**
  - Spec-compliant multi-DPI `.CUR` & `.ANI` binary codec with Lanczos-3 premultiplied-alpha resampling.
  - Auto-generates `Install.inf` and high-resolution preview sheets for every family.
- Added MIT `LICENSE` and `ModernCursorStudio.sln`.

## [1.0.2] — Original Release
- Initial **Windows 10/11 Modern Cursor** collection (42 packs: Dark & Light, Regular & Small, 11 spinner colors, alternative precision cursor, manual `Install.inf`).
