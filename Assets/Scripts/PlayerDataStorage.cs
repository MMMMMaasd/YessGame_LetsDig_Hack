using UnityEngine;

public static class PlayerDataStorage
{
    // 每个玩家ID一个存档
    private static string GetKey(string playerId)
    {
        return "PlayerData_" + playerId;
    }

    public static void Save(PlayerData data)
    {
        if (string.IsNullOrEmpty(data.PlayerID))
        {
            Debug.LogError("[PlayerDataStorage] ❌ PlayerID为空，无法保存数据！");
            return;
        }
        
        try
        {
            Debug.Log($"[PlayerDataStorage] 🔍 开始保存: PlayerID={data.PlayerID}");
            
            // 🔧 修复：序列化前准备Dictionary数据
            data.PrepareForSerialization();
            
            string key = GetKey(data.PlayerID);
            Debug.Log($"[PlayerDataStorage] 📝 PlayerPrefs Key: {key}");
            
            // 序列化
            string json = JsonUtility.ToJson(data);
            if (string.IsNullOrEmpty(json))
            {
                Debug.LogError($"[PlayerDataStorage] ❌ 序列化失败，JSON为空！");
                return;
            }
            
            Debug.Log($"[PlayerDataStorage] 📊 JSON长度: {json.Length} 字符");
            Debug.Log($"[PlayerDataStorage] 📄 JSON前200字符: {json.Substring(0, Mathf.Min(200, json.Length))}");
            
            // 🔥 记录Hash值，用于追踪数据覆盖
            int dataHash = data.GetHashCode();
            int goldHash = data.Gold.GetHashCode();
            Debug.Log($"[PlayerDataStorage] 🔑 Hash值: DataHash={dataHash}, Gold={data.Gold}, GoldHash={goldHash}");
            
            // 🔥 记录调用栈前3层，找出谁在保存数据
            var stackTrace = new System.Diagnostics.StackTrace(true);
            Debug.Log($"[PlayerDataStorage] 📞 调用栈:");
            for (int i = 1; i < Mathf.Min(5, stackTrace.FrameCount); i++)
            {
                var frame = stackTrace.GetFrame(i);
                var method = frame.GetMethod();
                Debug.Log($"  {i}. {method.DeclaringType?.Name}.{method.Name}()");
            }
            
            // 保存到PlayerPrefs
            PlayerPrefs.SetString(key, json);
            PlayerPrefs.Save();
            
            #if UNITY_EDITOR
            // 🔥 Unity Editor专用：强制刷新EditorPrefs确保立即写入
            UnityEditor.EditorPrefs.SetString(key + "_Backup", json);
            Debug.Log($"[PlayerDataStorage] 💾 Editor备份已保存到EditorPrefs");
            #endif
            
            // 🔥 验证：读取回来确认保存成功
            if (PlayerPrefs.HasKey(key))
            {
                string savedJson = PlayerPrefs.GetString(key);
                if (savedJson == json)
                {
                    Debug.Log($"[PlayerDataStorage] ✅✅✅ 保存成功并验证通过！PlayerID={data.PlayerID}, 物品数量={data.PlayerItems.Count}, 金币={data.Gold}");
                }
                else
                {
                    Debug.LogError($"[PlayerDataStorage] ❌ 验证失败：保存的数据与原数据不一致！");
                }
            }
            else
            {
                Debug.LogError($"[PlayerDataStorage] ❌ 验证失败：PlayerPrefs中找不到key: {key}");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[PlayerDataStorage] ❌ 保存失败，异常: {e.Message}\n{e.StackTrace}");
        }
    }

    public static PlayerData Load(string playerId)
    {
        try
        {
            Debug.Log($"[PlayerDataStorage] 🔍 尝试加载玩家数据: PlayerID={playerId}");
            
            string key = GetKey(playerId);
            Debug.Log($"[PlayerDataStorage] 📝 PlayerPrefs Key: {key}");
            
            if (PlayerPrefs.HasKey(key))
            {
                Debug.Log($"[PlayerDataStorage] ✅ 找到存档！开始反序列化...");
                
                string json = PlayerPrefs.GetString(key);
                
                #if UNITY_EDITOR
                // 🔥 Unity Editor专用：检查EditorPrefs备份
                string backupKey = key + "_Backup";
                if (UnityEditor.EditorPrefs.HasKey(backupKey))
                {
                    string backupJson = UnityEditor.EditorPrefs.GetString(backupKey);
                    
                    // 如果PlayerPrefs的数据明显有问题（如Gold=0但备份中Gold>0），使用备份
                    if (json.Contains("\"Gold\":0") && !backupJson.Contains("\"Gold\":0"))
                    {
                        Debug.LogWarning($"[PlayerDataStorage] ⚠️ 检测到PlayerPrefs数据异常，使用EditorPrefs备份恢复！");
                        Debug.LogWarning($"[PlayerDataStorage] PlayerPrefs前200字符: {json.Substring(0, Mathf.Min(200, json.Length))}");
                        Debug.LogWarning($"[PlayerDataStorage] EditorPrefs前200字符: {backupJson.Substring(0, Mathf.Min(200, backupJson.Length))}");
                        json = backupJson;
                    }
                }
                #endif
                Debug.Log($"[PlayerDataStorage] 📊 JSON长度: {json.Length} 字符");
                Debug.Log($"[PlayerDataStorage] 📄 JSON前200字符: {json.Substring(0, Mathf.Min(200, json.Length))}");
                
                PlayerData data = JsonUtility.FromJson<PlayerData>(json);
                
                if (data == null)
                {
                    Debug.LogError($"[PlayerDataStorage] ❌ 反序列化失败，返回null！");
                    return null;
                }
                
                // 🔧 修复：反序列化后恢复Dictionary数据
                data.RestoreAfterDeserialization();
                
                // 🔥 记录Hash值，用于对比保存和加载
                int dataHash = data.GetHashCode();
                int goldHash = data.Gold.GetHashCode();
                Debug.Log($"[PlayerDataStorage] 🔑 加载Hash: DataHash={dataHash}, Gold={data.Gold}, GoldHash={goldHash}");
                
                Debug.Log($"[PlayerDataStorage] ✅✅✅ 加载成功！PlayerID={data.PlayerID}, 物品数量={data.PlayerItems.Count}, 金币={data.Gold}");
                
                return data;
            }
            else
            {
                Debug.LogWarning($"[PlayerDataStorage] ⚠️ 未找到存档！PlayerID={playerId}, Key={key}");
                Debug.LogWarning($"[PlayerDataStorage] 🔍 这是一个新玩家");
                return null;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[PlayerDataStorage] ❌ 加载失败，异常: {e.Message}\n{e.StackTrace}");
            return null;
        }
    }

    public static void Clear(string playerId)
    {
        string key = GetKey(playerId);
        PlayerPrefs.DeleteKey(key);
    }
} 