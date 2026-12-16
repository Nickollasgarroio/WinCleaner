<p align="center">
  <img src="WinCleaner.png" width="110" alt="WinCleaner icon">
</p>

<h1 align="center">WinCleaner</h1>

<p align="center">
  A fast, free disk cleanup tool for Windows: find the files and folders that take up the most space and delete them safely.
</p>

<p align="center">
  <a href="https://buymeacoffee.com/nickollasgarroio"><img src="https://img.shields.io/badge/Buy%20me%20a%20coffee-FFDD00?style=for-the-badge&logo=buymeacoffee&logoColor=black" alt="Buy me a coffee"></a>
  <a href="https://github.com/Nickollasgarroio"><img src="https://img.shields.io/badge/GitHub-Nickollasgarroio-181717?style=for-the-badge&logo=github" alt="GitHub"></a>
</p>

---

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

By default the app asks for administrator permission on launch so it can use fast mode. If you decline, it still works in parallel mode. You can turn this off in **Settings → Scanning**.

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
