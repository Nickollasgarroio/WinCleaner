# WinCleaner - build.ps1: compiles WinCleaner.exe with the C# compiler that ships with Windows (.NET Framework 4).
#
# Copyright (c) 2026 Nickollasgarroio - https://github.com/Nickollasgarroio
# Support the project: https://buymeacoffee.com/nickollasgarroio
#
# License: WinCleaner Non-Commercial License (see the LICENSE file).
# - Free to use, modify, fork and share, for non-commercial purposes only.
# - Selling it, or using it in a paid product or service, requires written permission.
# - Keep this notice and the LICENSE file in every copy and fork.
# - Keep, visible in the app, the GitHub link above and the Buy Me a Coffee icon with its link.
# - Modified versions must say they were changed.
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$src = Get-ChildItem "$PSScriptRoot\*.cs" | ForEach-Object { $_.FullName }
& $csc /nologo /target:winexe /optimize+ /codepage:65001 /out:"$PSScriptRoot\WinCleaner.exe" /win32icon:"$PSScriptRoot\WinCleaner.ico" `
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.VisualBasic.dll /r:System.Core.dll /r:System.Web.Extensions.dll `
  $src
