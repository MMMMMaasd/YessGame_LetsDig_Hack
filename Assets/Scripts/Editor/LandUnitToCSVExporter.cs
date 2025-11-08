using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Text;

/// <summary>
/// LandUnit导出工具 - 将ScriptableObject导出为CSV
/// </summary>
public class LandUnitToCSVExporter : EditorWindow
{
    [MenuItem("Tools/数值母盘/导出LandUnit到CSV")]
    public static void ShowWindow()
    {
        GetWindow<LandUnitToCSVExporter>("LandUnit导出器");
    }

    private string outputFolder = "ConfigTables";
    private string logText = "";

    private void OnGUI()
    {
        GUILayout.Label("LandUnit → CSV 导出工具", EditorStyles.boldLabel);
        GUILayout.Space(10);

        GUILayout.Label("功能：将所有LandUnit.asset导出为CSV");
        GUILayout.Space(10);
        
        outputFolder = EditorGUILayout.TextField("输出文件夹:", outputFolder);
        GUILayout.Space(10);

        if (GUILayout.Button("🚀 导出所有LandUnit到CSV", GUILayout.Height(40)))
        {
            ExportAllLandUnits();
        }

        GUILayout.Space(10);
        
        if (!string.IsNullOrEmpty(logText))
        {
            GUILayout.Label("导出日志:", EditorStyles.boldLabel);
            EditorGUILayout.TextArea(logText, GUILayout.Height(200));
        }
    }

    private void ExportAllLandUnits()
    {
        logText = "";
        Log("开始导出LandUnit...\n");

        // 加载所有LandUnit
        LandUnit[] units = Resources.LoadAll<LandUnit>("Data/LandUnits");
        
        if (units.Length == 0)
        {
            LogError("未找到任何LandUnit文件！");
            return;
        }

        Log($"找到 {units.Length} 个LandUnit\n");

        // 导出到CSV
        ExportLandUnitsCSV(units);

        Log("\n========================================");
        Log($"✅ 导出完成！共处理 {units.Length} 个地块单元");
        Log($"========================================");
        Log($"\n输出文件：{outputFolder}/LandUnit.csv");

        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("导出完成", 
            $"成功导出 {units.Length} 个LandUnit配置到CSV！", "确定");
    }

    private void ExportLandUnitsCSV(LandUnit[] units)
    {
        string path = Path.Combine(outputFolder, "LandUnit.csv");
        
        using (StreamWriter writer = new StreamWriter(path, false, Encoding.UTF8))
        {
            writer.WriteLine("ID,UnitID,UnitName,LayerCount,LayerSpritePaths,IsDiggable,DigCost,Description");
            
            int id = 1;
            foreach (var unit in units)
            {
                // 收集layer sprite路径（转为addressable key）
                List<string> spritePaths = new List<string>();
                for (int i = 0; i < unit.layerSprites.Count; i++)
                {
                    if (unit.layerSprites[i] != null)
                    {
                        // 使用addressable key格式
                        spritePaths.Add($"LandUnitSprites/{unit.unitID}_layer{i+1}");
                    }
                }
                
                string spritePathsStr = string.Join(";", spritePaths);
                
                writer.WriteLine($"{id},{unit.unitID},{EscapeCSV(unit.unitName)},{unit.layerCount},{spritePathsStr},{unit.isDiggable},{unit.digCost},{EscapeCSV(unit.description)}");
                
                Log($"  {unit.unitName} (ID:{unit.unitID}) - {unit.layerCount}层");
                id++;
            }
        }
        
        Log($"\n✅ 导出 LandUnit.csv ({units.Length} 行)");
    }

    private string EscapeCSV(string value)
    {
        if (string.IsNullOrEmpty(value))
            return "";
        
        if (value.Contains(",") || value.Contains("\"") || value.Contains("\n"))
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        
        return value;
    }

    private void Log(string message)
    {
        logText += message + "\n";
        Debug.Log(message);
    }

    private void LogError(string message)
    {
        logText += "❌ " + message + "\n";
        Debug.LogError(message);
    }
}

