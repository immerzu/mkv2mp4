@echo off
start "" pwsh -NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File "%~dp0mkv2mp4-gui.ps1" %*
