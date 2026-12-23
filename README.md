# Wand Enhancer Remake (Wand Tool)

An updated, fully working recreation of **k1tbyte**'s classic **Wand Enhancer** tool, rebuilt in the original k1tbyte style and updated to support modern **Wand (`12.81.0+`)** releases.

> **Disclaimer:** This project is an independent recreation of the original [Wand-Enhancer](https://github.com/k1tbyte/Wand-Enhancer) by `k1tbyte`, maintained by **Prime Void** (`TheIndianVoid`) since the original tool is no longer actively updated.

---

## Features

- Cannot say it here (sryy), you need to build or open to check by yourself, send to an AI agent to check for you if you want

## How to Build the Executable:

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
