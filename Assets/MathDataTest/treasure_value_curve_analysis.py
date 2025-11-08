#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
宝物数值曲线分析
随机挑选凡品、极品、先天各1个，生成多维度价值分析表
"""

import csv
import os
import random

# 稀有度对应的配置
RARITY_CONFIG = {
    "凡品": {"base_value": 1000, "level_cap": 200, "quality_cap": 150, "multiplier": 1.0},
    "下品": {"base_value": 2000, "level_cap": 300, "quality_cap": 180, "multiplier": 1.5},
    "中品": {"base_value": 6000, "level_cap": 500, "quality_cap": 200, "multiplier": 2.5},
    "上品": {"base_value": 10000, "level_cap": 800, "quality_cap": 250, "multiplier": 4.0},
    "极品": {"base_value": 15000, "level_cap": 1000, "quality_cap": 300, "multiplier": 7.0},
    "仙品": {"base_value": 23000, "level_cap": 1500, "quality_cap": 400, "multiplier": 12.0},
    "完美": {"base_value": 33000, "level_cap": 2000, "quality_cap": 500, "multiplier": 20.0},
    "先天": {"base_value": 41000, "level_cap": 3000, "quality_cap": 600, "multiplier": 35.0},
    "至宝": {"base_value": 50000, "level_cap": 5000, "quality_cap": 800, "multiplier": 60.0},
}

# MasterParams系统参数（基于新系统）
LEVEL_GROWTH_RATE = 0.004
QUALITY_GROWTH_RATE = 0.003
STAR_GROWTH_RATE = 0.015
DIMINISH_MIN_FACTOR = 0.75
QUALITY_INFLUENCE_ON_LEVEL = 0.0005  # 新增：品质对等级斜率的影响

def get_diminishing_factor(current_value, cap_value):
    """计算递减系数"""
    if cap_value <= 0:
        return 1.0
    ratio = min(current_value / cap_value, 1.0)
    return DIMINISH_MIN_FACTOR + (1.0 - DIMINISH_MIN_FACTOR) * (1.0 - ratio)

def calculate_level_growth(level, quality, rarity_name):
    """计算等级增长（包含品质影响）"""
    config = RARITY_CONFIG[rarity_name]
    level_cap = config["level_cap"]
    
    diminish = get_diminishing_factor(level, level_cap)
    
    # 品质影响等级增长的斜率
    quality_boost = 1.0 + (quality * QUALITY_INFLUENCE_ON_LEVEL)
    
    return level * LEVEL_GROWTH_RATE * diminish * quality_boost

def calculate_quality_growth(quality, rarity_name):
    """计算品质增长"""
    config = RARITY_CONFIG[rarity_name]
    quality_cap = config["quality_cap"]
    
    diminish = get_diminishing_factor(quality, quality_cap)
    return quality * QUALITY_GROWTH_RATE * diminish

def calculate_star_growth(star):
    """计算星级增长"""
    diminish = get_diminishing_factor(star, 20)
    return star * STAR_GROWTH_RATE * diminish

def calculate_synergy_bonus(level, quality, star, rarity_name):
    """计算协同加成"""
    config = RARITY_CONFIG[rarity_name]
    level_cap = config["level_cap"]
    quality_cap = config["quality_cap"]
    
    level_ratio = min(level / level_cap, 1.0) if level_cap > 0 else 0
    quality_ratio = min(quality / quality_cap, 1.0) if quality_cap > 0 else 0
    star_ratio = min(star / 20, 1.0)
    
    avg_ratio = (level_ratio + quality_ratio + star_ratio) / 3.0
    synergy_bonus = avg_ratio * 0.10
    
    return synergy_bonus

def calculate_treasure_value(base_value, level, quality, star, rarity_name):
    """计算宝物价值"""
    level_growth = calculate_level_growth(level, quality, rarity_name)
    quality_growth = calculate_quality_growth(quality, rarity_name)
    star_growth = calculate_star_growth(star)
    synergy = calculate_synergy_bonus(level, quality, star, rarity_name)
    
    total_growth = 1.0 + (level_growth + quality_growth + star_growth) * (1.0 + synergy)
    
    config = RARITY_CONFIG[rarity_name]
    multiplier = config["multiplier"]
    
    final_value = int(base_value * multiplier * total_growth)
    
    return final_value

def read_treasures():
    """读取宝物配置"""
    script_dir = os.path.dirname(os.path.abspath(__file__))
    project_root = os.path.abspath(os.path.join(script_dir, '..', '..'))
    csv_path = os.path.join(project_root, 'ConfigTables', 'Treasure.csv')
    
    treasures = {"凡品": [], "极品": [], "先天": []}
    
    with open(csv_path, 'r', encoding='utf-8') as f:
        reader = csv.DictReader(f)
        for row in reader:
            rarity = row['Rarity']
            if rarity in treasures:
                treasures[rarity].append({
                    'id': row['ID'],
                    'name': row['DisplayName'],
                    'base_value': int(row['BaseValue']),
                    'rarity': rarity
                })
    
    return treasures

def generate_analysis():
    """生成分析报告"""
    print("=" * 80)
    print("宝物数值曲线分析")
    print("=" * 80)
    
    # 读取宝物
    all_treasures = read_treasures()
    
    # 随机选择
    selected = {
        "凡品": random.choice(all_treasures["凡品"]),
        "极品": random.choice(all_treasures["极品"]),
        "先天": random.choice(all_treasures["先天"])
    }
    
    print("\n随机选择的宝物：")
    for rarity, treasure in selected.items():
        print(f"  【{rarity}】{treasure['name']} (ID: {treasure['id']}, BaseValue: {treasure['base_value']:,})")
    
    # 生成详细分析
    script_dir = os.path.dirname(os.path.abspath(__file__))
    report_path = os.path.join(script_dir, '宝物数值曲线分析报告.md')
    csv_path = os.path.join(script_dir, '宝物数值曲线数据.csv')
    
    with open(report_path, 'w', encoding='utf-8') as md, \
         open(csv_path, 'w', newline='', encoding='utf-8') as csv_file:
        
        # 写入Markdown报告头部
        md.write("# 宝物数值曲线分析报告\n\n")
        md.write("## 随机选择的宝物\n\n")
        
        for rarity, treasure in selected.items():
            config = RARITY_CONFIG[rarity]
            md.write(f"### {rarity}：{treasure['name']}\n\n")
            md.write(f"- **ID**: {treasure['id']}\n")
            md.write(f"- **BaseValue**: {treasure['base_value']:,}\n")
            md.write(f"- **等级上限**: {config['level_cap']}\n")
            md.write(f"- **品质上限**: {config['quality_cap']}\n")
            md.write(f"- **稀有度倍率**: {config['multiplier']}x\n\n")
        
        # CSV头部
        csv_writer = csv.writer(csv_file)
        csv_writer.writerow(['稀有度', '宝物名', '等级', '品质', '星级', '价值', '等级增长%', '品质增长%', '星级增长%', '协同加成%'])
        
        # 为每个宝物生成数据
        for rarity, treasure in selected.items():
            md.write(f"\n## {rarity} - {treasure['name']} 数值曲线\n\n")
            
            # 等级阶梯
            level_steps = [1, 10, 20, 30, 50, 100, 150, 200, 300]
            # 品质阶梯
            quality_steps = [1, 50, 100, 150]
            # 星级阶梯
            star_steps = [0, 5, 10, 15, 20]
            
            # 表格1: 等级 vs 品质（星级固定为10）
            md.write("### 表1：等级与品质的影响（星级=10）\n\n")
            md.write("| 等级 \\ 品质 | " + " | ".join([f"{q}" for q in quality_steps]) + " |\n")
            md.write("|" + "---|" * (len(quality_steps) + 1) + "\n")
            
            for level in level_steps:
                config = RARITY_CONFIG[rarity]
                if level > config['level_cap']:
                    continue
                    
                row = f"| {level} |"
                for quality in quality_steps:
                    if quality > config['quality_cap']:
                        row += " - |"
                        continue
                    value = calculate_treasure_value(treasure['base_value'], level, quality, 10, rarity)
                    row += f" {value:,} |"
                    
                    # 写入CSV
                    level_g = calculate_level_growth(level, quality, rarity) * 100
                    quality_g = calculate_quality_growth(quality, rarity) * 100
                    star_g = calculate_star_growth(10) * 100
                    synergy = calculate_synergy_bonus(level, quality, 10, rarity) * 100
                    csv_writer.writerow([rarity, treasure['name'], level, quality, 10, value, 
                                       f"{level_g:.2f}", f"{quality_g:.2f}", f"{star_g:.2f}", f"{synergy:.2f}"])
                
                md.write(row + "\n")
            
            # 表格2: 等级 vs 星级（品质固定为50）
            md.write(f"\n### 表2：等级与星级的影响（品质=50）\n\n")
            md.write("| 等级 \\ 星级 | " + " | ".join([f"{s}★" for s in star_steps]) + " |\n")
            md.write("|" + "---|" * (len(star_steps) + 1) + "\n")
            
            for level in level_steps:
                config = RARITY_CONFIG[rarity]
                if level > config['level_cap']:
                    continue
                    
                row = f"| {level} |"
                for star in star_steps:
                    value = calculate_treasure_value(treasure['base_value'], level, 50, star, rarity)
                    row += f" {value:,} |"
                
                md.write(row + "\n")
            
            # 表格3: 品质 vs 星级（等级固定为100）
            md.write(f"\n### 表3：品质与星级的影响（等级=100）\n\n")
            md.write("| 品质 \\ 星级 | " + " | ".join([f"{s}★" for s in star_steps]) + " |\n")
            md.write("|" + "---|" * (len(star_steps) + 1) + "\n")
            
            for quality in [10, 30, 50, 100, 150]:
                config = RARITY_CONFIG[rarity]
                if quality > config['quality_cap']:
                    continue
                    
                row = f"| {quality} |"
                for star in star_steps:
                    if 100 > config['level_cap']:
                        value = calculate_treasure_value(treasure['base_value'], config['level_cap'], quality, star, rarity)
                    else:
                        value = calculate_treasure_value(treasure['base_value'], 100, quality, star, rarity)
                    row += f" {value:,} |"
                
                md.write(row + "\n")
    
    print(f"\n✅ 分析报告已生成：")
    print(f"   - Markdown: {report_path}")
    print(f"   - CSV数据: {csv_path}")
    print("=" * 80)

if __name__ == "__main__":
    generate_analysis()
