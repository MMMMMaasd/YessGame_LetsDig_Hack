#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
LandConfig转表驱动 - 步骤1：导出现有.asset数据到CSV
使用方法：在Unity中先执行 Tools/数值母盘/导出LandConfig到CSV
然后运行此脚本进行验证和补充
"""

import csv
import os

def verify_and_complete_csvs():
    """验证并补充导出的CSV"""
    print("=" * 60)
    print("🔍 验证LandConfig CSV导出结果")
    print("=" * 60)
    print()
    
    # 检查文件是否存在
    files = [
        'ConfigTables/LandConfig.csv',
        'ConfigTables/LandTreasureDrops.csv',
        'ConfigTables/LandItemDrops.csv',
        'ConfigTables/LandLevelData.csv'
    ]
    
    for file in files:
        if os.path.exists(file):
            with open(file, 'r', encoding='utf-8') as f:
                lines = f.readlines()
                print(f"✅ {file}: {len(lines)-1} 行数据")
        else:
            print(f"❌ {file}: 文件不存在")
    
    print()
    print("📋 下一步:")
    print("1. 确认CSV数据正确")
    print("2. 运行 python3 Tools/config_exporter.py 导出JSON")
    print("3. 修改ConfigManager加载这些CSV")
    print()

if __name__ == "__main__":
    verify_and_complete_csvs()

