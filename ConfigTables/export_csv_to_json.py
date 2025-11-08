#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
CSV to JSON exporter for Treasure.csv and Item.csv
"""

import csv
import json
import os

def csv_to_json(csv_file, json_file):
    """Convert CSV to JSON"""
    data = []
    
    with open(csv_file, 'r', encoding='utf-8') as f:
        reader = csv.DictReader(f)
        for row in reader:
            # Skip empty rows
            if not any(row.values()):
                continue
            data.append(row)
    
    with open(json_file, 'w', encoding='utf-8') as f:
        json.dump(data, f, ensure_ascii=False, indent=2)
    
    print(f"✅ Exported {len(data)} rows from {csv_file} to {json_file}")

def main():
    script_dir = os.path.dirname(os.path.abspath(__file__))
    
    # Export Treasure.csv
    treasure_csv = os.path.join(script_dir, 'Treasure.csv')
    treasure_json = os.path.join(script_dir, 'Treasure.json')
    if os.path.exists(treasure_csv):
        csv_to_json(treasure_csv, treasure_json)
    else:
        print(f"❌ File not found: {treasure_csv}")
    
    # Export Item.csv
    item_csv = os.path.join(script_dir, 'Item.csv')
    item_json = os.path.join(script_dir, 'Item.json')
    if os.path.exists(item_csv):
        csv_to_json(item_csv, item_json)
    else:
        print(f"❌ File not found: {item_csv}")
    
    # Export YardBuilding.csv
    yardbuilding_csv = os.path.join(script_dir, 'YardBuilding.csv')
    yardbuilding_json = os.path.join(script_dir, 'YardBuilding.json')
    if os.path.exists(yardbuilding_csv):
        csv_to_json(yardbuilding_csv, yardbuilding_json)
    else:
        print(f"❌ File not found: {yardbuilding_csv}")
    
    # Export Rank.csv
    rank_csv = os.path.join(script_dir, 'Rank.csv')
    rank_json = os.path.join(script_dir, 'Rank.json')
    if os.path.exists(rank_csv):
        csv_to_json(rank_csv, rank_json)
    else:
        print(f"❌ File not found: {rank_csv}")
    
    # Export MasterParams.csv to StreamingAssets
    masterparams_csv = os.path.join(script_dir, 'MasterParams.csv')
    masterparams_json = os.path.join(script_dir, '..', 'Assets', 'StreamingAssets', 'Config', 'MasterParams.json')
    if os.path.exists(masterparams_csv):
        # 确保StreamingAssets/Config目录存在
        os.makedirs(os.path.dirname(masterparams_json), exist_ok=True)
        
        # 读取CSV并转换ParamValue为float
        data = []
        with open(masterparams_csv, 'r', encoding='utf-8') as f:
            reader = csv.DictReader(f)
            for row in reader:
                if not any(row.values()):
                    continue
                # 转换ParamValue为float
                try:
                    row['ParamValue'] = float(row['ParamValue'])
                except:
                    pass
                data.append(row)
        
        # 写入JSON
        with open(masterparams_json, 'w', encoding='utf-8') as f:
            json.dump(data, f, ensure_ascii=False, indent=2)
        
        print(f"✅ Exported {len(data)} rows from {masterparams_csv} to {masterparams_json}")
    else:
        print(f"❌ File not found: {masterparams_csv}")

if __name__ == '__main__':
    main()

