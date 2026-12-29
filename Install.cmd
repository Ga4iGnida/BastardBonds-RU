@echo off
setlocal
set "game=%~f1"
if not defined game set "game=%~dp0.."
pushd "%~dp0" || exit /b 1
Setup.exe "%game%" install
set "result=%errorlevel%"
popd
if not defined BBRU_BATCH pause
exit /b %result%
