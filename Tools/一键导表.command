#!/bin/bash
cd "$(dirname "$0")"
echo "开始导出配置表..."
python3 config_exporter.py --input ../ConfigTables --output ../Assets/StreamingAssets/Config
if [ $? -eq 0 ]; then
    echo "✅ 导表成功！"
else
    echo "❌ 导表失败！"
fi
echo "按任意键关闭..."
read -n 1
