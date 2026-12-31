<p align="center"><img src="docs/images/banner.svg" width="100%" alt="Rusty Mouse Funny: Play with colorful pointer trails and effects"></p>
<h1 align="center"><img src="docs/images/icon.svg" width="40" height="40" align="middle" alt=""> Rusty Mouse Funny</h1>
<p align="center"><a href="#windows-downloads">Install</a> &middot; <a href="#try-a-trail">Try a trail</a> &middot; <a href="#privacy-and-storage">Privacy</a> &middot; <a href="#build">Build</a> &middot; <a href="https://github.com/rusty-win-tools/MouseFunny/blob/main/docs/images/icon.ico?raw=true">Windows icon</a></p>

Mix a trail for your pointer in an offline motion studio. Everything starts inside the app. Desktop effects are **off by default** and run for one timed session only.

## Windows downloads

Choose the download that matches **Settings > System > About > System type**. No GitHub account is required.

| Your PC | Installer | Portable |
| --- | --- | --- |
| Intel or AMD (x64) | [Install x64](https://github.com/rusty-win-tools/MouseFunny/releases/latest/download/MouseFunny-windows-x64.msi) | [x64 ZIP](https://github.com/rusty-win-tools/MouseFunny/releases/latest/download/MouseFunny-windows-x64.zip) |
| Windows on Arm (ARM64) | [Install ARM64](https://github.com/rusty-win-tools/MouseFunny/releases/latest/download/MouseFunny-windows-arm64.msi) | [ARM64 ZIP](https://github.com/rusty-win-tools/MouseFunny/releases/latest/download/MouseFunny-windows-arm64.zip) |

- **Installer:** Close the app before updating. Run the MSI, then open **Rusty Mouse Funny** from Start. It installs for your account only. Uninstall in **Settings > Apps** without removing your data or portable copies.
- **Portable:** Extract the ZIP to a folder and run `MouseFunny.exe`. No setup is required.

The [latest release](https://github.com/rusty-win-tools/MouseFunny/releases/latest) includes standalone executables and checksums.
To verify an MSI, ZIP or EXE, open PowerShell in your download folder and run
`Get-FileHash .\MouseFunny-windows-x64.msi -Algorithm SHA256`, replacing the filename with yours.
Compare the hash with the entry for that filename in `SHA256SUMS.txt` from the same release.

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

The app runs offline. It uses pointer positions from the canvas, or desktop positions only while an overlay is explicitly running. A short, bounded trail exists in memory for rendering. It never hooks input, records clicks, moves the pointer, replaces the system cursor, captures the screen or changes Windows settings.

`%LOCALAPPDATA%\Rusty\MouseFunny` contains a session lock, app appearance preferences and, when you save looks, `looks.json`. Looks store names and style controls only. Sessions and pointer paths are never saved. If a looks file cannot be read, the app protects it from overwriting; back it up and repair or move it, then retry in Look book. Close the app before removing its data folder.

## Worksets and offline guide

Open **Worksets** from the sidebar or press **Ctrl+Alt+J**. Search page names,
saved worksets and the built-in guide. Press Enter to open the first matching page.
Choose **Build**, add pages in the order you use them, rearrange the steps and
save a named workset. Reopen it under **Saved** and choose a step to go there.
Press **Ctrl+Alt+J** again to pick up at the next step. A step changes the view;
it never automatically runs a command. Up to 24 worksets are stored locally in
`worksets.txt` alongside appearance settings.

## WinUI 3 preview

The optional WinUI 3 interface uses a local Rust engine. It stores its own settings
and Worksets under `%LOCALAPPDATA%\Rusty\MouseFunny.WinUI`. The release downloads
still use the original interface; some features and shortcuts differ.

From the repository root, with the .NET 10 SDK, Windows App Runtime 2, stable Rust
for MSVC, Visual C++ tools and the Windows SDK:

```powershell
dotnet build .\winui\RustyMouseFunny.csproj -c Release -r win-x64
cargo test --locked --release --manifest-path .\winui\engine\Cargo.toml
```

Open `RustyMouseFunny.exe` in the build output. Keep `rusty-mousefunny-engine.exe` and
the other output files beside it. Press **Ctrl+Alt+J** for Worksets and help.

## Build

Use current stable Rust (MSVC, edition 2024), Visual Studio C++ Build Tools and the Windows SDK with `rc.exe` available. Install the corresponding Rust target and MSVC tools for the chosen architecture. In PowerShell:

```powershell
cargo test --locked
.\release.ps1 -Architecture x64
# or
.\release.ps1 -Architecture arm64
```

The release script checks formatting, tests and Clippy, uses the static CRT and creates a portable ZIP in `dist`. Cross-compiled tests need the target machine to execute. Tests use synthetic movement, an in-memory canvas and transparent pixel buffers. They never start the desktop overlay or reserve a shortcut.

### Build the Windows installer

From the repository root in PowerShell 7.3 or later, with the .NET 8 SDK or newer:

```powershell
.\release.ps1 -Architecture x64
.\installer\build.ps1 -Architecture x64
```

Use `arm64` in both commands for Windows on Arm. The installer script restores WiX 5.0.2
in a temporary folder and checks the packaged executable against the ZIP before writing
the MSI to `dist`.
