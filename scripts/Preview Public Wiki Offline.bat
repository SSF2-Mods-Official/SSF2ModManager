@echo off
cd /d "%~dp0.."
:build
echo.
echo Building the public wiki offline (nothing is pushed to GitHub)...
powershell -NoProfile -ExecutionPolicy Bypass -File "wiki\_static\build-docs.ps1"
if errorlevel 1 (
  echo.
  echo Wiki build failed. Fix the error above and press any key to retry.
  pause
  goto build
)
echo.
echo Opening offline preview in your browser...
start "" "%~dp0..\wiki\_static\index.html"
echo.
echo Edit any .md file in wiki\Start Here\ or wiki\Mod Manager Features\,
echo then press ENTER here to rebuild and refresh (or close this window when done).
pause >nul
goto build
