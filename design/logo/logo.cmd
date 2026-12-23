@echo off
rem Draws final.png and concepts.png here, and app.ico (the exe's icon) in the repo root,
rem from src\Icons.cs (the real logo) and Logo.cs (the concepts). Run build.cmd afterwards.
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
set "OUT=%TEMP%\MicaColorChangerLogo.exe"
"%CSC%" /nologo /nowarn:649 /out:"%OUT%" /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll Logo.cs ..\..\src\Icons.cs ..\..\src\Draw.cs ..\..\src\Text.cs ..\..\src\Theme.cs ..\..\src\Native.cs || exit /b 1
"%OUT%" .
del "%OUT%"
