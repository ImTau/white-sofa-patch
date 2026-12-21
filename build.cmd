@echo off
setlocal DisableDelayedExpansion
cd /d "%~dp0" || exit /b 1
set "FX=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%FX%\csc.exe" exit /b 2
if not exist "out" mkdir "out" || exit /b 3
"%FX%\csc.exe" /nologo /noconfig /nostdlib+ /optimize+ /debug- /platform:anycpu /target:winexe /out:out\WhiteSofaPatch.exe /r:"%FX%\mscorlib.dll" /r:"%FX%\System.dll" /r:"%FX%\System.Core.dll" /r:"%FX%\System.Drawing.dll" /r:"%FX%\System.Windows.Forms.dll" src\Intro.cs src\Patch.cs src\Program.cs
exit /b %errorlevel%
