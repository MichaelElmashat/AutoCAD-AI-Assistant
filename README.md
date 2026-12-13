<p align="center">
  <img src="docs/assets/banner.svg" alt="CAD AI Studio Pro — AutoCAD AI Assistant" width="100%">
</p>

<p align="center">
  <a href="https://github.com/MichaelElmashat/AutoCAD-AI-Assistant/actions/workflows/build.yml">
    <img src="https://img.shields.io/github/actions/workflow/status/MichaelElmashat/AutoCAD-AI-Assistant/build.yml?branch=main&style=for-the-badge&logo=githubactions&logoColor=white&label=CI%20Build" alt="CI Build">
  </a>
  <a href="https://github.com/MichaelElmashat/AutoCAD-AI-Assistant/releases">
    <img src="https://img.shields.io/github/v/release/MichaelElmashat/AutoCAD-AI-Assistant?include_prereleases&style=for-the-badge&logo=autodesk&logoColor=white&color=2563EB&label=Release" alt="Latest Release">
  </a>
  <img src="https://img.shields.io/badge/AutoCAD%20%2F%20Civil%203D-2020%E2%80%932026%2B-38BDF8?style=for-the-badge&logo=autodesk&logoColor=white" alt="AutoCAD Compatibility">
  <img src="https://img.shields.io/badge/.NET-4.7.2%20%26%208.0-4F46E5?style=for-the-badge&logo=dotnet&logoColor=white" alt="Dual Target .NET">
  <a href="LICENSE">
    <img src="https://img.shields.io/badge/License-MIT-10B981?style=for-the-badge" alt="MIT License">
  </a>
</p>

<p align="center">
  <strong>🌐 Language:</strong>
  &nbsp;🇺🇸 <strong>English</strong>
  &nbsp;|&nbsp;
  🇪🇬 <a href="README.ar.md"><strong>العربية (Arabic Documentation)</strong></a>
</p>

---

**CAD AI Studio Pro** (`CadAiAssistant`) is a native, dockable **WPF Studio Palette** for **Autodesk AutoCAD and Civil 3D (2020–2026+)** engineered by **Eng. Michael Elmashat**. It brings bilingual (English & Arabic) generative CAD drafting, sketch-to-CAD vision, regional building code awareness, self-healing AutoLISP execution, and zero-API technical office automation directly inside the AutoCAD workspace.

---

## ✨ Key Engineering Capabilities

### 1. Bilingual Studio UI & Zero-API Local Router
- **Adaptive RTL / LTR Obsidian Palette:** Seamlessly switches between Arabic (`RTL`) and English (`LTR`) UI, with AI responses automatically matching your prompt language.
- **Zero-API Command Pre-Router:** Instant local execution for office commands directly from the chat bar—consuming **zero API tokens**—while preserving natural-language drafting prompts (e.g., *"draw an apartment and count quantities"* still routes to the AI engine):
  - `undo` / `تراجع` • `boq` / `حصر` • `audit` / `فحص` • `finishes` / `تشطيبات` • `door schedule` / `ترقيم الأبواب` • `sheet a3` / `sheet a1` / `لوحة طباعة` • `survey` / `مساحة` • `macros` / `ماكرو` • `erase all` / `امسح اللوحة`

### 2. Multi-Provider AI Engine & Vision-to-CAD
- **Flexible Providers:** Supports **OpenRouter** (free models with automatic live free-model fallback discovery), **Google Gemini**, and **OpenAI**, with automatic provider detection from your API key prefix (`sk-or-`, `AIza`/`AQ.`, `sk-`).
- **Sketch & Plan Vision:** Attach `.png`, `.jpg`, `.jpeg`, or `.webp` architectural sketches or hand drawings (up to 4 MB) to convert them into layered AutoCAD geometry.
- **Persistent Per-Drawing Chat History:** Conversations are stored locally per `.dwg` path (`%APPDATA%\CadAiAssistant\History`) and automatically restored when switching drawings.

### 3. Context-Grounded Drafting & Self-Healing AutoLISP
- **Deep Drawing Context (`CadInspector`):** Reads active `INSUNITS`, layers, extents, block attributes, resolved `XREF`s, active selection sets, closed room polygons matched via point-in-polygon to text labels, door swing arcs, structural grid axes, and custom `.dwg` blocks from your office library folder.
- **Parametric `ai:*` CAD Library:** Pre-loads crash-proof AutoLISP helpers for architecture (`ai:layer`, `ai:column`, `ai:door`, `ai:window`, `ai:stair`, `ai:room-label`), MEP (`ai:troffer`, `ai:socket`, `ai:switch`, `ai:mdb`, `ai:conduit`, `ai:diffuser`, `ai:sprinkler`), IEC 60617 industrial schematics (`ai:iec-cb`, `ai:iec-contactor`, `ai:iec-motor`, `ai:ladder`, `ai:wire`), and Civil/Survey (`ai:alignment`, `ai:profile`, `ai:spot-elev`, `ai:parcel-tag`, `ai:pipe-mh`).
- **Pre-Flight Validation & Self-Healing Loop:** Sanitizes and validates AutoLISP syntax before dispatch (`ValidateLisp`), captures AutoCAD runtime status, automatically feeds runtime errors back to the AI for repair (up to 2 attempts), and wraps every execution in a single **1-Click Undo** transaction group (`_UNDO _BE ... _UNDO _E`).

