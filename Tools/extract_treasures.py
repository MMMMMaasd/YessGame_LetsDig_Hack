#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
宝物数据提取工具
从Unity Asset文件中提取宝物数据生成CSV
"""

import os
import re
import csv
from pathlib import Path

def parse_unity_asset(file_path):
    """解析Unity Asset文件，提取宝物数据"""
    with open(file_path, 'r', encoding='utf-8') as f:
        content = f.read()
    
    # 提取各个字段
    treasure_data = {}
    
    # 提取Treasure_ID
    treasure_id_match = re.search(r'Treasure_ID:\s*(.+)', content)
    if treasure_id_match:
        treasure_data['Treasure_ID'] = treasure_id_match.group(1).strip()
    
    # 提取treasureName (Unicode格式)
    name_match = re.search(r'treasureName:\s*"([^"]*)"', content)
    if name_match:
        # 处理Unicode转义序列
        name = name_match.group(1)
        # 将\uXXXX格式转换为实际字符
        name = name.encode().decode('unicode_escape')
        treasure_data['treasureName'] = name
    
    # 提取Shape
    shape_match = re.findall(r'\{x:\s*(-?\d+),\s*y:\s*(-?\d+)\}', content)
    if shape_match:
        shape_str = "[" + ",".join([f"({x},{y})" for x, y in shape_match]) + "]"
        treasure_data['Shape'] = shape_str
    
    # 提取PassiveIncome
    income_match = re.search(r'PassiveIncome:\s*([0-9.]+)', content)
    if income_match:
        treasure_data['PassiveIncome'] = float(income_match.group(1))
    
    # 提取Rarity
    rarity_match = re.search(r'Rarity:\s*(\d+)', content)
    if rarity_match:
        rarity_num = int(rarity_match.group(1))
        rarity_names = ['凡品', '下品', '中品', '上品', '极品', '仙品', '完美', '先天', '至宝']
        if rarity_num < len(rarity_names):
            treasure_data['Rarity'] = rarity_names[rarity_num]
        else:
            treasure_data['Rarity'] = '未知'
    
    # 提取BaseValue
    value_match = re.search(r'BaseValue:\s*(\d+)', content)
    if value_match:
        treasure_data['BaseValue'] = int(value_match.group(1))
    
    # 提取RequiredFragments (如果存在)
    fragments_match = re.search(r'RequiredFragments:\s*(\d+)', content)
    if fragments_match:
        treasure_data['RequiredFragments'] = int(fragments_match.group(1))
    else:
        treasure_data['RequiredFragments'] = 20  # 默认值
    
    return treasure_data

def extract_all_treasures():
    """提取所有宝物数据"""
    treasures_dir = Path("../Assets/Resources/Data/Treasures")
    all_treasures = []
    treasure_id = 1001  # 起始ID
    
    if not treasures_dir.exists():
        print(f"宝物目录不存在: {treasures_dir}")
        return []
    
    # 遍历所有宝物文件
    for asset_file in treasures_dir.rglob("*.asset"):
        if asset_file.name.endswith('.meta'):
            continue
            
        try:
            treasure_data = parse_unity_asset(asset_file)
            if treasure_data and 'treasureName' in treasure_data:
                # 添加ID和其他必要字段
                treasure_data['ID'] = treasure_id
                treasure_data['Name'] = treasure_data.get('Treasure_ID', f'Treasure_{treasure_id}')
                treasure_data['DisplayName'] = treasure_data.get('treasureName', '')
                treasure_data['Description'] = f"稀有的{treasure_data.get('Rarity', '未知')}宝物"
                treasure_data['FragmentItemID'] = 12  # 默认使用炫灵魂珠碎片
                
                # 根据宝物名称设置图标路径
                icon_name = treasure_data['DisplayName'].replace(' ', '_').lower()
                treasure_data['IconPath'] = f"Treasures/{icon_name}"
                
                all_treasures.append(treasure_data)
                treasure_id += 1
                print(f"提取宝物: {treasure_data['DisplayName']} (ID: {treasure_data['ID']})")
                
        except Exception as e:
            print(f"解析文件失败 {asset_file}: {e}")
    
    return all_treasures

def write_treasure_csv(treasures, output_path):
    """写入宝物CSV文件"""
    if not treasures:
        print("没有宝物数据可写入")
        return
    
    # CSV字段
    fieldnames = [
        'ID', 'Name', 'DisplayName', 'Description', 'Rarity', 
        'BaseValue', 'PassiveIncome', 'RequiredFragments', 'FragmentItemID',
        'IconPath', 'Shape'
    ]
    
    with open(output_path, 'w', newline='', encoding='utf-8') as csvfile:
        writer = csv.DictWriter(csvfile, fieldnames=fieldnames)
        writer.writeheader()
        
        for treasure in treasures:
            # 只写入存在的字段
            row = {}
            for field in fieldnames:
                row[field] = treasure.get(field, '')
            writer.writerow(row)
    
    print(f"宝物CSV文件已生成: {output_path}")
    print(f"总计 {len(treasures)} 个宝物")

def main():
    print("开始提取宝物数据...")
    
    # 提取所有宝物
    treasures = extract_all_treasures()
    
    if treasures:
        # 按稀有度和名称排序
        rarity_order = {'凡品': 0, '下品': 1, '中品': 2, '上品': 3, '极品': 4, '仙品': 5, '完美': 6, '先天': 7, '至宝': 8}
        treasures.sort(key=lambda x: (rarity_order.get(x.get('Rarity', '未知'), 999), x.get('DisplayName', '')))
        
        # 重新分配ID
        for i, treasure in enumerate(treasures, 1001):
            treasure['ID'] = i
        
        # 写入CSV
        output_path = "../ConfigTables/Treasure.csv"
        write_treasure_csv(treasures, output_path)
    else:
        print("未找到任何宝物数据")

if __name__ == "__main__":
    main()
