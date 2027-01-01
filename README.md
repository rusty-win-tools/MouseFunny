<p align="center"><img src="docs/images/banner.svg" width="100%" alt="Rusty Mouse Funny: Play with colorful pointer trails and effects"></p>
<h1 align="center"><img src="docs/images/icon.svg" width="40" height="40" align="middle" alt=""> Rusty Mouse Funny</h1>
<p align="center">
  <a href="https://github.com/rusty-win-tools/MouseFunny/actions/workflows/windows.yml"><img src="https://github.com/rusty-win-tools/MouseFunny/actions/workflows/windows.yml/badge.svg?branch=main" alt="Windows CI and release"></a>
  <a href="https://github.com/rusty-win-tools/MouseFunny/actions/workflows/security.yml"><img src="https://github.com/rusty-win-tools/MouseFunny/actions/workflows/security.yml/badge.svg?branch=main" alt="Repository security"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-blue" alt="MIT license"></a>
</p>
<p align="center"><a href="#windows-downloads">Install</a> &middot; <a href="#try-a-trail">Try a trail</a> &middot; <a href="#privacy-and-storage">Privacy</a> &middot; <a href="#build">Build</a> &middot; <a href="https://github.com/rusty-win-tools/MouseFunny/blob/main/docs/images/icon.ico?raw=true">Windows icon</a></p>

Mix a trail for your pointer in an offline motion studio. Everything starts inside the app. Desktop effects are **off by default** and run for one timed session only.

## Windows downloads

Choose the download that matches **Settings > System > About > System type**. No GitHub account is required.

