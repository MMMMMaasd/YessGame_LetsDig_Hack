#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
验证Treasure.csv和Item.csv的完整性
"""

import csv
import json

def verify_treasures():
    """验证Treasure.csv"""
    print("=" * 60)
    print("📊 验证 Treasure.csv")
    print("=" * 60)
    
    with open('Treasure.csv', 'r', encoding='utf-8') as f:
        reader = csv.DictReader(f)
        treasures = list(reader)
    
    print(f"✅ 总宝物数量: {len(treasures)}")
    
    # 检查最新的宝物
    recent_treasures = [
        ('1057', 'T_FangTianHuaJi', '方天画戟'),
        ('1058', 'T_MagicBrush', '绘世灵锋·神笔'),
        ('1059', 'T_QingLongYanYueDao', '青龙偃月刀'),
        ('1060', 'T_PhoenixMirror', '凤御天镜'),
    ]
    
    print("\n🔍 检查最新宝物：")
    for treasure_id, treasure_name, display_name in recent_treasures:
        found = any(t['ID'] == treasure_id and t['Name'] == treasure_name for t in treasures)
        status = "✅" if found else "❌"
        print(f"  {status} {treasure_id} - {treasure_name} ({display_name})")
    
    # 检查IsAnimated和AnimatorPath
    print("\n🎬 检查动画配置：")
    for treasure_id, treasure_name, display_name in recent_treasures:
        t = next((t for t in treasures if t['ID'] == treasure_id), None)
        if t:
            is_animated = t.get('IsAnimated', 'FALSE')
            animator_path = t.get('AnimatorPath', '')
            status = "✅" if is_animated == 'TRUE' and animator_path else "⚠️"
            print(f"  {status} {display_name}: IsAnimated={is_animated}, AnimatorPath={animator_path}")

def verify_items():
    """验证Item.csv"""
    print("\n" + "=" * 60)
    print("📊 验证 Item.csv")
    print("=" * 60)
    
    with open('Item.csv', 'r', encoding='utf-8') as f:
        reader = csv.DictReader(f)
        items = list(reader)
    
    print(f"✅ 总物品数量: {len(items)}")
    
    # 检查灵魄
    print("\n🔍 检查宝物灵魄：")
    essence_ids = [
        ('2057', 'Essence_1057', '方天画戟灵魄'),
        ('2058', 'Essence_1058', '神笔灵魄'),
        ('2059', 'Essence_1059', '青龙偃月刀灵魄'),
        ('2060', 'Essence_1060', '凤御天镜灵魄'),
    ]
    
    for item_id, item_name, display_name in essence_ids:
        found = any(i['ID'] == item_id and i['Name'] == item_name for i in items)
        status = "✅" if found else "❌"
        print(f"  {status} {item_id} - {item_name} ({display_name})")
    
    # 检查碎片
    print("\n🔍 检查宝物碎片：")
    fragment_ids = [
        ('3045', 'Fragment_T_FangTianHuaJi', '方天画戟碎片'),
        ('3046', 'Fragment_T_MagicBrush', '神笔碎片'),
        ('3047', 'Fragment_T_QingLongYanYueDao', '青龙偃月刀碎片'),
        ('3048', 'Fragment_T_PhoenixMirror', '凤御天镜碎片'),
    ]
    
    for item_id, item_name, display_name in fragment_ids:
        found = any(i['ID'] == item_id and i['Name'] == item_name for i in items)
        status = "✅" if found else "❌"
        print(f"  {status} {item_id} - {item_name} ({display_name})")
    
    # 检查IconPath是否包含"Treasures/"
    print("\n🔍 检查IconPath（不应该包含'Treasures/'）：")
    items_with_treasures_prefix = [i for i in items if 'Treasures/' in i.get('IconPath', '')]
    if items_with_treasures_prefix:
        print(f"  ❌ 发现 {len(items_with_treasures_prefix)} 个物品的IconPath包含'Treasures/'前缀")
        for i in items_with_treasures_prefix[:5]:  # 只显示前5个
            print(f"     - {i['ID']}: {i['IconPath']}")
    else:
        print(f"  ✅ 所有物品的IconPath都正确（无'Treasures/'前缀）")

def verify_json_exports():
    """验证JSON导出"""
    print("\n" + "=" * 60)
    print("📊 验证 JSON 导出")
    print("=" * 60)
    
    try:
        with open('Treasure.json', 'r', encoding='utf-8') as f:
            treasures = json.load(f)
        print(f"✅ Treasure.json: {len(treasures)} 个宝物")
        
        # 检查最新宝物
        recent_ids = ['1057', '1058', '1059', '1060']
        found = [t for t in treasures if t['ID'] in recent_ids]
        print(f"   ✅ 包含 {len(found)}/4 个最新宝物")
        
    except FileNotFoundError:
        print("❌ Treasure.json 未找到")
    
    try:
        with open('Item.json', 'r', encoding='utf-8') as f:
            items = json.load(f)
        print(f"✅ Item.json: {len(items)} 个物品")
        
        # 检查最新灵魄和碎片
        recent_ids = ['2057', '2058', '2059', '2060', '3045', '3046', '3047', '3048']
        found = [i for i in items if i['ID'] in recent_ids]
        print(f"   ✅ 包含 {len(found)}/8 个最新灵魄和碎片")
        
    except FileNotFoundError:
        print("❌ Item.json 未找到")

def main():
    print("\n" + "🔧" * 30)
    print("  Merge冲突修复 - CSV数据验证")
    print("🔧" * 30 + "\n")
    
    verify_treasures()
    verify_items()
    verify_json_exports()
    
    print("\n" + "=" * 60)
    print("✅ 验证完成！")
    print("=" * 60 + "\n")

if __name__ == '__main__':
    main()

