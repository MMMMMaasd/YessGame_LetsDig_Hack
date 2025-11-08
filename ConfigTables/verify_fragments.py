#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""验证所有宝物是否都有碎片"""

import csv

# 读取宝物配置
with open('Treasure.csv', 'r', encoding='utf-8') as f:
    treasures = list(csv.DictReader(f))

# 读取物品配置
with open('Item.csv', 'r', encoding='utf-8') as f:
    items = list(csv.DictReader(f))

print("="*60)
print("宝物碎片配置验证报告")
print("="*60)

# 统计
total_treasures = len(treasures)
treasures_with_fragments = 0
treasures_without_fragments = 0
missing_fragments = []

# 获取所有存在的碎片ItemID
existing_item_ids = {int(item['ID']) for item in items}

for treasure in treasures:
    treasure_id = int(treasure['ID'])
    treasure_name = treasure['DisplayName']
    fragment_id = int(treasure.get('FragmentItemID', 0))
    
    if fragment_id > 0:
        if fragment_id in existing_item_ids:
            treasures_with_fragments += 1
        else:
            treasures_without_fragments += 1
            missing_fragments.append({
                'treasure_id': treasure_id,
                'treasure_name': treasure_name,
                'fragment_id': fragment_id
            })
    else:
        treasures_without_fragments += 1
        missing_fragments.append({
            'treasure_id': treasure_id,
            'treasure_name': treasure_name,
            'fragment_id': 0
        })

print(f"\n📊 统计结果:")
print(f"   - 宝物总数: {total_treasures}")
print(f"   - 已有有效碎片的宝物: {treasures_with_fragments}")
print(f"   - 缺少碎片的宝物: {treasures_without_fragments}")
print(f"   - 完整率: {treasures_with_fragments/total_treasures*100:.1f}%")

if missing_fragments:
    print(f"\n❌ 缺少碎片的宝物清单:")
    for item in missing_fragments:
        print(f"   - 宝物ID: {item['treasure_id']:4d} | "
              f"宝物名称: {item['treasure_name']:12s} | "
              f"碎片ID: {item['fragment_id']}")
else:
    print(f"\n✅ 所有宝物都已配置有效碎片！")

# 统计碎片物品
fragment_items = [item for item in items if item['Type'] == 'Fragment' and item['SubType'] == 'Fragment']
print(f"\n📦 碎片物品统计:")
print(f"   - 碎片物品总数: {len(fragment_items)}")
print(f"   - Item.csv总物品数: {len(items)}")

print("="*60)

