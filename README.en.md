# Rd Desktop Organizer · Open Source Basic Edition

Author: **RaymonDaiX** · Email: **Raymondaix@outlook.com**

Licensed under the **MIT License**. Copyright (c) 2026 RaymonDaiX. See [LICENSE](LICENSE).

This open-source basic edition is a manual-only desktop organizer. It keeps manual section creation, editing, moving and resizing, manual drag-and-drop of items, and global appearance management. It does not include automatic organizing, automatic classification or automatic grid creation.

## Isolation from the Original Edition and Important Notes

- The data directory is `%LOCALAPPDATA%\GridDeskOpen`, isolated from the full edition's `%LOCALAPPDATA%\GridDesk`. It does not read or overwrite the original layout.
- The single-instance mutex, activation event and Windows startup registry value use separate `GridDeskOpen` names, so layout data and instance entry points are isolated.
- **Both editions run on the same Windows desktop and share the Windows desktop icon layer (Explorer's desktop icon list).** Running both editions at the same time, especially enabling "Show only ungrouped items on desktop" in both or one after the other, may interfere with hiding and restoring desktop icons. Avoid running both editions simultaneously, or at least do not enable that option in both at the same time.
- Preview tests use an isolated temporary directory named `GridDeskOpen-Preview-*`.
- Organizing sections only stores file references. Moving references, dragging items into sections, resizing sections and removing references do not automatically move or delete real files; original files stay in place.
- Important: the following **explicit user actions** do modify the real filesystem and require user confirmation/intent:
  - Manual "Rename" changes the actual file or folder name.
  - "New Folder" creates a real folder in the Windows personal Desktop directory.
  - Confirming "Delete to Recycle Bin" moves the actual file, or the entire folder and its contents, to the Windows Recycle Bin, where it can be restored.
  - The app never performs these filesystem changes automatically without an explicit user action and confirmation.

## Manual Organization

On first launch the app only loads the saved layout and clears stale references. It does not scan the desktop, classify items by rules, or create/rebuild sections. With no saved layout, the management window shows an empty state; click "New Section" at the top right to start.

- **New Section**: click "New Section", enter a name and choose a marker color.
- **Edit Section**: choose "Edit Section" in the section menu to rename it or change its marker color.
- **Move Section**: drag section headers in the management window to reorder them; in desktop mode drag a header to move the section.
- **Resize Section**: in desktop mode drag the left/right edges to change columns in steps, drag the top/bottom edges to change rows in steps, or drag a corner to change both. Sections snap near other sections or work-area edges; hold Shift to pause snapping.
- **Add or Drop Items Manually**: drag files or folders from Explorer into a section, or use "Add Files…" / "Add Folders…" in the section menu. Drag an item from one section to another, or use "Move to Section" from its context menu.
- **New Folder**: "New Folder" in a section menu creates a real folder in the Windows personal Desktop directory and places it in that section. "New Desktop Folder" in the tray menu creates a folder on the desktop only.
- **Return to Desktop / Remove Reference**: "Return to Desktop" puts the reference back among ungrouped desktop items; "Remove from Section Only" removes only the reference and leaves the original file untouched.
- **Delete to Recycle Bin**: requires user confirmation and acts on the actual file or entire folder; it can be restored from the Windows Recycle Bin. Deleting a shortcut recycles only the shortcut itself.
- **Undo and Search**: Ctrl+Z undoes organization actions (it does not undo filesystem operations); Ctrl+K searches; F5 refreshes.
- **Desktop Display Mode**: original Windows desktop icons are not hidden by default. "Show only ungrouped items on desktop" in the tray menu is an opt-in option. When enabled, the original icon layer is temporarily hidden and ungrouped items are shown; disabling it or exiting normally restores the original icon layer. When enabled and when manually refreshing, the app only discovers ungrouped items—it does not classify them or create sections. Newly created, copied, downloaded or "Send to Desktop" items appear as ungrouped desktop items in real time and remain on the desktop after restart. If the process is forcefully terminated before icons are restored, reopen the app and exit normally to restore them. Note: this option operates on the shared Windows desktop icon layer and may interact with another edition running at the same time.

## Global Appearance

Click the palette icon in the management window header, or choose "Global Appearance" from a section context menu. Themes include Light, Dark and Follow System; the dark style can be Standard or Ink Black. By default it follows the system theme with an amber-orange accent. Ten preset colors and a custom accent color are available. The accent color is used for selected borders, buttons and sliders; each section's marker color is configured separately.

Desktop sections support Acrylic, Frosted Glass, Clear Panel and Solid materials, with Neutral, Cool, Warm and Accent background tones. You can adjust corner radius, folder color and a local background image. The background image applies only to sections and never changes the system wallpaper; if the image is missing, the app falls back to the solid tint. Choose "Apply" to save or "Cancel" to revert.

## Tray and Shortcuts

- Double-click the tray icon to open the management window. The tray menu switches between the management window and desktop sections, resets desktop widget positions, refreshes the desktop, creates a desktop folder, opens Global Appearance, toggles Windows startup and toggles ungrouped-items desktop display.
- Double-click an item to open it; hover to see its full path. Shortcuts show shortened titles without changing actual file names.
- In a desktop widget press Ctrl+Z to undo and Esc to return to the management window.

## Build and Test

Requires the .NET 10 SDK (Windows 11 22H2 or later, x64).

```powershell
# Build Release
dotnet build src -c Release --nologo

# Run unit tests (layout, grid steps, snapping, file references, isolation identity, author and license)
dotnet run --project tests -c Release

# Build a self-contained single file (optional)
./build.ps1
```

The UI preview test `./test-ui.ps1` launches a Debug preview window and should only be run manually in an environment where GUI is allowed. Preview screenshots and logs are saved under `tests/output`.

## License

MIT License. Copyright author RaymonDaiX, year 2026.
