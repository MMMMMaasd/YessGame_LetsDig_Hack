#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
挖宝乐 - 数值母盘生成器
功能：根据母表参数自动生成所有游戏配置CSV
作者：自动化数值系统
版本：1.0
"""

import csv
import json
import math
import os
from typing import Dict, List, Tuple, Any
from dataclasses import dataclass

# ==================== 数据结构 ====================

@dataclass
class MasterParams:
    """母表参数"""
    # 增长率
    g_price: float = 0.28
    g_exp: float = 0.22
    g_enemy: float = 0.35
    g_merit: float = 0.42
    g_base: float = 0.55
    
    # 基础值
    P0: float = 0
    E0: float = 30
    W0: float = 100
    M0: float = 800
    B0: float = 50
    
    # 曲线强度
    alpha: float = 1.35
    gamma: float = 1.25
    k: float = 0.35
    b_max: float = 0.10
    
    # 系数
    kQualityValue: float = 0.65
    kStamina: float = 0.75
    rho: float = 0.15
    
    # 宝物份额目标
    treasure_shares: Dict[int, float] = None
    
    # 章节倍率
    chapter_multipliers: Dict[int, float] = None
    
    # 对象数量范围
    object_counts: Dict[int, Tuple[int, int]] = None
    
    # 目标KPI
    daily_play_time_min: float = 20
    first_pass_rate: float = 0.65
    rank_up_days: Dict[str, float] = None
    land_buy_days: Dict[str, float] = None
    
    # 经济
    inflation_control: float = 0.95
    
    # 活动
    event_drop_multiplier: float = 1.0
    box_rate_multiplier: float = 1.0

@dataclass
class ItemPoolEntry:
    """物品池条目"""
    tier: int
    item_id: int
    item_name: str
    rarity: str
    utility_weight: float
    min_prob: float
    max_prob: float

@dataclass
class TreasurePoolEntry:
    """宝物池条目"""
    tier: int
    treasure_id: str
    treasure_name: str
    rarity: str
    rarity_weight: float
    base_prob: float

# ==================== 参数加载 ====================

def load_master_params(path: str = "ConfigTables/MasterParams.csv") -> MasterParams:
    """加载母表参数"""
    params = MasterParams()
    params.treasure_shares = {}
    params.chapter_multipliers = {}
    params.object_counts = {}
    params.rank_up_days = {}
    params.land_buy_days = {}
    
    with open(path, 'r', encoding='utf-8') as f:
        reader = csv.DictReader(f)
        for row in reader:
            key = row['ParamKey']
            value = row['ParamValue']
            
            # 增长率
            if key == 'g_price': params.g_price = float(value)
            elif key == 'g_exp': params.g_exp = float(value)
            elif key == 'g_enemy': params.g_enemy = float(value)
            elif key == 'g_merit': params.g_merit = float(value)
            elif key == 'g_base': params.g_base = float(value)
            
            # 基础值
            elif key == 'P0': params.P0 = float(value)
            elif key == 'E0': params.E0 = float(value)
            elif key == 'W0': params.W0 = float(value)
            elif key == 'M0': params.M0 = float(value)
            elif key == 'B0': params.B0 = float(value)
            
            # 曲线强度
            elif key == 'alpha': params.alpha = float(value)
            elif key == 'gamma': params.gamma = float(value)
            elif key == 'k': params.k = float(value)
            elif key == 'b_max': params.b_max = float(value)
            
            # 系数
            elif key == 'kQualityValue': params.kQualityValue = float(value)
            elif key == 'kStamina': params.kStamina = float(value)
            elif key == 'rho': params.rho = float(value)
            
            # 宝物份额
            elif key.startswith('treasureShare_T'):
                tier = int(key.split('_T')[1])
                params.treasure_shares[tier] = float(value)
            
            # 章节倍率
            elif key.startswith('chapterMultiplier_'):
                chapter = int(key.split('_')[1])
                params.chapter_multipliers[chapter] = float(value)
            
            # 对象数量
            elif key.startswith('minObjectCount_T'):
                tier = int(key.split('_T')[1])
                if tier not in params.object_counts:
                    params.object_counts[tier] = [0, 0]
                params.object_counts[tier][0] = int(value)
            elif key.startswith('maxObjectCount_T'):
                tier = int(key.split('_T')[1])
                if tier not in params.object_counts:
                    params.object_counts[tier] = [0, 0]
                params.object_counts[tier][1] = int(value)
            
            # 目标KPI
            elif key == 'dailyPlayTime_min': params.daily_play_time_min = float(value)
            elif key == 'firstPassRate': params.first_pass_rate = float(value)
            elif key.startswith('rankUpDays_'):
                stage = key.split('_')[1]
                params.rank_up_days[stage] = float(value)
            elif key.startswith('landBuyDays_'):
                stage = key.split('_')[1]
                params.land_buy_days[stage] = float(value)
            
            # 经济
            elif key == 'inflationControl': params.inflation_control = float(value)
            
            # 活动
            elif key == 'eventDropMultiplier': params.event_drop_multiplier = float(value)
            elif key == 'boxRateMultiplier': params.box_rate_multiplier = float(value)
    
    return params

def load_item_pools(path: str = "ConfigTables/ItemPools.csv") -> Dict[int, List[ItemPoolEntry]]:
    """加载物品池配置"""
    pools = {}
    
    with open(path, 'r', encoding='utf-8') as f:
        reader = csv.DictReader(f)
        for row in reader:
            tier = int(row['Tier'])
            if tier not in pools:
                pools[tier] = []
            
            pools[tier].append(ItemPoolEntry(
                tier=tier,
                item_id=int(row['ItemID']),
                item_name=row['ItemName'],
                rarity=row['Rarity'],
                utility_weight=float(row['UtilityWeight']),
                min_prob=float(row['MinProb']),
                max_prob=float(row['MaxProb'])
            ))
    
    return pools

def load_treasure_pools(path: str = "ConfigTables/TreasurePools.csv") -> Dict[int, List[TreasurePoolEntry]]:
    """加载宝物池配置"""
    pools = {}
    
    with open(path, 'r', encoding='utf-8') as f:
        reader = csv.DictReader(f)
        for row in reader:
            tier = int(row['Tier'])
            if tier not in pools:
                pools[tier] = []
            
            pools[tier].append(TreasurePoolEntry(
                tier=tier,
                treasure_id=row['TreasureID'],
                treasure_name=row['TreasureName'],
                rarity=row['Rarity'],
                rarity_weight=float(row['RarityWeight']),
                base_prob=float(row['BaseProb'])
            ))
    
    return pools

# ==================== 核心公式 ====================

def calculate_land_price(n: int, chapter: int, params: MasterParams) -> int:
    """计算地块价格"""
    if n == 1:  # 首个地块免费
        return 0
    multiplier = params.chapter_multipliers.get(chapter, 1.0)
    price = params.P0 + 100 * math.pow(1 + params.g_price, n - 1) * multiplier
    return round(price)

def calculate_land_exp(level: int, params: MasterParams) -> int:
    """计算地块升级所需经验"""
    exp = params.E0 * math.pow(1 + params.g_exp, level - 1)
    return round(exp)

def calculate_land_level_bonus(level: int, params: MasterParams) -> float:
    """计算地块等级加成（S曲线接近上限）"""
    bonus = params.b_max * (1 - math.exp(-params.k * (level - 1)))
    return round(bonus, 4)

def calculate_enemy_networth(k: int, chapter: int, params: MasterParams, is_boss: bool = False) -> int:
    """计算敌方身价"""
    multiplier = params.chapter_multipliers.get(chapter, 1.0)
    step_multiplier = 1.5 if is_boss else 1.0
    
    # 章节3开始有台阶
    if chapter >= 3 and k == 1:
        step_multiplier *= 2.0
    
    networth = params.W0 * math.pow(1 + params.g_enemy, k - 1) * multiplier * step_multiplier
    return round(networth)

def calculate_rank_merit(r: int, params: MasterParams) -> int:
    """计算官爵升级所需功德"""
    if r == 1:
        return 0
    merit = params.M0 * math.pow(1 + params.g_merit, r - 1)
    return round(merit)

def calculate_treasure_base_value(rarity_index: int, params: MasterParams) -> int:
    """计算宝物基础身价"""
    value = params.B0 * math.pow(1 + params.g_base, rarity_index)
    return round(value)

def calculate_item_price(item_type: str, effect_value: int, params: MasterParams, avg_treasure_value: float = 1000) -> int:
    """计算物品价格"""
    if item_type == 'spirit_essence':
        # 淬灵髓液：基于品质提升的边际价值
        # 假设平均宝物等级10，品质提升ΔQ带来的价值增量
        delta_value = effect_value * 10 * 10  # Quality * Level * 10
        price = params.kQualityValue * delta_value
        return round(price)
    
    elif item_type == 'stamina':
        # 体力丹：基于单格期望净收益
        expected_gain = avg_treasure_value * 0.05  # 假设5%概率挖到平均宝物
        price = params.kStamina * expected_gain * effect_value
        return round(price)
    
    elif item_type == 'merit':
        # 功德簿：基于加速升官的时间价值（定价极低或0）
        return 0
    
    return 0

# ==================== 概率生成与平衡 ====================

def generate_land_drops(tier: int, params: MasterParams, item_pools: Dict, treasure_pools: Dict) -> Tuple[List, List]:
    """生成地块的掉落配置"""
    treasure_share = params.treasure_shares.get(tier, 0.20)
    item_share = 1.0 - treasure_share
    
    # 获取该档物品和宝物
    items = item_pools.get(tier, [])
    treasures = treasure_pools.get(tier, [])
    
    # 生成宝物概率（按权重分配份额）
    treasure_drops = []
    total_treasure_weight = sum(t.rarity_weight for t in treasures)
    
    if total_treasure_weight > 0:
        for t in treasures:
            # 基准概率 × 份额调整
            prob = (t.rarity_weight / total_treasure_weight) * treasure_share
            # 应用基础概率的影响
            prob = (prob + t.base_prob) / 2  # 混合权重与基础概率
            treasure_drops.append({
                'treasureID': t.treasure_id,
                'probability': round(prob, 4)
            })
    
    # 生成物品概率（按实用性权重分配）
    item_drops = []
    total_item_weight = sum(i.utility_weight for i in items)
    
    if total_item_weight > 0:
        for item in items:
            # 基于权重分配份额
            base_prob = (item.utility_weight / total_item_weight) * item_share
            # 限制在min-max范围内
            prob = max(item.min_prob, min(item.max_prob, base_prob))
            item_drops.append({
                'itemID': item.item_id,
                'probability': round(prob, 4)
            })
    
    # 归一化确保总和=1.0
    total_prob = sum(t['probability'] for t in treasure_drops) + sum(i['probability'] for i in item_drops)
    
    if total_prob > 0:
        for t in treasure_drops:
            t['probability'] = round(t['probability'] / total_prob, 4)
        for i in item_drops:
            i['probability'] = round(i['probability'] / total_prob, 4)
    
    # 微调确保宝物份额接近目标
    actual_treasure_share = sum(t['probability'] for t in treasure_drops)
    if abs(actual_treasure_share - treasure_share) > 0.05 and len(treasure_drops) > 0:
        # 需要调整
        adjustment_factor = treasure_share / max(actual_treasure_share, 0.001)
        for t in treasure_drops:
            t['probability'] *= adjustment_factor
        
        # 重新归一化
        total_prob = sum(t['probability'] for t in treasure_drops) + sum(i['probability'] for i in item_drops)
        for t in treasure_drops:
            t['probability'] = round(t['probability'] / total_prob, 4)
        for i in item_drops:
            i['probability'] = round(i['probability'] / total_prob, 4)
    
    return treasure_drops, item_drops

def generate_land_level_data(max_level: int, params: MasterParams) -> List[Dict]:
    """生成地块等级数据"""
    level_data = []
    
    for level in range(1, max_level + 1):
        required_exp = 0 if level == 1 else calculate_land_exp(level, params)
        level_bonus = calculate_land_level_bonus(level, params)
        
        level_data.append({
            'level': level,
            'requiredExp': required_exp,
            'displayName': f"{level}级地块",
            'levelBonus': level_bonus
        })
    
    return level_data

# ==================== CSV生成器 ====================

def generate_rank_csv(params: MasterParams, output_path: str = "ConfigTables/Rank.csv"):
    """生成Rank.csv"""
    print("📊 生成 Rank.csv...")
    
    # 读取现有Rank.csv获取结构
    existing_ranks = []
    with open(output_path, 'r', encoding='utf-8') as f:
        reader = csv.DictReader(f)
        existing_ranks = list(reader)
    
    # 更新数值
    for i, rank in enumerate(existing_ranks):
        rank_id = i + 1
        
        # 计算功德需求
        required_merit = calculate_rank_merit(rank_id, params)
        rank['RequiredMeritPoints'] = str(required_merit)
        
        # 图纸奖励 = 官爵等级
        # PickaxeReward格式：PickaxeBlueprint:数量
        rank['PickaxeReward'] = f"PickaxeBlueprint:{rank_id}"
        
        print(f"  {rank['DisplayName']} - 功德需求: {required_merit}, 图纸奖励: {rank_id}个")
    
    # 写回文件
    with open(output_path, 'w', encoding='utf-8', newline='') as f:
        fieldnames = existing_ranks[0].keys()
        writer = csv.DictWriter(f, fieldnames=fieldnames)
        writer.writeheader()
        writer.writerows(existing_ranks)
    
    print("✅ Rank.csv 生成完成！\n")

def generate_level_csv(params: MasterParams, output_path: str = "ConfigTables/Level.csv"):
    """生成Level.csv"""
    print("📊 生成 Level.csv...")
    
    # 读取现有Level.csv
    existing_levels = []
    with open(output_path, 'r', encoding='utf-8') as f:
        reader = csv.DictReader(f)
        existing_levels = list(reader)
    
    # 更新敌方身价和奖励
    for level in existing_levels:
        level_id = int(level['ID'])
        chapter = int(level['ChapterNumber'])
        level_num = int(level['LevelNumber'])
        
        # 是否为Boss关卡（每章最后一关）
        is_boss = (level_num == 10)
        
        # 计算敌方身价
        enemy_networth = calculate_enemy_networth(level_id, chapter, params, is_boss)
        level['EnemyNetWorth'] = str(enemy_networth)
        
        # 根据身价反推奖励范围
        gold_min = round(enemy_networth * 0.15)
        gold_max = round(enemy_networth * 0.35)
        
        # 地契奖励（按购买节奏目标）
        deed_base = 1 if chapter <= 2 else (2 if chapter <= 3 else 5)
        deed_range = f"{deed_base}-{deed_base * 2}"
        
        # 功德簿/大功德簿（按升官节奏）
        merit_item = "功德簿" if chapter <= 2 else "大功德簿"
        merit_base = 1 if chapter <= 2 else (2 if chapter <= 3 else 3)
        merit_range = f"{merit_base}-{merit_base + 1}"
        
        # 拜神贴
        worship_base = max(1, chapter - 1)
        worship_range = f"{worship_base}-{worship_base * 2}"
        
        # 组装RewardList和RewardRanges
        level['RewardList'] = f"金币;地契;{merit_item};拜神贴"
        level['RewardRanges'] = f"{gold_min}-{gold_max};{deed_range};{merit_range};{worship_range}"
        
        print(f"  {level['ChapterName']} {level_num}-{level['EnemyName']}: 身价={enemy_networth}, 金币={gold_min}-{gold_max}")
    
    # 写回文件
    with open(output_path, 'w', encoding='utf-8', newline='') as f:
        fieldnames = existing_levels[0].keys()
        writer = csv.DictWriter(f, fieldnames=fieldnames)
        writer.writeheader()
        writer.writerows(existing_levels)
    
    print("✅ Level.csv 生成完成！\n")

def generate_item_csv(params: MasterParams, output_path: str = "ConfigTables/Item.csv"):
    """生成Item.csv（仅更新价格）"""
    print("📊 生成 Item.csv...")
    
    # 读取现有Item.csv
    existing_items = []
    with open(output_path, 'r', encoding='utf-8') as f:
        reader = csv.DictReader(f)
        existing_items = list(reader)
    
    # 更新物品价格
    for item in existing_items:
        item_id = int(item['ID'])
        subtype = item['SubType']
        effect_value = int(item.get('EffectValue', 0))
        
        # 淬灵髓液
        if subtype == 'Enhancement':
            price = calculate_item_price('spirit_essence', effect_value, params)
            item['SellPrice'] = str(price)
            item['BuyPrice'] = str(price * 2)
            print(f"  {item['DisplayName']}: 售价={price}, 购价={price*2}")
        
        # 体力丹
        elif subtype == 'Stamina':
            price = calculate_item_price('stamina', effect_value, params, 800)
            item['SellPrice'] = str(price)
            item['BuyPrice'] = str(price * 2)
            print(f"  {item['DisplayName']}: 售价={price}, 购价={price*2}")
        
        # 功德簿
        elif subtype == 'Rank':
            price = calculate_item_price('merit', effect_value, params)
            item['SellPrice'] = str(price)
            item['BuyPrice'] = str(price)
    
    # 写回文件
    with open(output_path, 'w', encoding='utf-8', newline='') as f:
        fieldnames = existing_items[0].keys()
        writer = csv.DictWriter(f, fieldnames=fieldnames)
        writer.writeheader()
        writer.writerows(existing_items)
    
    print("✅ Item.csv 生成完成！\n")

def generate_global_config_csv(params: MasterParams, output_path: str = "ConfigTables/GlobalConfig.csv"):
    """生成GlobalConfig.csv（添加新参数）"""
    print("📊 更新 GlobalConfig.csv...")
    
    # 读取现有配置
    existing_configs = []
    with open(output_path, 'r', encoding='utf-8') as f:
        reader = csv.DictReader(f)
        existing_configs = list(reader)
    
    # 新参数
    new_params = [
        {"ConfigKey": "TreasureShareSlope", "ConfigValue": "0.08", "Description": "宝物份额递增斜率"},
        {"ConfigKey": "kQualityValue", "ConfigValue": str(params.kQualityValue), "Description": "品质价值定价系数"},
        {"ConfigKey": "kStamina", "ConfigValue": str(params.kStamina), "Description": "体力价值定价系数"},
        {"ConfigKey": "EventDropMultiplier", "ConfigValue": str(params.event_drop_multiplier), "Description": "活动掉落倍率"},
    ]
    
    # 合并（去重）
    existing_keys = {c['ConfigKey'] for c in existing_configs}
    next_id = max(int(c['ID']) for c in existing_configs) + 1
    
    for new_param in new_params:
        if new_param['ConfigKey'] not in existing_keys:
            new_param['ID'] = str(next_id)
            existing_configs.append(new_param)
            next_id += 1
            print(f"  新增参数: {new_param['ConfigKey']} = {new_param['ConfigValue']}")
    
    # 写回文件
    with open(output_path, 'w', encoding='utf-8', newline='') as f:
        fieldnames = ['ID', 'ConfigKey', 'ConfigValue', 'Description']
        writer = csv.DictWriter(f, fieldnames=fieldnames)
        writer.writeheader()
        writer.writerows(existing_configs)
    
    print("✅ GlobalConfig.csv 更新完成！\n")

def generate_land_configs_json(params: MasterParams, item_pools: Dict, treasure_pools: Dict, 
                                output_path: str = "ConfigTables/LandConfigsGenerated.json"):
    """生成地块配置JSON（供手动注入到.asset）"""
    print("📊 生成 LandConfigs JSON...")
    
    land_configs = []  # 🆕 改为数组
    
    # 🆕 自动从文件名推断所有地块（档位按章节-序号自动分配）
    # 规则：L{章节}-{序号}_{名字} → 章节越高档位越高，同章节序号越大档位越高
    land_tier_mapping = {
        # 第1章 (1-5号)
        'Land_1_1_HYTK': 1, 'Land_1_2_SSBY': 1, 'Land_1_3_FQKD': 2, 'Land_1_4_CYDB': 2, 'Land_1_5_JZDJ': 2,
        # 第2章 (1-5号)
        'Land_2_1_FZFX': 3, 'Land_2_2_FYGL': 3, 'Land_2_3_YGFX': 3, 'Land_2_4_LYTJ': 4, 'Land_2_5_YXCS': 4,
        # 第3章 (1-5号)
        'Land_3_1_QSXK': 4, 'Land_3_2_QCZF': 4, 'Land_3_3_TZTJ': 4, 'Land_3_4_QTDJ': 5, 'Land_3_5_TXMK': 5,
        # 第4章 (1-5号)
        'Land_4_1_ZQML': 5, 'Land_4_2_XJTY': 5, 'Land_4_3_YWTT': 5, 'Land_4_4_JDDJ': 6, 'Land_4_5_YFBG': 6,
        # 第5章 (1-5号)
        'Land_5_1_LLCJ': 6, 'Land_5_2_LLHL': 6, 'Land_5_3_SJTY': 6, 'Land_5_4_SJDG': 6, 'Land_5_5_WCBK': 6,
        # 第6章 (1-5号)
        'Land_6_1_BYQM': 6, 'Land_6_2_LJYD': 6, 'Land_6_3_YBCT': 6, 'Land_6_4_LJDG': 6, 'Land_6_5_HLMK': 6,
        # 第7章 (1-5号)
        'Land_7_1_XTGS': 6, 'Land_7_2_LWTJ': 6, 'Land_7_3_XYJT': 6, 'Land_7_4_LLDG': 6, 'Land_7_5_DXBK': 6,
        # 第8章 (1-5号)
        'Land_8_1_YXWY': 6, 'Land_8_2_NGCL': 6, 'Land_8_3_FBDQ': 6, 'Land_8_4_TJMD': 6, 'Land_8_5_JHSC': 6,
    }
    
    for land_id, tier in land_tier_mapping.items():
        treasure_drops, item_drops = generate_land_drops(tier, params, item_pools, treasure_pools)
        level_data = generate_land_level_data(10, params)
        min_obj, max_obj = params.object_counts.get(tier, (1, 2))
        
        land_configs.append({  # 🆕 改为append到数组
            'landID': land_id,
            'tier': tier,
            'minObjectCount': min_obj,
            'maxObjectCount': max_obj,
            'treasureDrops': treasure_drops,
            'itemDrops': item_drops,
            'levelDataList': level_data
        })
        
        treasure_share = sum(t['probability'] for t in treasure_drops)
        print(f"  {land_id} (档位{tier}): 宝物份额={treasure_share:.2%}, 对象数={min_obj}-{max_obj}")
    
    # 🆕 写入JSON（包装为configs数组）
    with open(output_path, 'w', encoding='utf-8') as f:
        json.dump({'configs': land_configs}, f, ensure_ascii=False, indent=2)
    
    print("✅ LandConfigs JSON 生成完成！")
    print(f"   请手动将 {output_path} 中的配置注入到对应的 .asset 文件\n")

# ==================== 校验器 ====================

def validate_probabilities(land_configs: List):
    """校验概率总和"""
    print("🔍 校验概率总和...")
    
    for config in land_configs:
        land_id = config['landID']
        treasure_sum = sum(t['probability'] for t in config['treasureDrops'])
        item_sum = sum(i['probability'] for i in config['itemDrops'])
        total = treasure_sum + item_sum
        
        if abs(total - 1.0) > 0.001:
            print(f"  ❌ {land_id}: 概率总和={total:.4f} (偏差>{0.001})")
        else:
            print(f"  ✅ {land_id}: 概率总和={total:.4f}")
    
    print()

def estimate_kpi(params: MasterParams):
    """估算关键KPI"""
    print("📈 估算关键KPI...")
    
    # 估算升官天数（基于功德簿掉落与副本奖励）
    avg_merit_per_dig = 100 * 0.25  # 假设25%概率掉功德簿(100点)
    avg_merit_per_level = 100  # 假设副本平均奖励
    
    for rank_id in range(2, 6):
        merit_needed = calculate_rank_merit(rank_id, params)
        # 估算：每天20分钟，挖地10次+副本5次
        daily_merit = avg_merit_per_dig * 10 + avg_merit_per_level * 5
        days_needed = merit_needed / max(daily_merit, 1)
        
        print(f"  官爵{rank_id}: 需要功德{merit_needed}, 预计{days_needed:.1f}天")
    
    print()

def simulate_economy(params: MasterParams, iterations: int = 1000):
    """蒙特卡洛模拟经济平衡"""
    print(f"🎲 模拟经济平衡 ({iterations}次采样)...")
    
    total_income = 0
    total_cost = 0
    
    # 模拟挖地产出
    for _ in range(iterations):
        # 假设挖到地契概率20%
        if random.random() < 0.20:
            total_income += 100  # 地契价值（按兑换率）
        
        # 假设挖到金币（宝物）概率15%
        if random.random() < 0.15:
            total_income += 500  # 平均宝物价值
        
        # 消耗：体力、强化等（简化）
        total_cost += 50
    
    ratio = total_income / max(total_cost, 1)
    print(f"  产出/消耗比: {ratio:.2f}")
    print(f"  通胀控制目标: {params.inflation_control:.2f}")
    
    if ratio > params.inflation_control + 0.1:
        print("  ⚠️  警告：可能存在通胀风险，建议降低产出或提高消耗")
    else:
        print("  ✅ 经济平衡良好")
    
    print()

# ==================== 主函数 ====================

def main():
    """主生成流程"""
    print("=" * 60)
    print("🎮 挖宝乐 - 数值母盘自动生成系统")
    print("=" * 60)
    print()
    
    # 加载参数
    print("📖 加载母表参数...")
    params = load_master_params()
    item_pools = load_item_pools()
    treasure_pools = load_treasure_pools()
    print(f"✅ 参数加载完成: {len(item_pools)}档物品池, {len(treasure_pools)}档宝物池\n")
    
    # 生成各CSV
    generate_rank_csv(params)
    generate_level_csv(params)
    generate_item_csv(params)
    generate_global_config_csv(params)
    generate_land_configs_json(params, item_pools, treasure_pools)
    
    # 校验
    with open("ConfigTables/LandConfigsGenerated.json", 'r', encoding='utf-8') as f:
        land_configs_data = json.load(f)
    
    validate_probabilities(land_configs_data['configs'])
    estimate_kpi(params)
    
    # 简化模拟（需要random）
    # simulate_economy(params, 1000)
    
    print("=" * 60)
    print("✅ 所有配置生成完成！")
    print("=" * 60)
    print()
    print("📋 后续步骤：")
    print("1. 将 LandConfigsGenerated.json 中的配置注入到对应的 .asset 文件")
    print("2. 运行 Tools/config_exporter.py 导出JSON供Unity加载")
    print("3. 在Unity中验证所有系统是否正常工作")
    print()

if __name__ == "__main__":
    import random
    main()

