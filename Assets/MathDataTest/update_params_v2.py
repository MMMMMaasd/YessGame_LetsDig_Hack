#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
更新MasterParams.json - 添加品质影响等级的参数
"""

import json
import os
import shutil

def update_master_params():
    """更新MasterParams.json"""
    
    script_dir = os.path.dirname(os.path.abspath(__file__))
    project_root = os.path.abspath(os.path.join(script_dir, '..', '..'))
    json_path = os.path.join(project_root, 'Assets', 'StreamingAssets', 'Config', 'MasterParams.json')
    
    print("=" * 70)
    print("更新 MasterParams.json")
    print("=" * 70)
    
    # 读取现有配置
    with open(json_path, 'r', encoding='utf-8') as f:
        params = json.load(f)
    
    # 检查是否已存在qualityInfluenceOnLevel参数
    has_param = False
    for param in params:
        if param['ParamKey'] == 'qualityInfluenceOnLevel':
            has_param = True
            print(f"✓ 参数 qualityInfluenceOnLevel 已存在，当前值: {param['ParamValue']}")
            break
    
    # 如果不存在，添加新参数
    if not has_param:
        new_param = {
            "Category": "TreasureValueFormula",
            "ParamKey": "qualityInfluenceOnLevel",
            "ParamValue": 0.0005,
            "Description": "品质对等级增长率的影响系数（保守值）",
            "Formula": "effectiveGrowthRate = baseGrowthRate × (1 + quality × influence)"
        }
        
        # 找到TreasureValueFormula类别的位置，插入新参数
        insert_index = None
        for i, param in enumerate(params):
            if param['Category'] == 'TreasureValueFormula' and param['ParamKey'] == 'levelGrowthRate':
                insert_index = i + 1
                break
        
        if insert_index:
            params.insert(insert_index, new_param)
        else:
            params.append(new_param)
        
        print(f"✓ 添加新参数: qualityInfluenceOnLevel = {new_param['ParamValue']}")
    
    # 保存修改
    with open(json_path, 'w', encoding='utf-8') as f:
        json.dump(params, f, indent=2, ensure_ascii=False)
    
    print("\n✅ MasterParams.json 更新完成！")
    print("=" * 70)
    
    # 显示影响预览
    print("\n品质影响预览:")
    print("  品质10: 斜率加成 = 1.005x")
    print("  品质30: 斜率加成 = 1.015x")
    print("  品质64: 斜率加成 = 1.032x （参考模型）")
    print("  品质74: 斜率加成 = 1.037x")
    print("\n说明：品质64→74时，斜率仅提升0.5%，非常保守！")

if __name__ == "__main__":
    update_master_params()
