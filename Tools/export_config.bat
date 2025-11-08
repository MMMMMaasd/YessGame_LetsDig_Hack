@echo off
echo Starting Config Export...
cd /d "%~dp0"
python config_exporter.py --input ../ConfigTables --output ../Assets/StreamingAssets/Config
if %errorlevel% neq 0 (
    echo Export failed! Please check the errors above.
    pause
    exit /b 1
)
echo Export completed successfully!
pause
