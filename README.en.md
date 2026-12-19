<p align="center">
  <img src="Docs/icon.png" width="64" height="64" alt="">
</p>
<h1 align="center">Open Clipboard for Windows</h1>
<p align="center">
  Press <kbd>Ctrl</kbd> + <kbd>Shift</kbd> + <kbd>V</kbd> to find text, pictures and files you copied and paste them at the cursor.
</p>
<p align="center">
  <a href="https://vibecodingworks.github.io/.github/?latest=open-clipboard-for-windows/windows-x64"><strong>Download MSI</strong></a> &nbsp;·&nbsp; <a href="https://vibecodingworks.github.io/.github/?latest=open-clipboard-for-windows/windows-x64-zip">ZIP archive</a> &nbsp;·&nbsp; <a href="https://github.com/vibecodingworks/open-clipboard-for-windows/releases">Notes &amp; checksums</a>
  <br>
  <sub>Latest preview　·　Windows 10 version 1809 or later, x64　·　.NET Framework 4.8</sub>
</p>
<p align="center">
  <a href="README.md">简体中文</a> &nbsp;·&nbsp; <a href="Docs/Guide.en.md">User guide</a> &nbsp;·&nbsp; <a href="Docs/History.md">Earlier versions</a> &nbsp;·&nbsp; <a href="https://github.com/vibecodingworks/open-clipboard">macOS app</a>
</p>

<p align="center">
  <picture>
    <source media="(prefers-reduced-motion: reduce)" srcset="Docs/tour-en-still.png">
    <img src="Docs/tour-en.png" width="760" alt="Open history with Ctrl + Shift + V, search for Lakeside, move down to Lakeside sunset, preview with Space and confirm with Enter">
  </picture>
  <br>
  <sub><a href="Docs/tour-en.png">Watch demo</a> &nbsp;·&nbsp; <a href="Docs/dark.png">Dark mode</a> &nbsp;·&nbsp; <a href="Docs/grid.png">Grid</a> &nbsp;·&nbsp; <a href="Docs/standalone.png">Main window</a> &nbsp;·&nbsp; <a href="Docs/inline-preview.png">Text and images</a></sub>
</p>

## Paste your first clip

1. **Install and launch.** Run the MSI and open **Open Clipboard** from Start. If you prefer the ZIP, extract the entire archive to a new folder and run `OpenClipboard.exe`. The app and installer are unsigned. The release page includes SHA-256 checksums.
2. **Copy two different sentences.** The app starts recording new copies when it launches. To keep the item that was already on the clipboard, use the system tray menu to save it.
3. **Put the cursor where you want the first sentence.** Press **Ctrl + Shift + V** and type a few words from it. You can also search by source app or file name and move through results with **↑ / ↓**.
4. **Check the destination in the footer.** Press **Enter** or double-click to paste. When you open history from Start or the tray, Enter just copies. If the destination changes or permissions block input, check the clipboard before using **Ctrl + V** manually.

**Change the shortcut.** Starting with 0.91.0, **Ctrl + Shift + V** replaces the previous default. Upgrades keep other custom shortcuts. In **Settings → General → Shortcuts & quick paste**, record a combination or pick **Win + Shift + V** or **Win + V** from **Common shortcuts**. If Windows already uses it, your previous binding stays active.

**Upgrading from an earlier release?** Save your edits, quit from the tray or Settings, then run the new MSI. The installer keeps your history and groups in place.

## Use the keyboard

| Task | Default keys |
| --- | --- |
| Read a long note, check an image or inspect a PDF | **Space** to preview, **Esc** to go back |
| Pick a numbered clip | Hold **Alt** to show numbers, then press **1–9** or **0** |
| Copy only or paste plain text | **Ctrl + C** copies. With one item selected in the list, **Ctrl + Shift + Insert** pastes plain text |
| Give a screenshot a searchable title | **Ctrl + T** to rename, **Enter** to save |
| Edit text or mark up an image | **Ctrl + E** to edit, **Ctrl + S** to save |
| Paste several items together | In the list, use **Shift + ↑ / ↓** or **Ctrl + click**, then press **Enter** |
| Organize frequent replies | **Ctrl + P** to pin, **Ctrl + M** to change groups |
| Check your current shortcuts | **F1** includes custom keys and fallbacks for conflicts |

When filling out a form, open the panel from the target app and pin it with the button at the top right. It stays open between pastes. To sort through a collection, press **Ctrl + Shift + Space** for the main window and **Ctrl + B** for the groups sidebar. See the [full user guide](Docs/Guide.en.md) for more.

## Local data and moving between computers

History lives in `%LOCALAPPDATA%\OpenClipboard\Windows` by default. Windows DPAPI protects content, images, sources and settings under your account. Some metadata, including times and sizes, stays visible. Software running as you may be able to read the data. Before copying sensitive information, pause recording from the tray or [exclude an app](Docs/apps.png) in Settings.

- **Back up on this PC.** Use `.ocwin` for the same Windows user profile. You may lose access if you change accounts or reinstall Windows.
- **Move history to or from a Mac.** Import or export an `.ocarchive` in **Settings → Data management**. These archives are **unencrypted**. File clips contain paths only. Keep archives private. See the [transfer guide](Docs/Guide.en.md) and [archive compatibility tests](Tests/Compatibility/README.md).

## Build and report issues

Starting with 0.89.0, this repository hosts Windows development and releases. The [release index](Docs/History.md) links all 96 earlier previews to their downloads and matching source trees.

On x64 Windows with the .NET 10 SDK and PowerShell 7, run this command from the repository root to test the app and build both the MSI and ZIP.

```powershell
.\build.ps1 -Test -Package
```

The [development guide in Chinese](Docs/Development.md) covers isolated tests, screenshots and publishing. When [reporting an issue](https://github.com/vibecodingworks/open-clipboard-for-windows/issues/new), include your Windows version, app version, destination app and steps to reproduce. Please use sample data in place of private clipboard contents.
