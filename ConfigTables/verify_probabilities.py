#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
地块掉落概率验证脚本
用于检查每个地块的掉落概率总和是否为1.0（100%）
"""

import csv
from collections import defaultdict
from typing import Dict, List

def verify_land_drops(csv_file: str = "LandItemDrops_新设计.csv") -> None:
    """
    验证地块掉落概率
    
    Args:
        csv_file: CSV文件路径
    """
    print("=" * 80)
    print("🔍 地块掉落概率验证工具")
    print("=" * 80)
    print()
    
    # 读取CSV并统计每个地块的概率总和
    land_probabilities: Dict[str, List[tuple]] = defaultdict(list)
    
    with open(csv_file, 'r', encoding='utf-8') as f:
        reader = csv.DictReader(f)
        for row in reader:
            # 跳过注释行
            if row['ID'].startswith('#'):
                continue
            
            land_id = row['LandID']
            try:
                probability = float(row['Probability'])
                item_id = row['ItemID']
                description = row.get('说明', '')
                
                land_probabilities[land_id].append((item_id, probability, description))
            except (ValueError, KeyError):
                # 跳过无效行
                continue
    
    print(f"📊 共检测到 {len(land_probabilities)} 个地块的掉落配置\n")
    
    # 验证每个地块
    all_valid = True
    issues = []
    
    for land_id, drops in sorted(land_probabilities.items()):
        total_prob = sum(prob for _, prob, _ in drops)
        is_valid = abs(total_prob - 1.0) < 0.0001  # 允许浮点误差
        
        status = "✅" if is_valid else "❌"
        print(f"{status} {land_id}: 概率总和 = {total_prob:.4f} ({len(drops)}个掉落项)")
        
        if not is_valid:
            all_valid = False
            diff = total_prob - 1.0
            issues.append((land_id, total_prob, diff))
            print(f"   ⚠️  差值: {diff:+.4f} (需要调整)")
            
            # 打印该地块的所有掉落
            print("   掉落详情:")
            for item_id, prob, desc in drops:
                print(f"      - ItemID {item_id}: {prob:.4f} ({prob*100:.2f}%) - {desc}")
        
        print()
    
    # 总结
    print("=" * 80)
    if all_valid:
        print("✅✅✅ 所有地块概率配置正确！可以直接使用！")
    else:
        print("❌❌❌ 发现概率配置问题！需要修正以下地块：")
        print()
        for land_id, total, diff in issues:
            print(f"  • {land_id}: 总和={total:.4f}, 差值={diff:+.4f}")
            if diff > 0:
                print(f"    → 建议：减少某些项的概率，总共减少 {abs(diff):.4f}")
            else:
                print(f"    → 建议：增加某些项的概率，总共增加 {abs(diff):.4f}")
            print()
    print("=" * 80)
    
    # 统计信息
    print("\n📈 统计信息：")
    total_drops = sum(len(drops) for drops in land_probabilities.values())
    avg_drops = total_drops / len(land_probabilities) if land_probabilities else 0
    print(f"  • 总掉落项数：{total_drops}")
    print(f"  • 平均每地块：{avg_drops:.1f} 个掉落项")
    print()

def analyze_item_distribution(csv_file: str = "LandItemDrops_新设计.csv") -> None:
    """
    分析物品分布
    """
    print("\n" + "=" * 80)
    print("📦 物品掉落分布分析")
    print("=" * 80)
    print()
    
    # 统计每个物品出现在多少个地块中
    item_lands: Dict[str, List[tuple]] = defaultdict(list)
    
    with open(csv_file, 'r', encoding='utf-8') as f:
        reader = csv.DictReader(f)
        for row in reader:
            if row['ID'].startswith('#'):
                continue
            
            try:
                land_id = row['LandID']
                item_id = row['ItemID']
                probability = float(row['Probability'])
                description = row.get('说明', '')
                
                item_lands[item_id].append((land_id, probability, description))
            except (ValueError, KeyError):
                continue
    
    print(f"📦 共有 {len(item_lands)} 种不同的物品\n")
    
    # 按物品ID排序
    for item_id, lands in sorted(item_lands.items(), key=lambda x: int(x[0])):
        desc = lands[0][2] if lands else ''
        print(f"物品 {item_id} ({desc}):")
        print(f"  出现在 {len(lands)} 个地块中:")
        for land_id, prob, _ in lands:
            print(f"    - {land_id}: {prob:.4f} ({prob*100:.2f}%)")
        print()

if __name__ == "__main__":
    import sys
    
    csv_file = "LandItemDrops_新设计.csv"
    if len(sys.argv) > 1:
        csv_file = sys.argv[1]
    
    try:
        verify_land_drops(csv_file)
        
        # 询问是否显示详细物品分布
        # response = input("\n是否显示详细物品分布分析？(y/n): ")
        # if response.lower() == 'y':
        #     analyze_item_distribution(csv_file)
    except FileNotFoundError:
        print(f"❌ 错误：找不到文件 {csv_file}")
        print(f"请确保文件在当前目录：{sys.argv[0]}")
    except Exception as e:
        print(f"❌ 错误：{e}")
        import traceback
        traceback.print_exc()

