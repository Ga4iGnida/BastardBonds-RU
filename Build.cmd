@echo off
setlocal
set "lib=%~f1\BB_Data\Managed"
if not exist "%lib%\UnityEngine.dll" exit /b 2
pushd "%~dp0" || exit /b 1
set "compiler=%windir%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
call BuildInstaller.cmd || exit /b 1
"%compiler%" /nologo /codepage:65001 /noconfig /nostdlib /target:library /out:BBRussian.dll /r:"%lib%\mscorlib.dll" /r:"%lib%\UnityEngine.dll" src\Russian.cs src\Alphabet.cs src\Display.cs || exit /b 1
popd
