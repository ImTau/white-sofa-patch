@echo off
setlocal DisableDelayedExpansion
cd /d "%~dp0.." || exit /b 1
set "FX=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319"
if not exist out mkdir out || exit /b 2
"%FX%\csc.exe" /nologo /noconfig /nostdlib+ /debug- /main:WhiteSofa.Checks /target:exe /out:out\Checks.exe /r:"%FX%\mscorlib.dll" /r:"%FX%\System.dll" /r:"%FX%\System.Core.dll" /r:"%FX%\System.Drawing.dll" /r:"%FX%\System.Windows.Forms.dll" src\Intro.cs src\Patch.cs src\Program.cs tests\Checks.cs
if errorlevel 1 exit /b 1
out\Checks.exe "%~1"
exit /b %errorlevel%
