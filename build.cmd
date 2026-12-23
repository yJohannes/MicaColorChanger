@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
"%CSC%" /nologo /target:winexe /optimize+ /win32manifest:app.manifest /win32icon:assets\app.ico /out:MicaColorChanger.exe /lib:"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF" /lib:"%WINDIR%\Microsoft.NET\Framework\v4.0.30319\WPF" /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:WindowsBase.dll /r:PresentationCore.dll /r:System.Xaml.dll src\*.cs