### 4. Regional Building Code Profiles
Switch compliance profiles directly from the composer bar (`🌍 INTL ▾`) or Settings:

| Profile | Code Standards Covered | Key Design & Audit Rules |
| :--- | :--- | :--- |
| `🌍 INTL` | **International** (`AIA` / `IEC 60364` / `ACI 318`) | Doors >= `0.85m` (WC >= `0.75m`), corridors >= `1.00m`, rooms >= `2.20m` / `6.50 m²` |
| `🇪🇬 EGYPT` | **Egypt** (`ECP 203` / Law 119 / Egyptian MEP) | Rooms >= `2.50m` / `7.50 m²`, doors >= `0.90m`, corridors >= `1.10m`, `fcu`, `220/380V 50Hz` |
| `🇸🇦 SAUDI` | **Saudi Arabia** (`SBC 201 / 304 / 401 / 801`) | Egress >= `1.12m`, accessible WC `1.50m`, `fc'`, `SEC 230/400V 60Hz` |
| `🇺🇸 USA` | **United States** (`IBC 2021` / `ADA` / `ACI 318` / `NEC`) | Doors >= `36"` (`0.91m`), corridors >= `44"` (`1.12m`), `120/208V 60Hz`, GFCI/AFCI |
| `🇦🇪 UAE` | **UAE** (`Dubai Building Code` / `Al Sa'fat` / `DEWA`) | Corridors >= `1.20m`, rooms >= `2.50m` / `9.00 m²`, `DEWA 230/400V 50Hz` |
| `🇪🇺 EURO` | **Europe / UK** (`Eurocode 2` / `BS 7671` / `IEC`) | `EN 1992` (`fck`), doors >= `0.85m`, corridors >= `1.00m`, `230/400V 50Hz` Type A RCD |

### 5. Zero-API Technical Office Tools
- **QA/QC Audit & Geometric Clash Detector:** Audits undefined units, Layer `0` usage, zero-length lines, empty text, duplicate blocks, unused layers, minimum code clearances, columns overlapping door swings, and switches trapped behind door leaves—with **1-Click Auto-Fix**.
- **BOQ & Finishes Takeoff:** Exports grouped block counts and linear layer lengths to **Excel CSV** or inserts a **native AutoCAD `Table`**; computes room floor area (`m²`), skirting perimeter (`m`), wall paint area (`2.8m` height), and ceiling area (`m²`).
- **Auto-Numbering & Print Layouts:** Sequentially tags doors (`D1, D2...`) and columns (`C1, C2...`) with a native schedule table, imports Total Station/GPS survey CSV/TXT (`P, E, N, Z, Desc`) onto `C-TOPO-SURV`, and generates scaled **A3 / A1 Paper Space layouts** with title blocks and locked viewports.
- **Saved Office Macros:** Save, inspect, and re-run favorite AutoLISP scripts from `%APPDATA%\CadAiAssistant\Macros`.

---

## 🏗️ Architecture

```mermaid
flowchart LR
    UI["WPF Studio Palette\n(AiPaletteControl)"] --> Router{"Local Intent\nRouter?"}
    Router -- "Office / Zero-API" --> Tools["OfficeTools &\nProEngineeringTools"]
    Router -- "Design Prompt / Sketch" --> Inspector["CadInspector +\nCodeProfileCatalog"]
    Inspector --> AI["GeminiService\n(OpenRouter / Gemini / OpenAI)"]
    AI --> Exec["CadExecutor\n(Sanitize + Validate + Self-Heal)"]
    Exec --> Acad[("Autodesk AutoCAD\nModelSpace / PaperSpace")]
    Tools --> Acad
```

---

## 💻 Compatibility Matrix

A single universal Autodesk `.bundle` (`PackageContents.xml`) automatically loads the matching binary for your installed AutoCAD / Civil 3D version:

| Autodesk Platform (Win64) | Series Range | Target Runtime | Bundle Binary |
| :--- | :--- | :--- | :--- |
| **AutoCAD / Civil 3D 2020 – 2024** | `R23.1 – R24.3` | `.NET Framework 4.7.2 / 4.8` | `./Contents/net48/CadAiAssistant.dll` |
| **AutoCAD / Civil 3D 2025 – 2026+** | `R25.0 – R26.0` | `.NET 8.0 Windows` | `./Contents/net8/CadAiAssistant.dll` |

> [!NOTE]
> **AutoCAD LT**, **AutoCAD for Mac**, and **AutoCAD Web** are not supported because Autodesk's `.NET` `IExtensionApplication` API requires full Windows x64 desktop editions.

---

## 🚀 Quick Start (Recommended)

