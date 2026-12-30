@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "compiler=%windir%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
set "common=/nologo /codepage:65001 /optimize+ /r:Mono.Cecil.dll src\Setup.cs src\Art.cs"
"%compiler%" /target:exe /out:Setup.exe %common% || exit /b 1
"%compiler%" /target:winexe /main:Installer /out:Install.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll %common% src\Installer.cs || exit /b 1
popd
