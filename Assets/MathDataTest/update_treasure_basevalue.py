#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
更新Treasure.csv的BaseValue
基于裸战力10,148重新设计
"""

import csv
import os

def update_treasure_basevalues():
    """更新Treasure.csv的BaseValue"""
    
    script_dir = os.path.dirname(os.path.abspath(__file__))
    project_root = os.path.abspath(os.path.join(script_dir, '..', '..'))
    csv_path = os.path.join(project_root, 'ConfigTables', 'Treasure.csv')
    
    print("=" * 70)
    print("更新 Treasure.csv BaseValue")
    print("=" * 70)
    
    # 基础设计：对齐裸战力10,148
    # 凡品基准：1,000，至宝：50,000（50倍）
    base_values = {
        "凡品": 1000,     # 1x - 基准
        "下品": 2000,     # 2x
        "中品": 6000,     # 6x - 对齐参考模型
        "上品": 10000,    # 10x
        "极品": 15000,    # 15x
        "仙品": 23000,    # 23x
        "完美": 33000,    # 33x
        "先天": 41000,    # 41x
        "至宝": 50000     # 50x
    }
    
    # 读取CSV
    with open(csv_path, 'r', encoding='utf-8') as f:
        reader = csv.DictReader(f)
        rows = list(reader)
        fieldnames = reader.fieldnames
    
    # 更新BaseValue
    modified_count = 0
    print("\n示例修改：")
    
    for row in rows:
        rarity = row['Rarity']
        old_value = int(row['BaseValue'])
        
        if rarity in base_values:
            new_value = base_values[rarity]
            row['BaseValue'] = str(new_value)
            
            if modified_count < 10:  # 只打印前10个
                print(f"  {row['DisplayName']:<12} ({rarity}): {old_value:>8,} → {new_value:>10,}")
            
            modified_count += 1
    
    # 保存CSV
    with open(csv_path, 'w', newline='', encoding='utf-8') as f:
        writer = csv.DictWriter(f, fieldnames=fieldnames)
        writer.writeheader()
        writer.writerows(rows)
    
    print(f"\n共修改 {modified_count} 个宝物")
    print("\n✅ Treasure.csv BaseValue更新完成！")
    print("=" * 70)
    
    # 显示新的BaseValue设计
    print("\n新的BaseValue设计:")
    for rarity, value in base_values.items():
        print(f"  {rarity}: {value:>10,}")
    
    print("\n说明：")
    print("  - 凡品1,000作为基准（数值更合理）")
    print("  - 中品6,000保持6倍关系")
    print("  - 至宝50,000是凡品的50倍（更合理的差距）")
    print("  - 稀有度倍率平滑递增")

if __name__ == "__main__":
    update_treasure_basevalues()
