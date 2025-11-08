#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""
生成宝物升级配置表
"""

import csv
import os

def generate_levelup_config():
    """生成TreasureLevelUp.csv配置表"""
    output_path = os.path.join('..', 'ConfigTables', 'TreasureLevelUp.csv')
    
    with open(output_path, 'w', newline='', encoding='utf-8') as f:
        writer = csv.writer(f)
        writer.writerow(['ID', 'Level', 'HeartEssenceCost', 'Description'])
        
        for level in range(1, 501):
            # 升级成本公式：基础成本 + 等级增长
            # 1-10级：1-2个
            # 11-50级：逐渐增长到10个
            # 51-100级：逐渐增长到50个
            # 100+级：继续指数增长
            if level <= 10:
                cost = 1 + (level - 1) // 5
            elif level <= 50:
                cost = 2 + (level - 10) // 4
            elif level <= 100:
                cost = 12 + (level - 50) // 2
            elif level <= 200:
                cost = 37 + (level - 100) // 2
            elif level <= 300:
                cost = 87 + (level - 200)
            else:
                cost = 187 + (level - 300) * 2
            
            desc = f'{level}级升级到{level+1}级需要{cost}个淬心髓液'
            writer.writerow([level, level, cost, desc])
    
    print(f'✅ TreasureLevelUp.csv 生成成功！共{500}条配置')
    
    # 打印一些示例数据
    print('\n示例数据：')
    print('等级1: 需要1个淬心髓液')
    print('等级10: 需要2个淬心髓液')
    print('等级50: 需要12个淬心髓液')
    print('等级100: 需要37个淬心髓液')
    print('等级200: 需要87个淬心髓液')
    print('等级300: 需要187个淬心髓液')

if __name__ == '__main__':
    generate_levelup_config()

