#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Excel/CSV 配置表导出工具
支持数据校验、类型检查、外键引用检查
导出为 JSON 格式供 Unity 使用
"""

import os
import sys
import json
import csv
import pandas as pd
import argparse
from typing import Dict, List, Any, Optional, Set
from pathlib import Path
import re

class ConfigValidator:
    """配置表数据校验器"""
    
    def __init__(self):
        self.errors = []
        self.warnings = []
        self.foreign_keys = {
            'Building.ProduceResourceID': 'Resource.ID',
            'Equipment.UnlockLevel': 'PlayerLevel.Level',
            'Quest.TargetID': ['Resource.ID', 'Building.ID', 'Equipment.ID'],  # 多表外键
            'DropTable.ItemID': ['Resource.ID', 'Equipment.ID']  # JSON内的外键
        }
        
    def add_error(self, table_name: str, row_index: int, column: str, message: str):
        """添加错误信息"""
        error_msg = f"[ERROR] {table_name} 第{row_index}行 '{column}' 列: {message}"
        self.errors.append(error_msg)
        print(error_msg)
        
    def add_warning(self, table_name: str, row_index: int, column: str, message: str):
        """添加警告信息"""
        warning_msg = f"[WARNING] {table_name} 第{row_index}行 '{column}' 列: {message}"
        self.warnings.append(warning_msg)
        print(warning_msg)
        
    def validate_required_columns(self, df: pd.DataFrame, table_name: str, required_columns: List[str]):
        """校验必填列"""
        missing_columns = [col for col in required_columns if col not in df.columns]
        if missing_columns:
            self.add_error(table_name, 0, "列结构", f"缺少必填列: {missing_columns}")
            return False
        return True
        
    def validate_data_types(self, df: pd.DataFrame, table_name: str, type_definitions: Dict[str, str]):
        """校验数据类型"""
        for column, expected_type in type_definitions.items():
            if column not in df.columns:
                continue
                
            for idx, value in enumerate(df[column], start=2):  # 从第2行开始（跳过表头）
                if pd.isna(value):
                    continue
                    
                try:
                    if expected_type == 'int':
                        int(value)
                    elif expected_type == 'float':
                        float(value)
                    elif expected_type == 'string':
                        str(value)
                    elif expected_type == 'json':
                        if value and value.strip():
                            json.loads(value)
                except (ValueError, json.JSONDecodeError) as e:
                    self.add_error(table_name, idx, column, f"类型错误，期望 {expected_type}，实际值: {value}")
                    
    def validate_required_fields(self, df: pd.DataFrame, table_name: str, required_fields: List[str]):
        """校验必填字段"""
        for column in required_fields:
            if column not in df.columns:
                continue
                
            for idx, value in enumerate(df[column], start=2):
                if pd.isna(value) or (isinstance(value, str) and value.strip() == ''):
                    self.add_error(table_name, idx, column, "必填字段不能为空")
                    
    def validate_unique_fields(self, df: pd.DataFrame, table_name: str, unique_fields: List[str]):
        """校验唯一性字段"""
        for column in unique_fields:
            if column not in df.columns:
                continue
                
            duplicates = df[df.duplicated(subset=[column], keep=False)]
            if not duplicates.empty:
                for idx, row in duplicates.iterrows():
                    self.add_error(table_name, idx + 2, column, f"重复值: {row[column]}")
                    
    def validate_foreign_keys(self, all_tables: Dict[str, pd.DataFrame]):
        """校验外键引用"""
        for fk_definition, ref_table_column in self.foreign_keys.items():
            table_column = fk_definition.split('.')
            if len(table_column) != 2:
                continue
                
            table_name, column_name = table_column
            if table_name not in all_tables:
                continue
                
            df = all_tables[table_name]
            if column_name not in df.columns:
                continue
                
            # 处理多表外键引用
            if isinstance(ref_table_column, list):
                valid_refs = set()
                for ref in ref_table_column:
                    ref_parts = ref.split('.')
                    if len(ref_parts) == 2:
                        ref_table, ref_column = ref_parts
                        if ref_table in all_tables and ref_column in all_tables[ref_table].columns:
                            valid_refs.update(all_tables[ref_table][ref_column].dropna().astype(str))
            else:
                ref_parts = ref_table_column.split('.')
                if len(ref_parts) != 2:
                    continue
                ref_table, ref_column = ref_parts
                
                if ref_table not in all_tables or ref_column not in all_tables[ref_table].columns:
                    continue
                    
                valid_refs = set(all_tables[ref_table][ref_column].dropna().astype(str))
            
            # 检查外键引用
            for idx, value in enumerate(df[column_name], start=2):
                if pd.isna(value) or value == 0:  # 0通常表示无引用
                    continue
                    
                if str(value) not in valid_refs:
                    self.add_error(table_name, idx, column_name, f"外键引用不存在: {value}")
                    
    def validate_json_foreign_keys(self, all_tables: Dict[str, pd.DataFrame]):
        """校验JSON字段内的外键引用"""
        # 校验DropTable中的ItemID引用
        if 'DropTable' in all_tables:
            df = all_tables['DropTable']
            if 'DropItems' in df.columns:
                # 收集所有有效的ItemID
                valid_item_ids = set()
                if 'Resource' in all_tables and 'ID' in all_tables['Resource'].columns:
                    valid_item_ids.update(all_tables['Resource']['ID'].dropna().astype(str))
                if 'Equipment' in all_tables and 'ID' in all_tables['Equipment'].columns:
                    valid_item_ids.update(all_tables['Equipment']['ID'].dropna().astype(str))
                
                for idx, drop_items_json in enumerate(df['DropItems'], start=2):
                    if pd.isna(drop_items_json):
                        continue
                        
                    try:
                        drop_items = json.loads(drop_items_json)
                        if isinstance(drop_items, list):
                            for item in drop_items:
                                if isinstance(item, dict) and 'ItemID' in item:
                                    item_id = str(item['ItemID'])
                                    if item_id not in valid_item_ids:
                                        self.add_error('DropTable', idx, 'DropItems', 
                                                     f"JSON中ItemID引用不存在: {item_id}")
                    except json.JSONDecodeError:
                        # JSON格式错误在类型校验中已经处理
                        pass

class ConfigExporter:
    """配置表导出器"""
    
    def __init__(self, input_dir: str, output_dir: str):
        self.input_dir = Path(input_dir)
        self.output_dir = Path(output_dir)
        self.validator = ConfigValidator()
        
        # 配置表结构定义
        self.table_configs = {
            'Resource': {
                'required_columns': ['ID', 'Name', 'DisplayName', 'Type'],
                'required_fields': ['ID', 'Name', 'DisplayName'],
                'unique_fields': ['ID', 'Name'],
                'type_definitions': {
                    'ID': 'int',
                    'Name': 'string',
                    'DisplayName': 'string',
                    'Description': 'string',
                    'MaxValue': 'int',
                    'InitialValue': 'int',
                    'IconPath': 'string',
                    'Type': 'string'
                }
            },
            'Building': {
                'required_columns': ['ID', 'Name', 'DisplayName', 'Level'],
                'required_fields': ['ID', 'Name', 'DisplayName', 'Level'],
                'unique_fields': ['ID'],
                'type_definitions': {
                    'ID': 'int',
                    'Name': 'string',
                    'DisplayName': 'string',
                    'Description': 'string',
                    'Level': 'int',
                    'CostGold': 'int',
                    'CostWood': 'int',
                    'CostStone': 'int',
                    'CostIron': 'int',
                    'UpgradeTimeSec': 'int',
                    'ProduceResourceID': 'int',
                    'ProduceAmount': 'int',
                    'ProduceIntervalSec': 'int',
                    'UnlockLevel': 'int',
                    'MaxLevel': 'int',
                    'BuildingType': 'string'
                }
            },
            'Equipment': {
                'required_columns': ['ID', 'Name', 'DisplayName', 'Type', 'Rarity'],
                'required_fields': ['ID', 'Name', 'DisplayName', 'Type', 'Rarity'],
                'unique_fields': ['ID'],
                'type_definitions': {
                    'ID': 'int',
                    'Name': 'string',
                    'DisplayName': 'string',
                    'Description': 'string',
                    'Type': 'string',
                    'Rarity': 'string',
                    'Level': 'int',
                    'PriceGold': 'int',
                    'PriceDiamond': 'int',
                    'AttackPower': 'int',
                    'DefensePower': 'int',
                    'SpecialEffect': 'string',
                    'IconPath': 'string',
                    'UnlockLevel': 'int',
                    'EffectValue': 'int'
                }
            },
            'DropTable': {
                'required_columns': ['ID', 'Name', 'DropItems'],
                'required_fields': ['ID', 'Name', 'DropItems'],
                'unique_fields': ['ID'],
                'type_definitions': {
                    'ID': 'int',
                    'Name': 'string',
                    'Description': 'string',
                    'DropItems': 'json',
                    'MinPlayerLevel': 'int',
                    'MaxPlayerLevel': 'int',
                    'LandType': 'string',
                    'Rarity': 'string'
                }
            },
            'Quest': {
                'required_columns': ['ID', 'Name', 'DisplayName', 'Type'],
                'required_fields': ['ID', 'Name', 'DisplayName', 'Type'],
                'unique_fields': ['ID'],
                'type_definitions': {
                    'ID': 'int',
                    'Name': 'string',
                    'DisplayName': 'string',
                    'Description': 'string',
                    'Type': 'string',
                    'TargetType': 'string',
                    'TargetID': 'int',
                    'TargetAmount': 'int',
                    'RewardGold': 'int',
                    'RewardDiamond': 'int',
                    'RewardItems': 'json',
                    'UnlockLevel': 'int',
                    'PrerequisiteQuest': 'int',
                    'IsRepeatable': 'string',
                    'CooldownHours': 'int'
                }
            },
            'PlayerLevel': {
                'required_columns': ['Level', 'RequiredExp'],
                'required_fields': ['Level', 'RequiredExp'],
                'unique_fields': ['Level'],
                'type_definitions': {
                    'Level': 'int',
                    'RequiredExp': 'int',
                    'RewardGold': 'int',
                    'RewardDiamond': 'int',
                    'UnlockFeatures': 'string',
                    'MaxEnergy': 'int',
                    'MaxBuildingSlots': 'int',
                    'DigPowerBonus': 'int'
                }
            },
            'Item': {
                'required_columns': ['ID', 'Name', 'DisplayName', 'Type'],
                'required_fields': ['ID', 'Name', 'DisplayName', 'Type'],
                'unique_fields': ['ID', 'Name'],
                'type_definitions': {
                    'ID': 'int',
                    'Name': 'string',
                    'DisplayName': 'string',
                    'Description': 'string',
                    'Type': 'string',
                    'SubType': 'string',
                    'Rarity': 'string',
                    'MaxStack': 'int',
                    'CanUse': 'string',
                    'UseType': 'string',
                    'UseTarget': 'string',
                    'IconPath': 'string',
                    'SellPrice': 'int',
                    'BuyPrice': 'int',
                    'EffectValue': 'int',
                    'EffectData': 'string',
                    'ObtainMethods': 'string',
                    'ObtainDescription': 'string'
                }
            },
            'Rank': {
                'required_columns': ['ID', 'Name', 'DisplayName'],
                'required_fields': ['ID', 'Name', 'DisplayName'],
                'unique_fields': ['ID', 'Name'],
                'type_definitions': {
                    'ID': 'int',
                    'Name': 'string',
                    'DisplayName': 'string',
                    'Description': 'string',
                    'RequiredMeritPoints': 'int',
                    'RequiredAdventureLevel': 'int',
                    'RequiredItems': 'string',
                    'UnlockedLands': 'string',
                    'PickaxeReward': 'string',
                    'IconPath': 'string',
                    'BackgroundColor': 'string'
                }
            },
            'Treasure': {
                'required_columns': ['ID', 'Name', 'DisplayName', 'Rarity'],
                'required_fields': ['ID', 'Name', 'DisplayName', 'Rarity'],
                'unique_fields': ['ID', 'Name'],
                'type_definitions': {
                    'ID': 'int',
                    'Name': 'string',
                    'DisplayName': 'string',
                    'Description': 'string',
                    'Rarity': 'string',
                    'BaseValue': 'int',
                    'PassiveIncome': 'float',
                    'RequiredFragments': 'int',
                    'FragmentItemID': 'int',
                    'IconPath': 'string',
                    'PartSpritePaths': 'string',
                    'Shape': 'string'
                }
            },
            'YardBuilding': {
                'required_columns': ['ID', 'Name', 'DisplayName', 'Category', 'Width', 'Height'],
                'required_fields': ['ID', 'Name', 'DisplayName', 'Category', 'Width', 'Height'],
                'unique_fields': ['ID', 'Name'],
                'type_definitions': {
                    'ID': 'int',
                    'Name': 'string',
                    'DisplayName': 'string',
                    'Description': 'string',
                    'Category': 'string',
                    'Width': 'int',
                    'Height': 'int',
                    'Rarity': 'string',
                    'Value': 'int',
                    'VisitorBonus': 'int',
                    'BuildCost': 'int',
                    'RequiredItemID': 'int',
                    'RequiredItemCount': 'int',
                    'IconPath': 'string',
                    # 🆕 模拟经营系统字段
                    'BuildingType': 'string',
                    'BaseAttraction': 'float',
                    'MaxLevel': 'int',
                    'UpgradeBaseCost': 'int',
                    'UnlockNetWorth': 'int',
                    'RarityMultiplier': 'float',
                    'NetWorthValue': 'int'
                }
            },
            'LandConfig': {
                'required_columns': ['ID', 'LandID', 'LandName', 'Price', 'CurrencyType'],
                'required_fields': ['ID', 'LandID', 'LandName', 'Price', 'CurrencyType'],
                'unique_fields': ['ID', 'LandID'],
                'type_definitions': {
                    'ID': 'int',
                    'LandID': 'string',
                    'LandName': 'string',
                    'ChapterNumber': 'int',
                    'LandNumber': 'int',
                    'Rows': 'int',
                    'Cols': 'int',
                    'Price': 'int',
                    'CurrencyType': 'string',  # 🆕 货币类型字段
                    'MinObjectCount': 'int',
                    'MaxObjectCount': 'int',
                    'Description': 'string',
                    'IconPath': 'string',
                    'BackgroundPath': 'string',
                    'BaseExpPerDig': 'int',
                    'MaxLevel': 'int',
                    'UseCustomLevelConfig': 'string'
                }
            }
        }
        
    def load_csv_file(self, file_path: Path) -> Optional[pd.DataFrame]:
        """加载CSV文件"""
        try:
            # 尝试不同的编码
            encodings = ['utf-8', 'utf-8-sig', 'gbk', 'gb2312']
            
            for encoding in encodings:
                try:
                    df = pd.read_csv(file_path, encoding=encoding)
                    print(f"成功加载文件: {file_path.name} (编码: {encoding})")
                    return df
                except UnicodeDecodeError:
                    continue
                    
            print(f"[ERROR] 无法读取文件 {file_path.name}，尝试了所有编码方式")
            return None
            
        except Exception as e:
            print(f"[ERROR] 加载文件 {file_path.name} 时出错: {e}")
            return None
            
    def clean_dataframe(self, df: pd.DataFrame) -> pd.DataFrame:
        """清理DataFrame数据"""
        # 移除完全为空的行
        df = df.dropna(how='all')
        
        # 清理字符串字段的前后空格
        string_columns = df.select_dtypes(include=['object']).columns
        for col in string_columns:
            df[col] = df[col].astype(str).str.strip()
            df[col] = df[col].replace('nan', '')  # 将pandas的nan字符串替换为空字符串
            
        return df
        
    def validate_table(self, df: pd.DataFrame, table_name: str) -> bool:
        """校验单个表格"""
        if table_name not in self.table_configs:
            self.validator.add_warning(table_name, 0, "配置", f"未定义的表格类型: {table_name}")
            return True
            
        config = self.table_configs[table_name]
        
        # 校验必填列
        if not self.validator.validate_required_columns(df, table_name, config['required_columns']):
            return False
            
        # 校验数据类型
        self.validator.validate_data_types(df, table_name, config['type_definitions'])
        
        # 校验必填字段
        self.validator.validate_required_fields(df, table_name, config['required_fields'])
        
        # 校验唯一性
        self.validator.validate_unique_fields(df, table_name, config['unique_fields'])
        
        return True
        
    def convert_to_json_format(self, df: pd.DataFrame, table_name: str) -> List[Dict]:
        """转换DataFrame为JSON格式"""
        records = []
        
        for _, row in df.iterrows():
            record = {}
            for column, value in row.items():
                # 处理NaN值
                if pd.isna(value):
                    if column in self.table_configs.get(table_name, {}).get('type_definitions', {}):
                        type_def = self.table_configs[table_name]['type_definitions'][column]
                        if type_def == 'int':
                            record[column] = 0
                        elif type_def == 'float':
                            record[column] = 0.0
                        elif type_def == 'string':
                            record[column] = ""
                        elif type_def == 'json':
                            record[column] = None
                        else:
                            record[column] = None
                    else:
                        record[column] = None
                else:
                    # 处理JSON字段
                    if (column in self.table_configs.get(table_name, {}).get('type_definitions', {}) and 
                        self.table_configs[table_name]['type_definitions'][column] == 'json'):
                        try:
                            record[column] = json.loads(value) if value and value.strip() else None
                        except json.JSONDecodeError:
                            record[column] = value  # 保留原值，错误已在校验中处理
                    else:
                        # 处理布尔值字符串
                        if isinstance(value, str):
                            if value.lower() == 'true':
                                record[column] = True
                            elif value.lower() == 'false':
                                record[column] = False
                            elif value == '':
                                record[column] = None
                            else:
                                record[column] = value
                        else:
                            record[column] = value
                            
            records.append(record)
            
        return records
        
    def export_single_table(self, file_path: Path) -> Optional[Dict]:
        """导出单个表格"""
        table_name = file_path.stem
        print(f"\n处理表格: {table_name}")
        
        # 加载CSV文件
        df = self.load_csv_file(file_path)
        if df is None:
            return None
            
        # 清理数据
        df = self.clean_dataframe(df)
        
        # 校验数据
        if not self.validate_table(df, table_name):
            return None
            
        # 转换为JSON格式
        json_data = self.convert_to_json_format(df, table_name)
        
        return {
            'table_name': table_name,
            'data': json_data,
            'dataframe': df
        }
        
    def export_all_tables(self) -> bool:
        """导出所有表格"""
        print("开始导出配置表...")
        
        # 确保输出目录存在
        self.output_dir.mkdir(parents=True, exist_ok=True)
        
        # 查找所有CSV文件
        csv_files = list(self.input_dir.glob("*.csv"))
        if not csv_files:
            print(f"[ERROR] 在目录 {self.input_dir} 中未找到CSV文件")
            return False
            
        # 加载所有表格
        all_tables = {}
        all_dataframes = {}
        
        for csv_file in csv_files:
            result = self.export_single_table(csv_file)
            if result:
                all_tables[result['table_name']] = result['data']
                all_dataframes[result['table_name']] = result['dataframe']
                
        if not all_tables:
            print("[ERROR] 没有成功加载任何表格")
            return False
            
        # 执行外键校验
        print("\n执行外键校验...")
        self.validator.validate_foreign_keys(all_dataframes)
        self.validator.validate_json_foreign_keys(all_dataframes)
        
        # 检查是否有错误
        if self.validator.errors:
            print(f"\n发现 {len(self.validator.errors)} 个错误:")
            for error in self.validator.errors:
                print(error)
            print("\n导出终止，请修复错误后重试。")
            return False
            
        # 显示警告
        if self.validator.warnings:
            print(f"\n发现 {len(self.validator.warnings)} 个警告:")
            for warning in self.validator.warnings:
                print(warning)
                
        # 导出JSON文件
        print("\n导出JSON文件...")
        exported_files = []
        
        for table_name, data in all_tables.items():
            output_file = self.output_dir / f"{table_name}.json"
            try:
                with open(output_file, 'w', encoding='utf-8') as f:
                    json.dump(data, f, ensure_ascii=False, indent=2)
                print(f"导出成功: {output_file}")
                exported_files.append(table_name)
            except Exception as e:
                print(f"[ERROR] 导出 {table_name}.json 失败: {e}")
                
        # 生成配置索引文件
        config_index = {
            "version": "1.0",
            "export_time": pd.Timestamp.now().strftime("%Y-%m-%d %H:%M:%S"),
            "tables": exported_files,
            "table_info": {}
        }
        
        for table_name in exported_files:
            config_index["table_info"][table_name] = {
                "record_count": len(all_tables[table_name]),
                "file_name": f"{table_name}.json"
            }
            
        index_file = self.output_dir / "ConfigIndex.json"
        with open(index_file, 'w', encoding='utf-8') as f:
            json.dump(config_index, f, ensure_ascii=False, indent=2)
        print(f"配置索引文件: {index_file}")
        
        print(f"\n导出完成! 成功导出 {len(exported_files)} 个配置表")
        return True

def main():
    """主函数"""
    parser = argparse.ArgumentParser(description='Excel/CSV配置表导出工具')
    parser.add_argument('--input', '-i', default='ConfigTables', 
                       help='输入目录 (默认: ConfigTables)')
    parser.add_argument('--output', '-o', default='Assets/StreamingAssets/Config', 
                       help='输出目录 (默认: Assets/StreamingAssets/Config)')
    parser.add_argument('--validate-only', '-v', action='store_true',
                       help='仅执行校验，不导出文件')
    
    args = parser.parse_args()
    
    # 创建导出器
    exporter = ConfigExporter(args.input, args.output)
    
    # 执行导出
    if args.validate_only:
        print("仅执行校验模式...")
        # 这里可以添加仅校验的逻辑
    else:
        success = exporter.export_all_tables()
        sys.exit(0 if success else 1)

if __name__ == "__main__":
    main()