1. Download the latest **`CadAiAssistant-Universal-2020-2025.zip`** archive from [**GitHub Releases**](https://github.com/MichaelElmashat/AutoCAD-AI-Assistant/releases).
2. Extract the archive and **close AutoCAD** completely if it is running.
3. Double-click **`Install.bat`** (copies the bundle into `%APPDATA%\Autodesk\ApplicationPlugins\CadAiAssistant.bundle` and configures AutoCAD trusted loading).
4. Launch **AutoCAD** or **Civil 3D (2020–2026+)**—the palette docks automatically on the left, or run `AICAD` in the command bar.
5. Paste a free API key from [openrouter.ai/keys](https://openrouter.ai/keys) (or [Google AI Studio](https://aistudio.google.com/app/apikey) / [OpenAI](https://platform.openai.com/api-keys)) and click **Save & Activate**.

To uninstall at any time, close AutoCAD and double-click **`Uninstall.bat`**.

---

## 🛠️ Build from Source

Requires the **[.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)** on Windows x64 (uses official `AutoCAD.NET` `23.1.0` and `25.0.1` NuGet packages):

```powershell
git clone https://github.com/MichaelElmashat/AutoCAD-AI-Assistant.git
cd AutoCAD-AI-Assistant

dotnet restore CadAiAssistant.csproj
.\build.ps1
.\pack.ps1
```

- `.\build.ps1` compiles both `net472` and `net8.0-windows` targets and copies the DLLs into `bundle/CadAiAssistant.bundle/Contents/`.
- `.\pack.ps1` generates the distributable `CadAiAssistant-v1.0.0.zip` archive.

---

## ⌨️ AutoCAD Commands

| Command | Description |
| :--- | :--- |
| `AICAD` | Opens and docks the **CAD AI Studio Pro** palette on the left |
| `AICAD_CONFIG` | Clears saved credentials and re-opens the initial setup wizard |

---

## 📁 Project Structure

```text
AutoCAD-AI-Assistant/
├── .github/
│   ├── ISSUE_TEMPLATE/             # Structured Bug Report & Feature Request templates
│   ├── workflows/build.yml         # Dual-target CI build & automated Release packaging
│   └── PULL_REQUEST_TEMPLATE.md
├── bundle/
│   └── CadAiAssistant.bundle/
│       ├── PackageContents.xml     # Multi-target Autodesk autoloader manifest
│       └── Resources/Icon.png      # Autodesk App Manager icon
├── docs/
│   └── assets/banner.svg           # Repository hero banner
├── src/
│   ├── AiPaletteControl.cs         # Obsidian Dark WPF UI, Bilingual RTL/LTR, Local Router
│   ├── CadExecutor.cs              # ai:* parametric library, ValidateLisp, 1-Click Undo
│   ├── CadInspector.cs             # Room/door/grid/XREF/selection topology analyzer
│   ├── ChatHistoryStore.cs         # Per-DWG local JSON conversation persistence
│   ├── CodeProfiles.cs             # 6 regional building code presets (INTL/ECP/SBC/IBC/DBC/EC2)
│   ├── ConfigManager.cs            # Local settings & provider key inference
│   ├── GeminiService.cs            # OpenRouter / Gemini / OpenAI multi-provider AI service
│   ├── JsonCompat.cs               # Cross-target JSON serializer (.NET 4.7.2 & .NET 8)
│   ├── Models.cs                   # Shared DTOs for context, QA/QC, BOQ, finishes & schedules
│   ├── OfficeTools.cs              # QA/QC auditor, Auto-Fix, BOQ CSV/Table, Macros, Survey CSV
│   ├── PluginApp.cs                # AutoCAD IExtensionApplication & AICAD commands
│   └── ProEngineeringTools.cs      # Geometric clash detector, finishes, auto-numbering, A3/A1 sheets
├── Build.bat / build.ps1           # Dual-architecture build scripts
├── Install.bat / setup.ps1         # Autodesk ApplicationPlugins installer
├── Uninstall.bat                   # Clean uninstaller
├── pack.ps1                        # Release ZIP packager
├── CadAiAssistant.csproj           # Multi-target SDK project (net472;net8.0-windows)
├── CHANGELOG.md
├── CONTRIBUTING.md
├── LICENSE                         # MIT License
└── SECURITY.md
```

---

## 🤝 Contributing & Security

- Contributions are welcome! Please read [**CONTRIBUTING.md**](CONTRIBUTING.md) and our [**Code of Conduct**](CODE_OF_CONDUCT.md) before opening a pull request.
- API keys are stored strictly on your local machine in `%APPDATA%\CadAiAssistant\config.json` and are never transmitted anywhere other than your selected AI provider. See [**SECURITY.md**](SECURITY.md) for reporting details.

---

<p align="center">
  <strong>Engineered by Eng. Michael Elmashat</strong><br/>
  Licensed under the <a href="LICENSE">MIT License</a> &bull; Built for Civil, Architectural, Structural &amp; MEP Engineers
</p>