| Your PC | Installer | Portable |
| --- | --- | --- |
| Intel or AMD (x64) | [Install x64](https://github.com/rusty-win-tools/MouseFunny/releases/latest/download/MouseFunny-windows-x64.msi) | [x64 ZIP](https://github.com/rusty-win-tools/MouseFunny/releases/latest/download/MouseFunny-windows-x64.zip) |
| Windows on Arm (ARM64) | [Install ARM64](https://github.com/rusty-win-tools/MouseFunny/releases/latest/download/MouseFunny-windows-arm64.msi) | [ARM64 ZIP](https://github.com/rusty-win-tools/MouseFunny/releases/latest/download/MouseFunny-windows-arm64.zip) |

- **Installer:** Close the app before updating. Run the MSI, then open **Rusty Mouse Funny** from Start. It installs for your account only. Uninstall in **Settings > Apps** without removing your data or portable copies.
- **Portable:** Extract the **entire ZIP** into a new folder and run `MouseFunny.exe`. Keep `rusty-mousefunny-engine.exe`, the runtime, resources and subfolders together.

Both formats contain the WinUI 3 app, its local Rust engine, .NET and the Windows App SDK.
`MouseFunny.exe` alone is not a portable copy. To check the download in PowerShell, run
`Get-FileHash .\MouseFunny-windows-x64.msi -Algorithm SHA256`, replacing the filename with your MSI or ZIP.
Compare the hash with the entry in [SHA256SUMS.txt](https://github.com/rusty-win-tools/MouseFunny/releases/latest/download/SHA256SUMS.txt) from the same release.

Use Windows 10 or 11 with an OpenGL-capable graphics driver.

## Try a trail

1. **Motion studio · Ctrl+1** — move over the canvas, no clicking needed. Choose Silk ribbon, Star dust, Bubble bath, Wildflowers, Echo rings or Confetti. Pick a swatch or mix a custom color. Adjust intensity, size and fade time. The canvas background is only for preview.
2. **Ctrl+D** starts or stops a figure-eight demo inside the canvas. **Reduced motion** turns off the demo, removes spin and drift, and limits trails to a 180 ms fade. Enabling it also stops a running desktop effect.
3. **Look book · Ctrl+2** — try a collection look or press **Ctrl+S** to save your studio controls under a unique name. Save up to 12 looks. Switching looks keeps your current motion preference. **Ctrl+B** toggles the sidebar; the sun or moon changes the app theme.

## Optional desktop overlay

Open **Desktop · Ctrl+3**, review the effect and select 15, 30, 60 or 120 seconds. Choose **Start overlay** to draw on a transparent, non-activating, click-through layer. The effect uses the look from the start of the session. Editing a look does not extend the timer.

- **Ctrl+Alt+Shift+F9** stops it from other desktop apps. That shortcut is reserved only during a session. If another app already owns it, no overlay starts.
- **Esc** with Rusty Mouse Funny focused, **Stop overlay**, closing the app, or the timeout also stops it. Minimizing does **not** pause the timer.
- A small drawing tile follows the pointer. Fast, long strokes may be clipped; a large position jump begins a fresh trail. Physical pixel sizes may vary across display scales. The overlay may not appear on secure desktops, over exclusive full-screen apps or in some remote sessions.

## Privacy and storage

Pointer effects run offline. The app uses pointer positions from the canvas, or desktop positions only while an overlay is explicitly running. A short, bounded trail exists in memory for rendering. It never hooks input, records clicks, moves the pointer, replaces the system cursor, captures the screen or changes Windows settings.

`%LOCALAPPDATA%\Rusty\MouseFunny.WinUI` contains a session lock, app appearance preferences and, when you save looks, `looks.json`. Looks store names and style controls only. Sessions and pointer paths are never saved. If a looks file cannot be read, the app protects it from overwriting; back it up and repair or move it, then retry in Look book. Close the app before removing its data folder.

## App updates

**App updates > Check for updates** compares this copy with the latest stable release on GitHub.
Turn on **Check automatically** for daily checks while the app is open and an in-app notice for each new version.
Checks are optional and off by default. They request only this app's public release address, never upload
your files or install anything. Check preferences and results are saved locally.

## Worksets and offline guide

Open **Worksets** from the sidebar or press **Ctrl+Alt+J**. Search page names,
saved worksets and the built-in guide. Press Enter to open the first matching page.
Choose **Build**, add pages in the order you use them, rearrange the steps and
save a named workset. Reopen it under **Saved** and choose a step to go there.
Press **Ctrl+Alt+J** again to pick up at the next step. A step changes the view;
it never automatically runs a command. Up to 24 worksets are stored locally in
`worksets.txt` alongside appearance settings.

## WinUI 3 and local builds

The Windows downloads use WinUI 3 and a local Rust engine. Settings and
Worksets live in `%LOCALAPPDATA%\Rusty\MouseFunny.WinUI`, separate from the classic app.

For a framework-dependent build, use the .NET 10 SDK, Windows App Runtime 2, stable Rust
for MSVC, Visual C++ tools and the Windows SDK:

```powershell
dotnet build .\winui\RustyMouseFunny.csproj -c Release -r win-x64 -p:Platform=x64
cargo test --locked --release --manifest-path .\winui\engine\Cargo.toml
```

Open `MouseFunny.exe` in the build output. Keep `rusty-mousefunny-engine.exe` and
the other output files beside it. Press **Ctrl+Alt+J** for Worksets and help.

For a self-contained build, run `.\release.ps1` from the repository root.
It checks the Rust engine, publishes the WinUI project and verifies the ZIP
under `dist`. The root Cargo project also contains the classic interface.
GitHub Actions builds x64 and ARM64, checks the installers against the ZIPs,
and publishes both formats and checksums only for the PR merge at the tip of `main`.

## Build

Use current stable Rust (MSVC, edition 2024), Visual Studio C++ Build Tools and the Windows SDK with `rc.exe` available. Install the corresponding Rust target and MSVC tools for the chosen architecture. In PowerShell:

```powershell
cargo test --locked
.\release.ps1 -Architecture x64
# or
.\release.ps1 -Architecture arm64
```

The release script checks formatting, tests and Clippy, uses the static CRT for the Rust engine and creates a portable ZIP in `dist`. Cross-compiled tests need the target machine to execute. Tests use synthetic movement, an in-memory canvas and transparent pixel buffers. They never start the desktop overlay or reserve a shortcut.

### Build the Windows installer

From the repository root in PowerShell 7.3 or later, with the .NET 10 SDK:

```powershell
.\release.ps1 -Architecture x64
.\installer\build.ps1 -Architecture x64
```

Use `arm64` in both commands for Windows on Arm. The installer script restores WiX 5.0.2
in a temporary folder and checks every installed file against the ZIP before writing
the MSI to `dist`.
