#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
宝物碎片自动生成脚本
为所有宝物创建对应的碎片物品
"""

import csv
import json
from typing import Dict, List

# 稀有度映射到碎片稀有度
RARITY_TO_FRAGMENT_RARITY = {
    "凡品": "Common",
    "下品": "Rare",
    "中品": "Epic",
    "上品": "Legendary",
    "极品": "Legendary",
    "仙品": "Mythic",
    "完美": "Mythic",
    "先天": "Mythic",
    "至宝": "Mythic"
}

# 稀有度对应的价格
RARITY_PRICES = {
    "凡品": (5, 10),
    "下品": (20, 40),
    "中品": (50, 100),
    "上品": (100, 200),
    "极品": (200, 400),
    "仙品": (300, 600),
    "完美": (400, 800),
    "先天": (500, 1000),
    "至宝": (1000, 2000)
}

def read_csv(filename: str) -> List[Dict]:
    """读取CSV文件"""
    with open(filename, 'r', encoding='utf-8') as f:
        return list(csv.DictReader(f))

def write_csv(filename: str, data: List[Dict], fieldnames: List[str]):
    """写入CSV文件"""
    with open(filename, 'w', encoding='utf-8', newline='') as f:
        writer = csv.DictWriter(f, fieldnames=fieldnames)
        writer.writeheader()
        writer.writerows(data)

def generate_fragment_name(treasure_name: str) -> str:
    """生成碎片名称"""
    return f"{treasure_name}碎片"

def generate_fragment_item_name(treasure_name: str) -> str:
    """生成碎片Item的Name字段（英文）"""
    # 使用拼音或简化名称，这里简化为Fragment_{TreasureID}
    return f"Fragment_{treasure_name}"

def create_fragment_item(treasure_id: int, treasure_name: str, treasure_display_name: str, 
                         rarity: str, required_fragments: int, fragment_item_id: int) -> Dict:
    """创建碎片物品配置"""
    fragment_rarity = RARITY_TO_FRAGMENT_RARITY.get(rarity, "Common")
    sell_price, buy_price = RARITY_PRICES.get(rarity, (10, 20))
    
    # 生成EffectData JSON
    effect_data = {
        "requiredAmount": required_fragments,
        "resultTreasureID": treasure_name,
        "resultName": treasure_display_name
    }
    effect_data_str = json.dumps(effect_data, ensure_ascii=False)
    
    fragment = {
        "ID": str(fragment_item_id),
        "Name": generate_fragment_item_name(treasure_name),
        "DisplayName": generate_fragment_name(treasure_display_name),
        "Description": f"集齐{required_fragments}个合成{rarity}宝物{treasure_display_name}",
        "Type": "Fragment",
        "SubType": "Fragment",
        "Rarity": fragment_rarity,
        "MaxStack": "999",
        "CanUse": "true",
        "UseType": "Synthesis",
        "UseTarget": "SynthesisUI",
        "IconPath": f"{treasure_display_name.lower()}_fragment_icon",
        "SellPrice": str(sell_price),
        "BuyPrice": str(buy_price),
        "EffectValue": "0",
        "EffectData": effect_data_str,
        "ObtainMethods": "挖地获取",
        "ObtainDescription": f"在{rarity}地块挖掘时有概率获得"
    }
    
    return fragment

def main():
    print("="*60)
    print("宝物碎片自动生成脚本")
    print("="*60)
    
    # 读取现有配置
    print("\n📖 读取配置文件...")
    treasures = read_csv('Treasure.csv')
    items = read_csv('Item.csv')
    
    print(f"   - 宝物数量: {len(treasures)}")
    print(f"   - 物品数量: {len(items)}")
    
    # 获取现有碎片ItemID
    existing_fragment_ids = set()
    for item in items:
        if item['Type'] == 'Fragment' and item['SubType'] == 'Fragment':
            existing_fragment_ids.add(int(item['ID']))
    
    print(f"   - 现有碎片数量: {len(existing_fragment_ids)}")
    
    # 分析宝物碎片配置
    treasures_need_fragments = []
    treasures_with_fragments = []
    
    for treasure in treasures:
        treasure_id = int(treasure['ID'])
        fragment_id = int(treasure.get('FragmentItemID', 0))
        
        # 检查是否需要创建碎片
        if fragment_id <= 0:
            # 没有配置碎片
            treasures_need_fragments.append(treasure)
        elif fragment_id == 12:
            # 使用了通用碎片ID 12（炫灵魂珠碎片）
            # 只有炫灵魂珠本身可以用12
            if treasure_id != 1054:
                treasures_need_fragments.append(treasure)
            else:
                treasures_with_fragments.append(treasure)
        elif fragment_id not in existing_fragment_ids:
            # 碎片ID不存在
            treasures_need_fragments.append(treasure)
        else:
            # 已有有效碎片
            treasures_with_fragments.append(treasure)
    
    print(f"\n📊 统计结果:")
    print(f"   ✅ 已有有效碎片的宝物: {len(treasures_with_fragments)}")
    print(f"   ❌ 需要创建碎片的宝物: {len(treasures_need_fragments)}")
    
    if not treasures_need_fragments:
        print("\n✨ 所有宝物都已有碎片配置！")
        return
    
    # 生成新碎片
    print(f"\n🔧 生成新碎片物品...")
    new_fragments = []
    treasure_updates = []
    
    # 从ID 3001开始分配新碎片ID
    next_fragment_id = 3001
    
    for treasure in treasures_need_fragments:
        treasure_id = int(treasure['ID'])
        treasure_name = treasure['Name']
        treasure_display_name = treasure['DisplayName']
        rarity = treasure['Rarity']
        required_fragments = int(treasure['RequiredFragments'])
        
        # 创建碎片
        fragment = create_fragment_item(
            treasure_id=treasure_id,
            treasure_name=treasure_name,
            treasure_display_name=treasure_display_name,
            rarity=rarity,
            required_fragments=required_fragments,
            fragment_item_id=next_fragment_id
        )
        
        new_fragments.append(fragment)
        treasure_updates.append({
            'treasure_id': treasure_id,
            'old_fragment_id': treasure.get('FragmentItemID', '0'),
            'new_fragment_id': next_fragment_id,
            'treasure_name': treasure_display_name
        })
        
        print(f"   ✨ [{next_fragment_id}] {treasure_display_name}碎片 ({rarity})")
        next_fragment_id += 1
    
    # 添加新碎片到items列表
    items.extend(new_fragments)
    
    # 按ID排序
    items.sort(key=lambda x: int(x['ID']))
    
    # 更新Treasure.csv中的FragmentItemID
    print(f"\n📝 更新Treasure.csv...")
    for treasure in treasures:
        treasure_id = int(treasure['ID'])
        for update in treasure_updates:
            if update['treasure_id'] == treasure_id:
                treasure['FragmentItemID'] = str(update['new_fragment_id'])
                print(f"   🔄 宝物 {update['treasure_name']} (ID:{treasure_id}): {update['old_fragment_id']} -> {update['new_fragment_id']}")
                break
    
    # 保存文件
    print(f"\n💾 保存配置文件...")
    
    # 获取字段名
    item_fieldnames = list(items[0].keys())
    treasure_fieldnames = list(treasures[0].keys())
    
    # 写入Item.csv
    write_csv('Item.csv', items, item_fieldnames)
    print(f"   ✅ Item.csv 已更新 (共 {len(items)} 个物品)")
    
    # 写入Treasure.csv
    write_csv('Treasure.csv', treasures, treasure_fieldnames)
    print(f"   ✅ Treasure.csv 已更新 (共 {len(treasures)} 个宝物)")
    
    # 生成备份
    import shutil
    from datetime import datetime
    timestamp = datetime.now().strftime("%Y%m%d_%H%M%S")
    
    shutil.copy('Item.csv', f'Item.csv.backup_{timestamp}')
    shutil.copy('Treasure.csv', f'Treasure.csv.backup_{timestamp}')
    print(f"\n📦 备份文件已创建:")
    print(f"   - Item.csv.backup_{timestamp}")
    print(f"   - Treasure.csv.backup_{timestamp}")
    
    # 生成摘要报告
    print(f"\n" + "="*60)
    print("✅ 碎片生成完成！")
    print("="*60)
    print(f"📊 统计摘要:")
    print(f"   - 新增碎片数量: {len(new_fragments)}")
    print(f"   - 碎片ID范围: 3001 - {next_fragment_id - 1}")
    print(f"   - 更新宝物数量: {len(treasure_updates)}")
    print(f"   - Item.csv 总物品: {len(items)}")
    print(f"   - Treasure.csv 总宝物: {len(treasures)}")
    print("="*60)
    
    # 生成详细报告
    with open('fragment_generation_report.txt', 'w', encoding='utf-8') as f:
        f.write("宝物碎片生成报告\n")
        f.write("="*60 + "\n\n")
        f.write(f"生成时间: {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}\n")
        f.write(f"新增碎片数量: {len(new_fragments)}\n")
        f.write(f"碎片ID范围: 3001 - {next_fragment_id - 1}\n\n")
        f.write("="*60 + "\n")
        f.write("新增碎片清单:\n")
        f.write("="*60 + "\n\n")
        
        for update in treasure_updates:
            f.write(f"宝物ID: {update['treasure_id']:4d} | "
                   f"宝物名称: {update['treasure_name']:12s} | "
                   f"旧碎片ID: {update['old_fragment_id']:4s} -> "
                   f"新碎片ID: {update['new_fragment_id']:4d}\n")
    
    print(f"\n📄 详细报告已保存到: fragment_generation_report.txt")

if __name__ == "__main__":
    try:
        main()
    except Exception as e:
        print(f"\n❌ 错误: {e}")
        import traceback
        traceback.print_exc()

