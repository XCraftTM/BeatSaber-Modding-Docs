# Docs Showcase — Beat Saber 1.40.8 PC BSML Example & Screenshot Tool

A clean, minimal Beat Saber **1.40.8 PC** mod built with **BSIPA 4**, **SiraUtil 3**, and **BSML 1.12+** that serves both as:

1. A complete, runnable open-source reference mod demonstrating SiraUtil Zenject wiring, `HMUI.FlowCoordinator`, `BSMLAutomaticViewController`, `<tab-select>`, all core BSML setting widgets, `<modal>`, `<scroll-view>`, `FloatingScreen`, and a Gameplay Setup → Mods tab (`ComboMilestone`).
2. A built-in **1080p PNG screenshot capture tool** (`F9` / `F10`) for capturing clean documentation visuals inside Beat Saber (ideal with desktop `fpfc` mode).

## Features

- **Main Menu → Docs Showcase** (`DocsShowcaseFlowCoordinator` + `DocsShowcaseViewController`):
  - **Tab 1 — `Controls Gallery`**: Dark glass panel showcasing `<toggle-setting>`, `<slider-setting>`, `<increment-setting>`, `<dropdown-list-setting>`, `<string-setting>`, `<color-setting>`, `<primary-button>`, `<button>`, and a **Show Modal** button opening a `<modal click-off-closes="true">`.
  - **Tab 2 — `Layout Before/After`**: Side-by-side comparison of broken BSML layout pitfalls (`child-expand-height="true"`, ghost voids, unmasked overflow, cramped buttons) vs. fixed layout (`child-expand-height="false"`, bounded `<scroll-view>`, compact centered buttons).
  - **Tab 3 — `Floating HUD`**: Live controls to spawn/hide a real `FloatingScreen.CreateFloatingScreen(new Vector2(68, 22), createHandle: true, ...)` positioned to the upper-right of the center panel, with grab-handle and flat (`Radius 0`) vs. curved (`Radius 140`) toggles.
- **Solo → Gameplay Setup → Mods → `ComboMilestone`**:
  - Matches the [Your First Mod Walkthrough](../../src/content/docs/getting-started/first-mod-walkthrough.mdx) with `Enabled`, `Milestone Interval` (`25`), and `Show Milestone Banner`.
- **Screenshot Capture Toolbar & Hotkeys**:
  - **Capture Shot (`F9`)**: Works from *any* menu screen!
    - Inside **Docs Showcase**: hides the bottom capture toolbar for 1 frame and saves `capture-yyyyMMdd-HHmmss.png`.
    - Inside **Solo → Gameplay Setup → Mods → ComboMilestone**: saves `04-gameplay-setup-tab.png`.
    - Anywhere else in Main Menu: saves `shot-yyyyMMdd-HHmmss.png`.
  - **Auto-Capture All (`F10`)**: Inside **Docs Showcase**, automatically hides the capture toolbar, cycles through all 3 tabs (spawning the FloatingScreen HUD on Tab 3), and saves:
    - `01-bsml-controls.png`
    - `02-bsml-layouts.png`
    - `03-floating-hud.png`
  - All PNGs are written to:
    ```text
    <BeatSaberDir>/UserData/DocsShowcase/screenshots/
    ```

## Prerequisites

- **Beat Saber 1.40.8 (PC)** with:
  - `BSIPA` (`^4.3.5`)
  - `SiraUtil` (`^3.1.14`)
  - `BeatSaberMarkupLanguage` (`^1.12.0`)
- **.NET 8+ SDK** (targets `net472` via `Microsoft.NETFramework.ReferenceAssemblies`, so it builds cleanly on Windows, Linux, and macOS).

## Building

Set `BeatSaberDir` via one of the following:

1. **Command-line MSBuild property:**
   ```bash
   dotnet build -c Release -p:BeatSaberDir="C:\Program Files (x86)\Steam\steamapps\common\Beat Saber"
   ```
   Add `-p:CopyToPlugins=true` to automatically copy `DocsShowcase.dll` and `DocsShowcase.pdb` to `<BeatSaberDir>/Plugins/`.

2. **Environment variable (`BEATSABER_DIR`):**
   ```bash
   export BEATSABER_DIR="/path/to/BeatSaber-1.40.8"
   dotnet build -c Release
   ```

3. **Git-ignored `DocsShowcase.csproj.user` (next to `DocsShowcase.csproj`):**
   ```xml
   <Project>
     <PropertyGroup>
       <BeatSaberDir>C:\Program Files (x86)\Steam\steamapps\common\Beat Saber</BeatSaberDir>
       <CopyToPlugins>true</CopyToPlugins>
     </PropertyGroup>
   </Project>
   ```

## Capturing Documentation Screenshots (FPFC Workflow)

1. Drop `Plugins/DocsShowcase.dll` into your Beat Saber `1.40.8` `Plugins/` folder.
2. Launch Beat Saber on desktop in `1920x1080` windowed/fullscreen mode with `fpfc`:
   ```powershell
   & "$env:BeatSaberDir\Beat Saber.exe" --verbose fpfc
   ```
3. On the Main Menu, click **Mods → Docs Showcase**.
4. Center the view cleanly, then click **Auto-Capture All (F10)** (or press `F10`):
   - Generates `01-bsml-controls.png`, `02-bsml-layouts.png`, and `03-floating-hud.png` with the capture footer hidden automatically.
5. Click **Back**, open **Solo → Gameplay Setup → Mods → ComboMilestone**, and press `F9`:
   - Generates `04-gameplay-setup-tab.png`.
6. Collect all PNGs from `<BeatSaberDir>/UserData/DocsShowcase/screenshots/`.
