#!/bin/bash
# 挖宝乐 - 一键生成所有游戏配置
# 使用方法: ./Tools/一键生成所有配置.sh

echo "=========================================="
echo "🎮 挖宝乐 - 数值母盘自动生成系统"
echo "=========================================="
echo ""

# 切换到项目根目录
cd "$(dirname "$0")/.."

echo "📖 步骤1: 生成配置文件..."
python3 Tools/master_config_generator.py

if [ $? -ne 0 ]; then
    echo "❌ 生成失败！"
    exit 1
fi

echo ""
echo "📖 步骤2: 导出JSON供Unity加载..."
python3 Tools/config_exporter.py

if [ $? -ne 0 ]; then
    echo "❌ 导出失败！"
    exit 1
fi

echo ""
echo "=========================================="
echo "✅ 所有配置生成完成！"
echo "=========================================="
echo ""
echo "📋 后续步骤："
echo "1. 在Unity中打开 Tools → 数值母盘 → 注入地块配置"
echo "2. 点击'一键注入所有地块配置'按钮"
echo "3. 运行游戏验证所有系统"
echo ""

