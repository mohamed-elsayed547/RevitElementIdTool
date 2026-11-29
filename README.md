# Revit Element ID Tool for Autodesk Navisworks (2024 – 2027)

A lightweight, high-performance **Autodesk Navisworks DockPane Add-in** built with C# and WPF, designed to bridge the gap between **Autodesk Revit** and **Navisworks Manage / Simulate (2024–2027)**.

It allows BIM coordinators and engineers to instantly extract Revit Element IDs from selected model items, copy them to the clipboard with one click, and locate/zoom to single or multiple elements in large federated models without UI freezes.

---

## ✨ Key Features

- **Instant Element ID Extraction (Live Sync):** Automatically detects the Revit `Element ID` whenever you select an item in the 3D viewport or Selection Tree (with a toggle to pause Live Sync and a manual refresh button).
- **Smart Hierarchy Traversal (`AncestorsAndSelf`):** Automatically walks up the Selection Tree when leaf geometry nodes are selected, ensuring the parent Revit instance/family `Element ID` is always retrieved.
- **One-Click Clipboard Copy:** Safely copies single or comma-separated Element IDs to the Windows clipboard with STA-thread protection and instant visual confirmation.
- **High-Speed Single-Pass Search & Zoom:** Uses Navisworks' native `Search` & `SearchCondition` API (instead of slow C# loops) to query the `Element ID -> Value` property across large NWD/NWF models in milliseconds, select all matches, and focus the camera on them.
- **Batch ID Lookup & Missing ID Reporting:** Supports searching multiple IDs separated by commas, semicolons, or new lines, and reports any IDs that were not found in the active model.
- **Multi-Version Build Support (2024 – 2027):** Seamlessly targets `.NET Framework 4.8` for Navisworks 2024 and `.NET 8.0-windows` for Navisworks 2025, 2026, and 2027.

---

## 📋 Prerequisites

1. **Autodesk Navisworks Manage or Simulate** (2024, 2025, 2026, or 2027).
2. **.NET SDK 8.0+** (for building via CLI or Visual Studio 2022).
3. **Revit Export Setting:** Ensure **Convert element IDs** is enabled in your Revit NWC Export Settings so that the `Element ID` property tab is written to the exported files.

---

## 🛠️ Building & Packaging

Run `build_package.bat` from the repository root. The script automatically detects installed Navisworks versions (2024–2027), compiles the matching target framework (`net48` or `net8.0-windows`), and bundles everything into `RevitElementIdTool-AllVersions.zip`.

### Manual Build Commands
```bash
# Build for Navisworks 2024 (.NET Framework 4.8)
dotnet build RevitElementIdTool.csproj -c Release -p:NavisworksVersion=2024

# Build for Navisworks 2025 / 2026 / 2027 (.NET 8.0)
dotnet build RevitElementIdTool.csproj -c Release -p:NavisworksVersion=2027
