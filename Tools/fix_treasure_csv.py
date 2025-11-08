#!/usr/bin/env python3
# -*- coding: utf-8 -*-

import csv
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

def fix_treasure_csv():
    input_file = "../ConfigTables/Treasure.csv"
    output_file = "../ConfigTables/Treasure_fixed.csv"
    
    print("修复Treasure.csv字段错位问题...")
    
    # 读取CSV文件
    with open(input_file, 'r', encoding='utf-8') as infile:
        lines = infile.readlines()
    
    # 检查并修复每一行
    fixed_lines = []
    
    # 添加表头
    header = "ID,Name,DisplayName,Description,Rarity,BaseValue,PassiveIncome,RequiredFragments,FragmentItemID,IconPath,PartSpritePaths,Shape\n"
    fixed_lines.append(header)
    
    for i, line in enumerate(lines[1:], start=2):  # 跳过表头
        line = line.strip()
        if not line:
            continue
            
        # 分割CSV行
        parts = []
        current_part = ""
        in_quotes = False
        
        for char in line:
            if char == '"':
                in_quotes = not in_quotes
                current_part += char
            elif char == ',' and not in_quotes:
                parts.append(current_part)
                current_part = ""
            else:
                current_part += char
        
        # 添加最后一部分
        if current_part:
            parts.append(current_part)
        
        # 检查字段数量
        if len(parts) < 11:
            print(f"第{i}行字段不足: {len(parts)}个字段")
            continue
        
        # 提取各字段
        id_val = parts[0]
        name = parts[1]
        display_name = parts[2]
        description = parts[3]
        rarity = parts[4]
        base_value = parts[5]
        passive_income = parts[6]
        required_fragments = parts[7]
        fragment_item_id = parts[8]
        icon_path = parts[9]
        
        # 检查第11个字段是否是Shape格式（包含坐标）
        field_11 = parts[10] if len(parts) > 10 else ""
        
        if field_11.startswith('"[(') or field_11.startswith('[('):
            # 第11个字段是Shape，说明PartSpritePaths丢失了
            shape_str = field_11
            # 根据Shape生成PartSpritePaths
            shape = parse_shape(shape_str)
            part_sprite_paths = generate_part_sprite_paths(display_name, shape)
            print(f"修复第{i}行 {display_name}: 生成PartSpritePaths = {part_sprite_paths}")
        else:
            # 第11个字段是PartSpritePaths
            part_sprite_paths = field_11
            shape_str = parts[11] if len(parts) > 11 else '"[(0,0)]"'
        
        # 重构CSV行
        fixed_line = f'{id_val},{name},{display_name},{description},{rarity},{base_value},{passive_income},{required_fragments},{fragment_item_id},{icon_path},{part_sprite_paths},{shape_str}\n'
        fixed_lines.append(fixed_line)
    
    # 写入修复后的文件
    with open(output_file, 'w', encoding='utf-8') as outfile:
        outfile.writelines(fixed_lines)
    
    print(f"修复完成！输出文件：{output_file}")
    print(f"共修复 {len(fixed_lines) - 1} 行数据")

if __name__ == "__main__":
    fix_treasure_csv()
