@echo off
cd /d "%~dp0"
if not exist ".venv\Scripts\python.exe" (
  echo Poco Python environment is missing. Build the .venv first.
  pause
  exit /b 1
)
".venv\Scripts\python.exe" "poco_start.py" --spotify-setup
pause
