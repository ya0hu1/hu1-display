@echo off
setlocal
"%~dp0Hu1.VddPreview.exe" --live
if errorlevel 1 pause
