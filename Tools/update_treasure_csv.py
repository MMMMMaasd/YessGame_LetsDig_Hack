#!/usr/bin/env python3
# -*- coding: utf-8 -*-

import csv
import json
import re

def parse_shape(shape_str):
    """解析Shape字符串，返回坐标列表"""
    try:
        # 移除外层引号
        shape_str = shape_str.strip('"')
        # 解析格式如 "[(0,0),(1,0)]"
        matches = re.findall(r'\((\d+),(\d+)\)', shape_str)
        return [(int(x), int(y)) for x, y in matches]
    except:
        return [(0, 0)]  # 默认单格子

def generate_part_sprite_paths(display_name, shape):
    """根据宝物名称和形状生成PartSpritePaths"""
    if len(shape) <= 1:
        # 单格子宝物
        return f"TreasureParts/{display_name}_part1"
    else:
        # 多格子宝物
        paths = []
        for i in range(len(shape)):
            paths.append(f"TreasureParts/{display_name}_part{i+1}")
        return ";".join(paths)

def update_treasure_csv():
    input_file = "../ConfigTables/Treasure.csv"
    output_file = "../ConfigTables/Treasure_updated.csv"
    
    print("更新Treasure.csv，添加PartSpritePaths...")
    
    with open(input_file, 'r', encoding='utf-8') as infile:
        reader = csv.DictReader(infile)
        
        # 检查是否已经有PartSpritePaths列
        if 'PartSpritePaths' not in reader.fieldnames:
            print("错误：CSV中没有PartSpritePaths列")
            return
        
        rows = []
        for row in reader:
            # 如果PartSpritePaths为空，则生成
            if not row['PartSpritePaths'] or row['PartSpritePaths'].strip() == '':
                display_name = row['DisplayName']
                shape_str = row['Shape']
                shape = parse_shape(shape_str)
                
                part_sprite_paths = generate_part_sprite_paths(display_name, shape)
                row['PartSpritePaths'] = part_sprite_paths
                
                print(f"更新 {display_name}: {len(shape)}个部分 -> {part_sprite_paths}")
            
            rows.append(row)
    
    # 写入更新后的文件
    with open(output_file, 'w', encoding='utf-8', newline='') as outfile:
        if rows:
            fieldnames = rows[0].keys()
            writer = csv.DictWriter(outfile, fieldnames=fieldnames)
            writer.writeheader()
            writer.writerows(rows)
    
    print(f"更新完成！输出文件：{output_file}")
    print("请检查输出文件，如果正确请替换原文件。")

if __name__ == "__main__":
    update_treasure_csv()
