@echo off
setlocal
"%~dp0Hu1.IpadProbe.exe"
set "result=%errorlevel%"
echo.
pause
exit /b %result%
