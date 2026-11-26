@echo off
setlocal
cd /d "%~dp0"
if not exist "Library\MissionControlEnv\Scripts\python.exe" (
  python -m venv Library\MissionControlEnv || goto failed
)
Library\MissionControlEnv\Scripts\python.exe -c "import Adafruit_IO" 2>nul || Library\MissionControlEnv\Scripts\python.exe -m pip install adafruit-io==3.0.0 || goto failed
Library\MissionControlEnv\Scripts\python.exe Tools\MissionControl\bridge.py
:failed
pause
