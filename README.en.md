# RD-Grid

[Windows x64 installer](https://github.com/RaymonDaiX/RD-Grid/releases/download/v1.4.4/RD-Grid-1.4.4-x64-Setup.exe) · [Portable ZIP](https://github.com/RaymonDaiX/RD-Grid/releases/download/v1.4.4/RD-Grid-1.4.4-x64-Portable.zip) · [Release notes and checksums](https://github.com/RaymonDaiX/RD-Grid/releases/latest) · [中文](README.md)

Organize desktop files, folders and shortcuts in movable, collapsible groups. Grouping and reordering preserve the original file paths. The application interface is in Chinese.

## Getting started

1. Download the RD-Grid 1.4.4 installer or extract the portable archive and run `RD-Grid.exe`. Both packages include the .NET 10 runtime and support Windows 10 version 1607 or later and Windows 11 on x64. This release is unsigned.
2. On first launch, the app organizes existing desktop items into six groups. New items stay on the desktop until you drag them into a group.
3. Drag files from the desktop, groups or manager to applications that accept file drops. Use the tray menu to switch views and configure startup.

Use **Ctrl+K** to search, **F5** to refresh and **Ctrl+Z** to undo layout changes. Renaming and recycling affect real files and cannot be undone through layout history.

## Upgrading

Version 1.4.4 introduces the name **RD-Grid**. Exit the previous version from the system tray before upgrading. The installer keeps your full-edition layout. Portable users should update shortcuts to point to `RD-Grid.exe` and re-enable startup from the tray menu if needed.

The full edition replaces Lite in this repository. [The original Lite source](https://github.com/RaymonDaiX/RD-Grid/tree/81167ffc8823c72814371be2964dd712db48ec6d) remains available. Disable Lite startup and exit Lite before launching the full edition. Both editions control the same Windows desktop icon layer.

The full edition stores its layout in `%LOCALAPPDATA%\GridDesk`. It does not automatically import Lite layouts from `%LOCALAPPDATA%\GridDeskOpen`. Uninstalling preserves layouts and desktop files.

## Build

Use Windows x64, the .NET 10 SDK and PowerShell 7. Close any portable copy running from the repository before building. The optional installer requires NSIS 3. Adjust the compiler path as needed.

```powershell
dotnet run --project tests -c Release
./build.ps1
./installer/build.ps1 -Compiler "C:\Program Files (x86)\NSIS\makensis.exe"
```

Tests recycle temporary test files and directories. The build creates `RD-Grid.exe` at the repository root. The packaging script writes the installer, portable ZIP and SHA-256 checksums to `dist`. The optional `./test-ui.ps1` uses mouse and keyboard input. Local screenshots in `tests/output` may contain desktop item names.

[MIT License](LICENSE) · [RaymonDaiX](https://github.com/RaymonDaiX) · Raymondaix@outlook.com
