# 🌟 Windows 10/11 Modern Cursor & Cursor Studio

<p align="center">
  <strong>A complete Windows 10/11 cursor suite — 6 distinct design collections, 210+ multi-DPI animated cursor packs, and a native desktop app for instant 1-click switching.</strong>
</p>

<p align="center">
  <a href="https://github.com/sunqfuu/Windows-10-11-Modern-Cursor/releases"><img src="https://img.shields.io/badge/Release-v2.0.0-7C5CFF?style=for-the-badge" alt="Release v2.0.0"></a>
  <img src="https://img.shields.io/badge/Packs-210%2B-10B981?style=for-the-badge" alt="210+ Packs">
  <img src="https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078D4?style=for-the-badge" alt="Windows 10/11">
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-F59E0B?style=for-the-badge" alt="MIT License"></a>
</p>

![Modern Cursor Studio Demo](assets/ModernCursorStudio-Demo.gif)

---

## ✨ Highlights

- **🖥️ Modern Cursor Studio (Native .NET WPF Desktop App)**
  - **Instant 1-Click Apply** via Win32 `SPI_SETCURSORS` — no admin rights or restart required.
  - **Live 30 FPS Animated Preview** of all 17 Windows cursors + **Interactive Test Playground** to test real `.cur` / `.ani` files before applying.
  - **In-App Custom Color Studio** — generate custom gradient colors on the fly for **Bubbly**, **Neon Cyber**, and **Bubbly Pastel**.
  - **6 Languages** — Türkçe, English, Deutsch, Français, Español, 日本語 (live switch, zero restart).
  - **Favorites (★)**, **Random Picker (🎲)**, **Hotspot & DPI Inspector**, **Cursor Scale (32 / 48 / 64 px)**, and **1-Click Reset to Windows Default**.
- **🎨 6 Distinct Design Collections (210+ Packs)** — all multi-DPI (`32 / 48 / 64 / 96 px`), smooth animated `working.ani` & `busy.ani`, plus `Install.inf` in every folder.

---

## 🎨 Collections Overview

| Collection | Description | Packs |
|---|---|---:|
| **✨ Bubbly (Ref Edition)** | Rounded thick-outlined design · Light & Dark · Regular & Small · **18 animated spinner colors** (Purple, Fluent Blue, Amber, Emerald, Indigo, Coral Red, Squid Rose, Arctic Cyan, Candy, Sunset, Dark Purple, Sakura, Matcha Mint, Luxury Gold, Aurora, Cyber Neon, Deep Ocean, Silver Mono) | **72** |
| **🎨 Bubbly Pastel** | **8 full-body aesthetic pastel themes** with matching deep tinted outlines (Sakura Pink, Matcha Mint, Sky Cloud, Lavender Dream, Peach Cream, Lemon Butter, Nordic Frost, Mocha Latte) · Regular & Small | **16** |
| **⚡ Neon Cyber** | **8 glowing dark-core neon themes** with colored outer bloom (Cyber Cyan, Plasma Purple, Hyper Pink, Matrix Green, Solar Orange, Crimson Blade, Electric Gold, dual-hue Synthwave) · Regular & Small | **16** |
| **💎 Sharp Minimal** | Brand-new architectural vector geometry + 24-frame comet-ring animations · Light & Dark · Regular & Small · **8 accent colors** | **32** |
| **🫧 Glass Frosted** | Translucent frosted glass with specular rim · Light & Dark · Regular & Small · **8 jewel-tone spinners** | **32** |
| **🖥️ Modern Classic** | Original Windows 10/11 Modern Cursor series · Dark & Light · Regular & Small · 11 colors + alternative precision cursor | **42** |

---

## 🚀 Quick Start

### Option 1: Modern Cursor Studio (Recommended)
1. Download the latest **`ModernCursorStudio-v2.0.0-win-x64.zip`** from the [Releases](https://github.com/sunqfuu/Windows-10-11-Modern-Cursor/releases) page (or clone this repo).
2. Extract anywhere and run **`ModernCursorStudio.exe`** (or **`Launch Cursor Studio.bat`** when building from source).
3. Choose your collection, theme, size, and color — hover cards or open **Interactive Playground** to test live.
4. Click **✨ Apply to Windows** to switch instantly!

> Requires Windows 10/11 and [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).

### Option 2: Manual Installation (`.inf`)
1. Open any color folder under any `Windows Modern Cursor Project*` directory.
2. **Right-click** `Install.inf` → **Install**.
3. Open **Control Panel** → **Mouse** → **Pointers**, select the installed scheme, and click **Apply**.

---

## 🖼️ Previews

### Bubbly Pastel & Neon Cyber
<p>
  <img src="Windows%20Modern%20Cursor%20Project%20-%20Pastel/Preview%20-%20Pastel.png" width="49%" alt="Bubbly Pastel 8 full-body pastel cursor themes">
  <img src="Windows%20Modern%20Cursor%20Project%20-%20Neon/Preview%20-%20Neon.png" width="49%" alt="Neon Cyber 8 glowing neon cursor themes">
</p>

### Sharp Minimal — Light & Dark
<p>
  <img src="Windows%20Modern%20Cursor%20Project%20-%20Sharp/Preview%20-%20Sharp%20Light.png" width="49%" alt="Sharp Minimal Light cursors">
  <img src="Windows%20Modern%20Cursor%20Project%20-%20Sharp/Preview%20-%20Sharp%20Dark.png" width="49%" alt="Sharp Minimal Dark cursors">
</p>

### Glass Frosted — Light & Dark
<p>
  <img src="Windows%20Modern%20Cursor%20Project%20-%20Glass/Preview%20-%20Glass%20Light.png" width="49%" alt="Glass Frosted Light cursors">
  <img src="Windows%20Modern%20Cursor%20Project%20-%20Glass/Preview%20-%20Glass%20Dark.png" width="49%" alt="Glass Frosted Dark cursors">
</p>

### Bubbly (Ref Edition) — Light & Dark (18 Colors)
<p>
  <img src="Windows%20Modern%20Cursor%20Project%20-%20Bubbly/Preview%20-%20Bubbly%20Light.png" width="49%" alt="Modern Bubbly Light cursors and 18 spinner colors">
  <img src="Windows%20Modern%20Cursor%20Project%20-%20Bubbly/Preview%20-%20Bubbly%20Dark.png" width="49%" alt="Modern Bubbly Dark cursors and 18 spinner colors">
</p>

### Modern Classic — Dark & Light
<p>
  <img src="Windows%20Modern%20Cursor%20Project/Preview%20-%20Dark.png" width="49%" alt="Modern Classic Dark cursors">
  <img src="Windows%20Modern%20Cursor%20Project/Preview%20-%20Light.png" width="49%" alt="Modern Classic Light cursors">
</p>

---

## 🛠️ Building from Source

```powershell
# Build the entire solution
dotnet build src/ModernCursorStudio.sln -c Release

# Run the desktop studio
src\ModernCursorStudio\bin\Release\net10.0-windows\ModernCursorStudio.exe

# (Optional) Regenerate all procedural cursor packs & preview sheets
dotnet run --project src/CursorGeneratorCli/CursorGeneratorCli.csproj -c Release
```

## 📋 Changelog
See [CHANGELOG.md](CHANGELOG.md) for full release history.

## 🏆 Credits
Made with ❤️ by [@sunqfuu](https://github.com/sunqfuu)

## 📜 License
This project is licensed under the [MIT License](LICENSE).
