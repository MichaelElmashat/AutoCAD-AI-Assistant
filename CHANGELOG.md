# Changelog

All notable changes to **CAD AI Studio Pro (`CadAiAssistant`)** are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - 2026-12-13

### Added
- **Dockable WPF Obsidian Studio Palette (`AiPaletteControl`):** Native left-docked AutoCAD palette with bilingual Arabic (`RTL`) / English (`LTR`) UI switching and per-drawing chat history persistence (`ChatHistoryStore`).
- **Dual-Architecture Autodesk Bundle (`PackageContents.xml`):** Single universal installer supporting **AutoCAD & Civil 3D 2020–2024** (`.NET Framework 4.7.2 / 4.8`) and **2025–2026+** (`.NET 8.0 Windows`).
- **Multi-Provider AI & Vision-to-CAD (`GeminiService`):** Supports **OpenRouter** (with live `:free` model fallback discovery), **Google Gemini**, and **OpenAI**, plus sketch/plan image attachment (`.png`, `.jpg`, `.jpeg`, `.webp` up to 4 MB).
- **Context-Aware Drawing Inspector (`CadInspector`):** Scans ModelSpace, resolved XREFs, closed room polygons matched to labels, door swing arcs, structural grids, block attributes, active selections, and custom office `.dwg` block libraries.
- **Self-Healing AutoLISP Engine (`CadExecutor`):** Built-in parametric `ai:*` helpers (Architecture, MEP, IEC 60617 schematics, Civil/Survey), syntax validation (`ValidateLisp`), 2-attempt runtime self-healing loop, and 1-Click Undo grouping.
- **Six Regional Building Code Profiles (`CodeProfiles`):** `INTL`, `EGYPT`, `SAUDI`, `USA`, `UAE`, and `EURO` with real-time prompt injection and QA/QC compliance checks.
- **Zero-API Technical Office Suite (`OfficeTools`, `ProEngineeringTools`):**
  - Bilingual Zero-API Local Intent Router for instant office actions.
  - QA/QC Audit & Geometric Clash Detector (column-in-door-swing and switch-behind-door detection) with 1-Click Auto-Fix.
  - BOQ Excel CSV & native AutoCAD `Table` export.
  - Room Finishes Schedule (floor, skirting, wall paint, ceiling) CSV & native AutoCAD `Table`.
  - Door & Column Auto-Numbering (`D1..`, `C1..`) with native schedule table.
  - Total Station / GPS Survey CSV/TXT importer (`P, E, N, Z, Desc`) onto `C-TOPO-SURV`.
  - Automated A3 / A1 Paper Space Layout & Title Block generator.
  - Local AutoLISP Macros Manager.
