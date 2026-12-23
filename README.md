# Wand Enhancer Remake (Wand Tool)

An updated, fully working recreation of **k1tbyte**'s classic **Wand Enhancer** tool, rebuilt in the original k1tbyte style and updated to support modern **Wand (`12.81.0+`)** releases.

> **Disclaimer:** This project is an independent recreation of the original [Wand-Enhancer](https://github.com/k1tbyte/Wand-Enhancer) by `k1tbyte`, maintained by **Prime Void** (`TheIndianVoid`) since the original tool is no longer actively updated.

---

## Features

- **Activate Wand Pro** — Unlocks Pro-gated features (`ProMember` flag + subscription state) in Wand.
- **Disable Updates** — Prevents Squirrel / `ACTION_CHECK_FOR_UPDATE` from overwriting patched files.
- **DevTools on F12** — Enables detached Chromium DevTools toggle via `F12` in any Wand window.
- **Remote Access / Web Panel (Beta)** — Injects the local `web-panel` (`bridge.cjs` + renderer scripts) and supports custom `.js` scripts.
- **Static & Supervised Modes** — Supports both on-disk Electron ASAR integrity fuse clearing (`Static`) and runtime suspended-process memory fuse clearing (`Supervised`), plus automatic auxiliary service compatibility (`WinVerifyTrust`, ASAR, and fuse checks).
- **Backup & Restore** — Automatically backs up `app.asar` and `app.asar.unpacked` before patching and supports 1-click full restore.

---

## Project Structure

```text
Wand-Enhancer-Remake/
├── AsarSharp/                  # .NET ASAR archive reader/extractor/packer library
├── WandEnhancer/               # WPF (.NET Framework 4.8) desktop application & patch engine
│   ├── Core/                   # Patch strategies, JS AST/cursor applier, fuse wire & config
│   ├── Patches/                # Embedded JS payloads injected into Wand's ASAR
│   ├── View/ & Style/          # WPF UI (custom Wand Tool layout)
│   └── Locale/                 # Multi-language XAML dictionaries
├── web-panel/                  # Local web remote control panel & Electron bridge (Vite + TS)
├── packages/                   # NuGet dependencies (ILRepack, Newtonsoft.Json, etc.)
├── assets/                     # Application icon (appicon.ico)
└── scripts/                    # Auxiliary integrity regression test harness
```

---

## How to Build the Executable

### Prerequisites

- **Windows 10 / 11 (x64)**
- **Visual Studio 2022** or **Visual Studio 2022 Build Tools** (with `.NET Framework 4.8` / MSBuild)
- **Node.js** (v18+ / v22+ / v26+) and `pnpm` (or pre-installed `web-panel/node_modules`)

### 1. Build the `web-panel` (Optional if `web-panel/dist` is already built)

```powershell
cd web-panel
pnpm install --frozen-lockfile
pnpm run build
cd ..
```

*(If building completely offline with `web-panel/node_modules` already present:)*

```powershell
cd web-panel
.\node_modules\.bin\vite build
node .\bridge\build.mjs
cd ..
```

### 2. Build the Single-File Executable (`WandEnhancer.exe`)

Run **MSBuild** in `Release | Any CPU` configuration (this compiles `AsarSharp`, `WandEnhancer`, embeds `web-panel/dist` + `Patches/*.js`, and runs `ILRepack` to produce a single standalone executable):

```powershell
& "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\MSBuild.exe" `
  .\Wand-Enhancer.sln `
  /t:Build `
  /p:Configuration=Release `
  /p:Platform="Any CPU" `
  /m:1 /nr:false `
  /p:FrameworkPathOverride="C:\Windows\Microsoft.NET\Framework64\v4.0.30319" `
  /p:ReferencePath="C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
```

*(If you have the .NET Framework 4.8 Developer Pack installed, `/p:FrameworkPathOverride` and `/p:ReferencePath` are optional.)*

### 3. Output

The compiled standalone executable will be located at:

```text
WandEnhancer\bin\Release\WandEnhancer.exe
```

---

## Credits & License

- **Original Tool & Architecture:** [k1tbyte/Wand-Enhancer](https://github.com/k1tbyte/Wand-Enhancer)
- **Updated Recreation:** [TheIndianVoid/Wand-Enhancer-Remake](https://github.com/TheIndianVoid/Wand-Enhancer-Remake) (Prime Void)
- Licensed under the **Apache License 2.0** (see `LICENSE` / `LICENSE-WandEnhancer.txt`).
