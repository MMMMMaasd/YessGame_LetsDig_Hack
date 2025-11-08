#!/bin/bash
echo "Starting Config Export..."
cd "$(dirname "$0")"
python3 config_exporter.py --input ../ConfigTables --output ../Assets/StreamingAssets/Config
if [ $? -ne 0 ]; then
    echo "Export failed! Please check the errors above."
    exit 1
fi
echo "Export completed successfully!"
