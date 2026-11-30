@echo off
setlocal
"%~dp0Hu1.VddPreview.exe" --compact
if errorlevel 1 pause
