using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;

public class TreasureAddressableHelper : EditorWindow
{
    [MenuItem("Tools/宝物图片Addressables助手")]
    public static void ShowWindow()
    {
        GetWindow<TreasureAddressableHelper>("宝物图片Addressables助手");
    }

    private Vector2 scrollPosition;

    private void OnGUI()
    {
        EditorGUILayout.LabelField("宝物图片Addressables配置助手", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        EditorGUILayout.HelpBox(
            "此工具帮助您配置宝物图片的Addressables设置：\n" +
            "1. 扫描现有的Treasure ScriptableObjects\n" +
            "2. 找到它们使用的图片文件\n" +
            "3. 提供Addressables配置建议", 
            MessageType.Info);

        EditorGUILayout.Space();

        if (GUILayout.Button("扫描宝物图片映射关系"))
        {
            ScanTreasureImageMappings();
        }

        if (GUILayout.Button("创建Addressables目录结构"))
        {
            CreateAddressableDirectories();
        }

        if (GUILayout.Button("生成图片复制脚本"))
        {
            GenerateCopyScript();
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("扫描结果:", EditorStyles.boldLabel);
        
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
        // 这里会显示扫描结果
        EditorGUILayout.EndScrollView();
    }

    private void ScanTreasureImageMappings()
    {
        Debug.Log("=== 扫描宝物图片映射关系 ===");

        // 查找所有Treasure ScriptableObjects
        string[] guids = AssetDatabase.FindAssets("t:Treasure");
        Dictionary<string, TreasureImageInfo> treasureImages = new Dictionary<string, TreasureImageInfo>();

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Treasure treasure = AssetDatabase.LoadAssetAtPath<Treasure>(path);

            if (treasure != null)
            {
                var imageInfo = new TreasureImageInfo
                {
                    treasureName = treasure.treasureName,
                    treasureID = treasure.Treasure_ID,
                    fullSprite = treasure.FullSprite,
                    partSprites = treasure.PartSprites,
                    shape = treasure.Shape
                };

                treasureImages[treasure.Treasure_ID] = imageInfo;

                // 输出映射信息
                Debug.Log($"宝物: {treasure.treasureName} (ID: {treasure.Treasure_ID})");
                
                if (treasure.FullSprite != null)
                {
                    string spritePath = AssetDatabase.GetAssetPath(treasure.FullSprite);
                    Debug.Log($"  完整精灵: {spritePath}");
                }

                if (treasure.PartSprites != null && treasure.PartSprites.Count > 0)
                {
                    Debug.Log($"  部分精灵数量: {treasure.PartSprites.Count}");
                    for (int i = 0; i < treasure.PartSprites.Count; i++)
                    {
                        if (treasure.PartSprites[i] != null)
                        {
                            string partPath = AssetDatabase.GetAssetPath(treasure.PartSprites[i]);
                            Debug.Log($"    Part {i + 1}: {partPath}");
                        }
                    }
                }

                Debug.Log($"  形状: [{string.Join(", ", treasure.Shape)}]");
                Debug.Log("---");
            }
        }

        // 生成配置建议
        GenerateAddressableConfigSuggestions(treasureImages);
    }

    private void CreateAddressableDirectories()
    {
        string basePath = "Assets/AddressableAssets";
        
        // 创建基础目录
        if (!AssetDatabase.IsValidFolder(basePath))
        {
            AssetDatabase.CreateFolder("Assets", "AddressableAssets");
        }

        // 创建宝物相关目录
        string[] directories = {
            "Treasures",
            "TreasureParts", 
            "TreasureFullSprites"
        };

        foreach (string dir in directories)
        {
            string fullPath = $"{basePath}/{dir}";
            if (!AssetDatabase.IsValidFolder(fullPath))
            {
                AssetDatabase.CreateFolder(basePath, dir);
                Debug.Log($"创建目录: {fullPath}");
            }
        }

        AssetDatabase.Refresh();
        Debug.Log("Addressables目录结构创建完成！");
    }

    private void GenerateAddressableConfigSuggestions(Dictionary<string, TreasureImageInfo> treasureImages)
    {
        Debug.Log("=== Addressables配置建议 ===");

        foreach (var kvp in treasureImages)
        {
            var imageInfo = kvp.Value;
            Debug.Log($"宝物: {imageInfo.treasureName}");
            
            // CSV中的IconPath建议
            Debug.Log($"  CSV IconPath建议: Treasures/{imageInfo.treasureName}");
            
            // Addressables Address建议
            Debug.Log($"  Addressables Address: Treasures/{imageInfo.treasureName}");
            
            if (imageInfo.partSprites != null && imageInfo.partSprites.Count > 1)
            {
                for (int i = 0; i < imageInfo.partSprites.Count; i++)
                {
                    Debug.Log($"  Part {i + 1} Address: TreasureParts/{imageInfo.treasureName}_part{i + 1}");
                }
            }
        }
    }

    private void GenerateCopyScript()
    {
        string scriptPath = "Assets/CopyTreasureImages.cs";
        string scriptContent = GenerateCopyScriptContent();
        
        File.WriteAllText(scriptPath, scriptContent);
        AssetDatabase.Refresh();
        
        Debug.Log($"图片复制脚本已生成: {scriptPath}");
        Debug.Log("请根据实际情况修改脚本中的文件映射关系，然后运行脚本。");
    }

    private string GenerateCopyScriptContent()
    {
        return @"using UnityEngine;
using UnityEditor;
using System.IO;

public class CopyTreasureImages
{
    [MenuItem(""Tools/执行宝物图片复制"")]
    public static void CopyImages()
    {
        Debug.Log(""开始复制宝物图片..."");
        
        // TODO: 根据实际映射关系修改以下代码
        // 示例：
        // CopyImageFile(""Assets/Art/宝物/PNG_00XXX.PNG"", ""Assets/AddressableAssets/Treasures/开元通宝.png"");
        
        Debug.Log(""图片复制完成！请手动设置Addressables标记。"");
    }
    
    private static void CopyImageFile(string sourcePath, string destPath)
    {
        if (File.Exists(sourcePath))
        {
            // 确保目标目录存在
            string destDir = Path.GetDirectoryName(destPath);
            if (!Directory.Exists(destDir))
            {
                Directory.CreateDirectory(destDir);
            }
            
            File.Copy(sourcePath, destPath, true);
            Debug.Log($""复制: {sourcePath} → {destPath}"");
        }
        else
        {
            Debug.LogWarning($""源文件不存在: {sourcePath}"");
        }
    }
}";
    }

    private class TreasureImageInfo
    {
        public string treasureName;
        public string treasureID;
        public Sprite fullSprite;
        public System.Collections.Generic.List<Sprite> partSprites;
        public System.Collections.Generic.List<Vector2Int> shape;
    }
}
