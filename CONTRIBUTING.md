# Contributing to CAD AI Studio Pro

Thank you for your interest in improving **CAD AI Studio Pro (`AutoCAD-AI-Assistant`)**! Contributions from CAD developers, MEP/Structural/Architectural/Civil engineers, and UI/UX designers are warmly welcomed.

## Development Environment

- **OS:** Windows 10 / 11 (x64)
- **SDK:** [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (with .NET Framework 4.7.2 targeting support or local AutoCAD 2020–2024 assemblies)
- **Host Application (for live CAD testing):** Autodesk AutoCAD or Civil 3D (2020–2026+)

### Building Both Targets

```powershell
dotnet restore CadAiAssistant.csproj
.\build.ps1
```

## Engineering & Code Guidelines

1. **Dual-Target Compatibility (`net472` & `net8.0-windows`):**
   - Keep code compatible with C# features supported across both target frameworks.
   - Use `JsonCompat` rather than introducing target-specific JSON library dependencies without conditional compilation.
2. **AutoCAD Transaction & Thread Safety:**
   - Always dispose or wrap AutoCAD `Transaction` objects inside `using` blocks.
   - Guard all AutoLISP helpers against interactive prompts (`CMDECHO=0`, `CMDDIA=0`, `FILEDIA=0`, `EXPERT=5`) and ensure every generated routine wraps cleanly inside the 1-Click Undo group.
   - **Never** generate or rely on `(let ...)` inside AutoLISP routines (AutoLISP does not support Scheme's `let`).
3. **Bilingual Parity (`EN` / `AR`):**
   - Any new UI control, tool card, or status message in `AiPaletteControl.cs`, `OfficeTools.cs`, or `ProEngineeringTools.cs` should provide both English (`LTR`) and Arabic (`RTL`) strings.
4. **Zero-API Router Safety:**
   - If adding local shortcuts to `ClassifyLocalIntent`, ensure creation verbs (`draw`, `create`, `ارسم`, `صمم`, etc.) still route to the AI engine rather than being intercepted locally.

## Pull Request Process

1. Fork the repository and create a feature branch from `main` (e.g., `feat/ifc-export` or `fix/door-swing-clash`).
2. Verify both `net472` and `net8.0-windows` targets compile cleanly without new warnings or errors.
3. Describe your changes clearly and reference any related issues in the PR template.
4. Ensure no API keys, personal paths, or compiled `.dll`/`.zip` artifacts are committed.
