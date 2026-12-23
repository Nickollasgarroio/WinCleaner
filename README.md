<p align="center">
  <img src="WinCleaner.png" width="110" alt="WinCleaner icon">
</p>

<h1 align="center">WinCleaner</h1>

<p align="center">
  <b>Free disk space analyzer and cleaner for Windows 10 and 11.</b><br>
  Find the biggest files and folders on any drive in seconds and free up space safely, with everything going to the Recycle Bin.
</p>

<p align="center">
  <a href="https://github.com/Nickollasgarroio/WinCleaner/releases/latest"><img src="https://img.shields.io/github/v/release/Nickollasgarroio/WinCleaner?style=flat-square&label=download" alt="Latest release"></a>
  <a href="https://github.com/Nickollasgarroio/WinCleaner/releases"><img src="https://img.shields.io/github/downloads/Nickollasgarroio/WinCleaner/total?style=flat-square" alt="Downloads"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?style=flat-square&logo=windows" alt="Windows 10 | 11">
  <img src="https://img.shields.io/badge/size-~130%20KB-brightgreen?style=flat-square" alt="Size">
  <img src="https://img.shields.io/badge/install-not%20needed-brightgreen?style=flat-square" alt="Portable">
</p>

<p align="center">
  <a href="https://github.com/Nickollasgarroio/WinCleaner/releases/latest/download/WinCleaner.exe"><b>⬇ Download WinCleaner.exe</b></a>
</p>

<p align="center">
  <img src="docs/screenshots/largest-files.png" alt="WinCleaner showing the largest files on a drive" width="800">
</p>

<p align="center">
  <a href="https://buymeacoffee.com/nickollasgarroio"><img src="https://img.shields.io/badge/Buy%20me%20a%20coffee-FFDD00?style=for-the-badge&logo=buymeacoffee&logoColor=black" alt="Buy me a coffee"></a>
  <a href="https://github.com/Nickollasgarroio"><img src="https://img.shields.io/badge/GitHub-Nickollasgarroio-181717?style=for-the-badge&logo=github" alt="GitHub"></a>
</p>

---

## Why WinCleaner?

Your drive is full and you don't know why. WinCleaner shows you, in a sorted list, exactly which files and folders are eating your disk space: old game installs, huge videos, forgotten ISOs, backups, virtual machines, temp files and caches. Tick what you don't need and send it to the Recycle Bin.

- **Portable:** a single ~130 KB `.exe`. No installer, no ads, no telemetry, no account.
- **Fast:** reads the NTFS Master File Table (MFT) directly, like the fastest disk analyzers.
- **Safe:** Windows and system files are protected, and deletion goes to the Recycle Bin by default.
- **Free and open source** for personal, non-commercial use.

A lightweight, modern alternative to tools like WinDirStat, TreeSize, WizTree and SpaceSniffer.

## Screenshots

| Disk overview | Browse inside folders |
|---|---|
| ![Disk overview with usage chart, largest folders and largest files](docs/screenshots/disk-overview-dark.png) | ![Browsing the contents of a folder sorted by size](docs/screenshots/browse-folders-dark.png) |
| **Largest folders** | **Settings: languages, dark mode, protections** |
| ![List of the largest folders on the drive](docs/screenshots/largest-folders.png) | ![Settings page in dark mode](docs/screenshots/settings-dark.png) |

## Features

- **Largest files and folders** on any drive or folder, with Windows file icons.
- **Fast scanning**
  - **Fast mode (MFT):** as administrator, it reads the NTFS index directly. A whole drive takes seconds.
  - **Parallel mode:** without admin rights, it scans several folders at once and supports very long paths.
- **Filters:** temporary files, cache/temp folders, videos, audio, images, installers and archives, and files not changed in over a year.
- **Browse inside folders:** double-click a folder to see what is in it and pick items to delete.
- **Disk overview:** usage chart plus the largest folders and files of the drive.
- **Safe deletion**
  - Items go to the **Recycle Bin** by default; permanent deletion is optional.
  - Windows folders and system files are **protected**. Turning off a protection requires accepting a risk warning.
  - You can add your own protected paths or name patterns (`*`, `?`).
- **6 languages:** English, Português (Brasil), Español, Русский, 日本語, 中文.
- **Light and dark mode.**
- Right-click menu: open in Explorer, copy path, select all files of a folder, protect, delete.

## Requirements

- Windows 10 or 11.
- .NET Framework 4.x (already included in Windows).

## Download

Get `WinCleaner.exe` from the [Releases](../../releases) page and run it. No installation is needed.

WinCleaner checks for new versions when it opens. Click the version button at the bottom of the window to update or switch to another version; nothing is installed until you confirm.

By default the app asks for administrator permission on launch so it can use fast mode. If you decline, it still works in parallel mode. You can turn this off in **Settings → Scanning**.

> **Windows SmartScreen warning?** The `.exe` is not code-signed, so Windows may show "Windows protected your PC". Click **More info → Run anyway**. The full source code is here, and you can build it yourself (see below).

## FAQ

**How do I find what is taking up space on my C: drive?**
Open WinCleaner, pick the drive and click **Scan**. The **Largest files** and **Largest folders** tabs show the biggest items first. Use **Disk overview** for a summary.

**Is it safe to delete what it shows?**
Only delete what you recognize. Windows folders (Windows, Program Files, ProgramData…) and system files (pagefile.sys, hiberfil.sys…) are protected and can't be selected. Everything goes to the Recycle Bin by default, so you can restore it.

**Why does it ask for administrator rights?**
Fast mode reads the NTFS MFT, which needs admin rights. If you decline, it scans normally in parallel mode. You can turn the prompt off in **Settings → Scanning**.

**Does it send any data anywhere?**
No. Scanning and deleting work fully offline. The app only contacts GitHub to check for new versions when it opens (or when you ask), and to download a version you choose to install. No information about your files is sent.

## Build from source

No Visual Studio needed: the script uses the C# compiler that ships with Windows.

```powershell
.\build.ps1
```

This creates `WinCleaner.exe` in the same folder.

| File | Contents |
|---|---|
| `MainForm.cs` | Main window, pages, scanning and deletion |
| `Core.cs` | Protection rules, UI controls and theme, MFT reader, Windows API calls |
| `Lang.cs` | Settings and translations |
| `Updater.cs` | Update check and installation from GitHub releases |
| `build.ps1` | Build script |

Settings are saved in `settings.ini` and your protected items in `protected.txt`, both next to the `.exe`.

## Safety

WinCleaner deletes files **only when you confirm**. Still, deleted data may not be recoverable, especially with permanent deletion. Check what you selected, and never disable the protection of Windows folders unless you know exactly what you are doing.

## Support

If WinCleaner helped you, consider buying me a coffee:

<a href="https://buymeacoffee.com/nickollasgarroio"><img src="https://img.shields.io/badge/Buy%20me%20a%20coffee-FFDD00?style=for-the-badge&logo=buymeacoffee&logoColor=black" alt="Buy me a coffee"></a>

## License

Free for **non-commercial use**. You may use, modify, fork and share it, as long as you:

- keep the original copyright notice and the [LICENSE](LICENSE);
- keep, visible in the app, the link to [github.com/Nickollasgarroio](https://github.com/Nickollasgarroio) and the Buy Me a Coffee icon with its link;
- do not sell it or use it in a paid product.

Commercial use requires written permission. See [LICENSE](LICENSE) for the full terms.

© 2026 [Nickollasgarroio](https://github.com/Nickollasgarroio)
