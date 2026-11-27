@echo off
setlocal
pwsh -NoProfile -ExecutionPolicy Bypass -File "%~dp0mkv2mp4.ps1" %*
set "rc=%ERRORLEVEL%"
echo.
pause
exit /b %rc%
