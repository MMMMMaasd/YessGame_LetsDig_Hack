using System;
using System.Collections.Generic;
using UnityEngine;
using ConfigSystem;

namespace ItemSystem
{
    /// <summary>
    /// 简化版ItemManager - 直接使用PlayerData作为唯一数据源
    /// 移除了复杂的内部存储和同步机制
    /// </summary>
    public class ItemManager : MonoBehaviour
    {
        // 单例
        private static ItemManager _instance;
        public static ItemManager Instance
        {
            get
            {
                if (_instance == null && Application.isPlaying)
                {
                    GameObject go = new GameObject("ItemManager");
                    _instance = go.AddComponent<ItemManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        // 物品配置缓存
        private Dictionary<int, ConfigSystem.ItemConfig> _itemConfigs = new Dictionary<int, ConfigSystem.ItemConfig>();
        
        // 自动保存
        [SerializeField] private bool enableAutoSave = true;
        [SerializeField] private float autoSaveInterval = 5f;
        [SerializeField] private bool enableImmediateSave = true;
        
        private float _autoSaveTimer;
        private bool _dataChanged;

        // 事件
        public event Action<int, int, int> OnItemChanged; // itemId, oldAmount, newAmount
        public event Action<int, ItemUseResult> OnItemUsed; // itemId, useResult
        public event Action<List<ItemReward>> OnItemsObtained; // 获得物品列表
        public event Action OnInventoryChanged;

        private bool _isInitialized = false;
        
        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);
                Debug.Log("[ItemManager] 🔧 单例初始化完成，等待PlayerData加载后再初始化物品系统...");
                // ⚠️ 不在Awake中初始化！等待PlayerData加载完成后再初始化
                // 原因：PVPRankingManager_V2.Start() 会触发 ItemManager 的单例创建
                // 但此时 PlayerData 还没加载，会导致判断错误
            }
            else if (_instance != this)
            {
                Debug.LogWarning("[ItemManager] 检测到重复实例，销毁");
                Destroy(gameObject);
            }
        }
        
        /// <summary>
        /// 处理立即使用类型物品(宝箱、金币包等)
        /// </summary>
        private ItemUseResult HandleImmediateUse(ConfigSystem.ItemConfig config, int amount)
        {
            try
            {
                // 🆕 金币包处理
                if (config.SubType == "GoldPack")
                {
                    return HandleGoldPack(config, amount);
                }
                
                var rewards = new List<ItemReward>();
                
                // 通用宝箱处理：检查是否有possibleItems配置
                if (config.EffectData.Contains("possibleItems"))
                {
                    var boxData = JsonUtility.FromJson<BoxEffectData>(config.EffectData);
                    rewards.AddRange(HandleGenericBox(boxData, amount));
                }
                // 特殊处理：极品碎片宝箱（动态查找极品碎片）
                else if (config.EffectData.Contains("mythicFragment"))
                {
                    rewards.AddRange(HandleMythicFragmentBox(amount));
                }
                
                // 发放奖励
                var rewardMessages = new List<string>();
                foreach (var reward in rewards)
                {
                    AddItem(reward.ItemID, reward.Amount);
                    var itemConfig = GetItemConfig(reward.ItemID);
                    string itemName = itemConfig?.DisplayName ?? $"物品{reward.ItemID}";
                    rewardMessages.Add($"{itemName} x{reward.Amount}");
                    Debug.Log($"[ItemManager] 宝箱奖励: {itemName} x{reward.Amount}");
                }
                
                string message = rewardMessages.Count > 0 
                    ? $"获得: {string.Join(", ", rewardMessages)}"
                    : "使用成功";
                
                return new ItemUseResult { Success = true, Message = message };
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[ItemManager] 处理立即使用物品失败: {e.Message}");
                return new ItemUseResult { Success = false, Message = "使用失败" };
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && _dataChanged)
            {
                SavePlayerData();
                Debug.Log("[ItemManager] 游戏暂停时保存数据");
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && _dataChanged)
            {
                SavePlayerData();
                Debug.Log("[ItemManager] 游戏失去焦点时保存数据");
            }
        }

        private void OnApplicationQuit()
        {
            if (_dataChanged)
            {
                SavePlayerData();
                Debug.Log("[ItemManager] 游戏退出时保存数据");
            }
        }

        /// <summary>
        /// 在PlayerData加载后初始化物品系统（由DigManager调用）
        /// </summary>
        public void InitializeAfterPlayerDataLoaded()
        {
            if (_isInitialized)
            {
                Debug.LogWarning("[ItemManager] 物品系统已经初始化，跳过重复初始化");
                return;
            }
            
            InitializeItemSystem();
            _isInitialized = true;
        }

        /// <summary>
        /// 初始化物品系统
        /// </summary>
        private void InitializeItemSystem()
        {
            Debug.Log("[ItemManager] 开始初始化物品系统");
            
            // 等待ConfigManager加载完成
            if (ConfigManager.Instance != null && ConfigManager.Instance.IsLoaded)
            {
                LoadItemConfigs();
                InitializePlayerItems();
            }
            else
            {
                ConfigManager.Instance.OnConfigLoaded += () =>
                {
                    LoadItemConfigs();
                    InitializePlayerItems();
                };
            }
        }

        /// <summary>
        /// 加载物品配置
        /// </summary>
        private void LoadItemConfigs()
        {
            try
            {
                _itemConfigs.Clear();
                var configs = ConfigManager.Instance.GetAllItemConfigs();
                
                foreach (var config in configs)
                {
                    _itemConfigs[config.ID] = config;
                }
                
                Debug.Log($"[ItemManager] 加载了 {_itemConfigs.Count} 个物品配置");
            }
            catch (Exception e)
            {
                Debug.LogError($"[ItemManager] 加载物品配置失败: {e.Message}");
            }
        }

        /// <summary>
        /// 初始化玩家物品数据（简化版：直接使用PlayerData）
        /// </summary>
        private void InitializePlayerItems()
        {
            try
            {
                if (DigManager.Instance?.Player == null)
                {
                    Debug.LogWarning("[ItemManager] PlayerData不可用，无法初始化物品数据");
                    return;
                }

                var playerData = DigManager.Instance.Player;
                
                // 确保PlayerItems字典存在
                if (playerData.PlayerItems == null)
                {
                    playerData.PlayerItems = new Dictionary<int, PlayerItem>();
                }

                // 🔥 最可靠的新玩家检测：直接检查ItemSystemInitialized
                // 如果这个标志是false，说明物品系统从未初始化过，绝对是新玩家
                bool isNewPlayer = !playerData.ItemSystemInitialized;
                
                Debug.Log($"[ItemManager] 🔍 玩家检测: ItemSystemInitialized={playerData.ItemSystemInitialized}, 判断为{(isNewPlayer ? "新玩家" : "老玩家")}");
                Debug.Log($"[ItemManager]    - PlayerItems.Count: {playerData.PlayerItems.Count}");
                Debug.Log($"[ItemManager]    - TutorialCompleted: {playerData.TutorialCompleted}");
                Debug.Log($"[ItemManager]    - Gold: {playerData.Gold}");

                if (isNewPlayer)
                {
                    Debug.Log("[ItemManager] 🎁 新玩家！");
                    
                    // 🎯 商业化调整：新手从0开始，不给任何初始物品
                    // 让玩家通过游戏过程逐步获得物品，增加成就感
                    
                    // 标记物品系统已初始化（这是唯一的新玩家标志！）
                    playerData.ItemSystemInitialized = true;
                    
                    DigManager.Instance.SavePlayerData();
                    
                    Debug.Log("[ItemManager] ✅ 新玩家物品初始化完成：从0开始，无初始物品");
                }
                else
                {
                    Debug.Log($"[ItemManager] ✅ 老玩家加载：PlayerData中有 {playerData.PlayerItems.Count} 种物品");
                    
                    // 打印现有物品
                    if (playerData.PlayerItems.Count > 0)
                    {
                        foreach (var kvp in playerData.PlayerItems)
                        {
                            var itemConfig = GetItemConfig(kvp.Key);
                            string itemName = itemConfig != null ? itemConfig.Name : $"未知物品{kvp.Key}";
                            Debug.Log($"[ItemManager]    - {itemName} x{kvp.Value.Quantity}");
                        }
                    }
                    else
                    {
                        Debug.LogWarning("[ItemManager] ⚠️ 老玩家但物品列表为空！这不正常！");
                    }
                }

                OnInventoryChanged?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogError($"[ItemManager] 初始化物品数据失败: {e.Message}");
            }
        }

        /// <summary>
        /// 获得玩家物品数量（直接从PlayerData读取）
        /// </summary>
        public int GetItemAmount(int itemId)
        {
            if (DigManager.Instance?.Player?.PlayerItems != null && 
                DigManager.Instance.Player.PlayerItems.ContainsKey(itemId))
            {
                return DigManager.Instance.Player.PlayerItems[itemId].Quantity;
            }
            return 0;
        }

        /// <summary>
        /// 获得玩家物品数量（兼容性别名）
        /// </summary>
        public int GetItemQuantity(int itemId)
        {
            if (DigManager.Instance?.Player?.PlayerItems != null && 
                DigManager.Instance.Player.PlayerItems.ContainsKey(itemId))
            {
                return DigManager.Instance.Player.PlayerItems[itemId].Quantity;
            }
            return 0;
        }

        /// <summary>
        /// 获得所有玩家物品（直接从PlayerData读取）
        /// </summary>
        public Dictionary<int, PlayerItem> GetAllItems()
        {
            if (DigManager.Instance?.Player?.PlayerItems != null)
            {
                return new Dictionary<int, PlayerItem>(DigManager.Instance.Player.PlayerItems);
            }
            return new Dictionary<int, PlayerItem>();
        }

        /// <summary>
        /// 获得所有玩家物品（兼容性别名）
        /// </summary>
        public Dictionary<int, PlayerItem> GetAllPlayerItems()
        {
            if (DigManager.Instance?.Player?.PlayerItems != null)
            {
                return new Dictionary<int, PlayerItem>(DigManager.Instance.Player.PlayerItems);
            }
            return new Dictionary<int, PlayerItem>();
        }

        /// <summary>
        /// 添加物品（直接操作PlayerData）
        /// </summary>
        public bool AddItem(int itemId, int amount, bool showMessage = true)
        {
            if (amount <= 0)
            {
                Debug.LogWarning($"[ItemManager] 尝试添加非正数量的物品: {itemId}, 数量: {amount}");
                return false;
            }

            var config = GetItemConfig(itemId);
            if (config == null)
            {
                Debug.LogError($"[ItemManager] 物品配置不存在: {itemId}");
                return false;
            }

            if (DigManager.Instance?.Player?.PlayerItems == null)
            {
                Debug.LogError("[ItemManager] PlayerData不可用，无法添加物品");
                return false;
            }

            var playerItems = DigManager.Instance.Player.PlayerItems;
            int oldAmount = playerItems.ContainsKey(itemId) ? playerItems[itemId].Quantity : 0;
            int newAmount = oldAmount + amount;
            
            if (playerItems.ContainsKey(itemId))
            {
                playerItems[itemId].Quantity = newAmount;
            }
            else
            {
                playerItems[itemId] = new PlayerItem(itemId, newAmount);
            }
            
            // 触发事件
            OnItemChanged?.Invoke(itemId, oldAmount, newAmount);
            OnInventoryChanged?.Invoke();
            
            _dataChanged = true;
            
            if (showMessage)
            {
                Debug.Log($"[ItemManager] 获得物品: {config.DisplayName} +{amount} (现有: {newAmount})");
            }
            
            // 立即保存
            if (enableImmediateSave)
            {
                SavePlayerData();
            }
            
            return true;
        }

        /// <summary>
        /// 移除物品（直接操作PlayerData）
        /// </summary>
        public bool RemoveItem(int itemId, int amount, bool showMessage = true)
        {
            if (amount <= 0)
            {
                Debug.LogWarning($"[ItemManager] 尝试移除非正数量的物品: {itemId}, 数量: {amount}");
                return false;
            }

            var config = GetItemConfig(itemId);
            if (config == null)
            {
                Debug.LogError($"[ItemManager] 物品配置不存在: {itemId}");
                return false;
            }

            if (DigManager.Instance?.Player?.PlayerItems == null)
            {
                Debug.LogError("[ItemManager] PlayerData不可用，无法移除物品");
                return false;
            }

            var playerItems = DigManager.Instance.Player.PlayerItems;
            int currentAmount = playerItems.ContainsKey(itemId) ? playerItems[itemId].Quantity : 0;
            
            if (currentAmount < amount)
            {
                if (showMessage)
                {
                    Debug.LogWarning($"[ItemManager] 物品数量不足: {config.DisplayName} (需要: {amount}, 拥有: {currentAmount})");
                }
                return false;
            }

            int oldAmount = currentAmount;
            int newAmount = currentAmount - amount;
            
            if (newAmount > 0)
            {
                playerItems[itemId].Quantity = newAmount;
            }
            else
            {
                playerItems.Remove(itemId);
            }
            
            // 触发事件
            OnItemChanged?.Invoke(itemId, oldAmount, newAmount);
            OnInventoryChanged?.Invoke();
            
            _dataChanged = true;
            
            if (showMessage)
            {
                Debug.Log($"[ItemManager] 消耗物品: {config.DisplayName} -{amount} (剩余: {newAmount})");
            }
            
            // 立即保存
            if (enableImmediateSave)
            {
                SavePlayerData();
            }
            
            return true;
        }

        /// <summary>
        /// 获取物品配置
        /// </summary>
        public ConfigSystem.ItemConfig GetItemConfig(int itemId)
        {
            return _itemConfigs.TryGetValue(itemId, out var config) ? config : null;
        }

        /// <summary>
        /// 保存玩家数据（简化版：直接调用DigManager）
        /// </summary>
        private void SavePlayerData()
        {
            try
            {
                if (DigManager.Instance?.Player != null)
                {
                    DigManager.Instance.SavePlayerData();
                    _dataChanged = false;
                    Debug.Log("[ItemManager] ✅ 物品数据已保存");
                }
                else
                {
                    Debug.LogWarning("[ItemManager] PlayerData不可用，无法保存");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[ItemManager] 保存数据失败: {e.Message}");
            }
        }

        /// <summary>
        /// 使用物品（兼容性方法）
        /// </summary>
        public ItemUseResult UseItem(int itemId, int amount = 1)
        {
            var config = GetItemConfig(itemId);
            if (config == null)
            {
                Debug.LogError($"[ItemManager] 物品配置不存在: {itemId}");
                return new ItemUseResult { Success = false, Message = "物品不存在" };
            }

            // 🔧 修复：合成类型不要在这里移除物品，在HandleSynthesis中处理
            if (config.GetUseType() == ItemSystem.ItemUseType.Synthesis)
            {
                // 根据物品名称决定合成逻辑
                if (config.Name.Contains("Blueprint") && !config.Name.Contains("Fragment"))
                {
                    // 锄头图纸 -> 锄头
                    // 这种情况需要先移除
                    if (!RemoveItem(itemId, amount, false))
                    {
                        return new ItemUseResult { Success = false, Message = "物品数量不足" };
                    }
                    return HandlePickaxeBlueprint(config, amount);
                }
                else
                {
                    // 其他合成物品（包括碎片 -> 宝物/物品）
                    // amount参数代表想合成多少个，不要在这里移除
                    return HandleSynthesis(config, amount, itemId);
                }
            }

            // 非合成类型的物品才在这里移除
            if (!RemoveItem(itemId, amount, false))
            {
                return new ItemUseResult { Success = false, Message = "物品数量不足" };
            }
            
            // 🔧 新增：处理功德簿使用
            if (config.Name == "MeritBook")
            {
                return HandleMeritBook(config, amount);
            }
            
            // 🔧 新增：处理宝箱类型物品
            if (config.GetUseType() == ItemSystem.ItemUseType.Immediate)
            {
                return HandleImmediateUse(config, amount);
            }

            var result = new ItemUseResult { Success = true, Message = $"使用了 {config.DisplayName} x{amount}" };
            OnItemUsed?.Invoke(itemId, result);
            
            Debug.Log($"[ItemManager] 使用物品: {config.DisplayName} x{amount}");
            return result;
        }
        
        /// <summary>
        /// 通用宝箱处理方法
        /// </summary>
        private List<ItemReward> HandleGenericBox(BoxEffectData boxData, int amount)
        {
            var rewards = new List<ItemReward>();
            
            for (int i = 0; i < amount; i++)
            {
                if (boxData.possibleItems != null && boxData.possibleItems.Length > 0)
                {
                    // 按概率选择物品
                    var selectedItem = SelectItemByProbability(boxData.possibleItems);
                    if (selectedItem != null)
                    {
                        // 根据配置的数量范围生成奖励数量（偏向最小值）
                        int rewardAmount = GenerateWeightedAmount(selectedItem.minAmount, selectedItem.maxAmount);
                        if (rewardAmount > 0)
                        {
                            rewards.Add(new ItemReward(selectedItem.itemID, rewardAmount));
                        }
                    }
                }
            }
            
            return rewards;
        }
        
        /// <summary>
        /// 按概率选择物品
        /// </summary>
        private BoxPossibleItem SelectItemByProbability(BoxPossibleItem[] possibleItems)
        {
            float totalProbability = 0f;
            foreach (var item in possibleItems)
            {
                totalProbability += item.probability;
            }
            
            if (totalProbability <= 0f)
            {
                Debug.LogWarning("[ItemManager] 宝箱物品总概率为0，随机选择一个");
                return possibleItems[UnityEngine.Random.Range(0, possibleItems.Length)];
            }
            
            float randomValue = UnityEngine.Random.Range(0f, totalProbability);
            float cumulativeProbability = 0f;
            
            foreach (var item in possibleItems)
            {
                cumulativeProbability += item.probability;
                if (randomValue <= cumulativeProbability)
                {
                    return item;
                }
            }
            
            // 兜底：返回最后一个物品
            return possibleItems[possibleItems.Length - 1];
        }
        
        /// <summary>
        /// 生成偏向最小值的数量（让玩家一般只抽到最小数量）
        /// </summary>
        private int GenerateWeightedAmount(int minAmount, int maxAmount)
        {
            if (minAmount >= maxAmount)
            {
                return minAmount;
            }
            
            // 80%概率获得最小值，20%概率获得更多
            float random = UnityEngine.Random.Range(0f, 1f);
            if (random < 0.8f)
            {
                return minAmount;
            }
            else
            {
                // 在剩余范围内随机
                return UnityEngine.Random.Range(minAmount + 1, maxAmount + 1);
            }
        }
        
        /// <summary>
        /// 处理极品碎片宝箱（简化版，不需要配置）
        /// </summary>
        private List<ItemReward> HandleMythicFragmentBox(int amount)
        {
            var rewards = new List<ItemReward>();
            
            // 获取所有极品宝物碎片
            var mythicFragments = GetTreasureFragmentsByRarity("极品");
            
            for (int i = 0; i < amount; i++)
            {
                if (mythicFragments.Count > 0)
                {
                    int randomIndex = UnityEngine.Random.Range(0, mythicFragments.Count);
                    int selectedFragmentId = mythicFragments[randomIndex];
                    rewards.Add(new ItemReward(selectedFragmentId, 1));
                }
            }
            
            return rewards;
        }

        
        /// <summary>
        /// 根据宝物稀有度获取对应的碎片物品ID列表
        /// </summary>
        private List<int> GetTreasureFragmentsByRarity(string treasureRarity)
        {
            var fragmentIds = new List<int>();
            
            // 遍历所有碎片物品
            foreach (var config in _itemConfigs.Values)
            {
                if (config.Type == "Fragment" && config.SubType == "Fragment")
                {
                    try
                    {
                        // 解析EffectData中的宝物合成信息
                        var effectData = JsonUtility.FromJson<SynthesisEffectData>(config.EffectData);
                        if (!string.IsNullOrEmpty(effectData.resultTreasureID))
                        {
                            // 获取目标宝物的稀有度
                            var actualRarity = GetTreasureRarityById(effectData.resultTreasureID);
                            if (actualRarity == treasureRarity)
                            {
                                fragmentIds.Add(config.ID);
                            }
                        }
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning($"[ItemManager] 解析碎片物品{config.ID}的EffectData失败: {e.Message}");
                    }
                }
            }
            
            Debug.Log($"[ItemManager] 找到 {fragmentIds.Count} 个{treasureRarity}宝物碎片: [{string.Join(", ", fragmentIds)}]");
            return fragmentIds;
        }
        
        /// <summary>
        /// 根据宝物ID获取宝物稀有度
        /// </summary>
        private string GetTreasureRarityById(string treasureId)
        {
            try
            {
                var treasureConfigs = ConfigManager.Instance.GetAllTreasureConfigs();
                foreach (var treasure in treasureConfigs)
                {
                    // 比较Name字段，因为resultTreasureID使用的是宝物的Name（如T_AzureSeaScale）
                    if (treasure.Name == treasureId)
                    {
                        return treasure.Rarity;
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[ItemManager] 获取宝物稀有度失败: {e.Message}");
            }
            
            Debug.LogWarning($"[ItemManager] 未找到宝物: {treasureId}");
            return "";
        }
        

        /// <summary>
        /// 处理合成逻辑
        /// </summary>
        private ItemUseResult HandleSynthesis(ConfigSystem.ItemConfig config, int synthesisCount, int fragmentItemId)
        {
            try
            {
                // 首先尝试解析为物品合成（锄头图纸残页等）
                if (config.EffectData.Contains("resultItemID"))
                {
                    return HandleItemSynthesis(config, synthesisCount, fragmentItemId);
                }
                
                // 否则按宝物合成处理
                var effectData = JsonUtility.FromJson<SynthesisEffectData>(config.EffectData);
                
                // 🔧 修复：synthesisCount是想合成多少个，需要计算消耗的碎片数
                int requiredFragments = synthesisCount * effectData.requiredAmount;
                
                Debug.Log($"[ItemManager] 合成信息: 想合成{synthesisCount}个，每个需要{effectData.requiredAmount}个碎片，共需{requiredFragments}个，目标宝物={effectData.resultTreasureID}");
                
                // 检查是否有足够的碎片
                int ownedFragments = GetItemAmount(fragmentItemId);
                if (ownedFragments < requiredFragments)
                {
                    Debug.LogWarning($"[ItemManager] 碎片数量不足: 需要{requiredFragments}个，只有{ownedFragments}个");
                    return new ItemUseResult 
                    { 
                        Success = false, 
                        Message = $"合成失败：需要{requiredFragments}个碎片，当前只有{ownedFragments}个" 
                    };
                }
                
                // 移除碎片
                if (!RemoveItem(fragmentItemId, requiredFragments, false))
                {
                    return new ItemUseResult { Success = false, Message = "移除碎片失败" };
                }
                
                // 🔧 修复：检查玩家是否已拥有这个宝物
                bool alreadyOwned = false;
                if (DigManager.Instance?.Player?.Inventory != null)
                {
                    foreach (var treasure in DigManager.Instance.Player.Inventory)
                    {
                        if (treasure.TreasureID == effectData.resultTreasureID)
                        {
                            alreadyOwned = true;
                            break;
                        }
                    }
                }
                
                if (alreadyOwned)
                {
                    // 🆕 如果已拥有，给予宝物灵魄item
                    // 获取第一个匹配的宝物实例来计算灵魄ItemID
                    TreasureInstance existingTreasure = null;
                    foreach (var treasure in DigManager.Instance.Player.Inventory)
                    {
                        if (treasure.TreasureID == effectData.resultTreasureID)
                        {
                            existingTreasure = treasure;
                            break;
                        }
                    }
                    
                    if (existingTreasure != null)
                    {
                        int essenceItemID = existingTreasure.GetEssenceItemID();
                        if (essenceItemID > 0)
                        {
                            AddItem(essenceItemID, synthesisCount, false);
                            Debug.Log($"[ItemManager] 宝物已拥有，合成获得灵魄: {effectData.resultName}灵魄 x{synthesisCount}");
                            return new ItemUseResult 
                            { 
                                Success = true, 
                                Message = $"合成成功！获得 {effectData.resultName}灵魄 x{synthesisCount}" 
                            };
                        }
                    }
                    
                    Debug.LogError($"[ItemManager] 无法获取宝物灵魄ItemID");
                    return new ItemUseResult { Success = false, Message = "合成失败：无法获得宝物灵魄" };
                }
                else
                {
                    // 🔧 修复：第一次获得宝物，只给1个实例，剩余的转为灵魄
                    // 给予第一个宝物
                    bool treasureAdded = GiveTreasureToPlayer(effectData.resultTreasureID, 1);
                    
                    if (!treasureAdded)
                    {
                        Debug.LogError($"[ItemManager] 合成失败: 无法添加宝物 {effectData.resultTreasureID}");
                        return new ItemUseResult 
                        { 
                            Success = false, 
                            Message = $"合成失败：无法获得宝物" 
                        };
                    }
                    
                    // 如果合成了多个，剩余的转为灵魄item
                    if (synthesisCount > 1)
                    {
                        // 获取刚添加的宝物实例来计算灵魄ItemID
                        TreasureInstance newTreasure = null;
                        if (DigManager.Instance?.Player?.Inventory != null)
                        {
                            foreach (var treasure in DigManager.Instance.Player.Inventory)
                            {
                                if (treasure.TreasureID == effectData.resultTreasureID)
                                {
                                    newTreasure = treasure;
                                    break;
                                }
                            }
                        }
                        
                        if (newTreasure != null)
                        {
                            int essenceItemID = newTreasure.GetEssenceItemID();
                            if (essenceItemID > 0)
                            {
                                int essenceCount = synthesisCount - 1;
                                AddItem(essenceItemID, essenceCount, false);
                                Debug.Log($"[ItemManager] 合成成功: 获得 {effectData.resultName} x1 + {effectData.resultName}灵魄 x{essenceCount}");
                                return new ItemUseResult 
                                { 
                                    Success = true, 
                                    Message = $"合成成功！获得 {effectData.resultName} x1 + {effectData.resultName}灵魄 x{essenceCount}" 
                                };
                            }
                        }
                    }
                    
                    Debug.Log($"[ItemManager] 合成成功: 获得 {effectData.resultName} x1");
                    return new ItemUseResult 
                    { 
                        Success = true, 
                        Message = $"合成成功！获得 {effectData.resultName} x1" 
                    };
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[ItemManager] 合成处理异常: {e.Message}");
                return new ItemUseResult 
                { 
                    Success = false, 
                    Message = "合成失败：数据解析错误" 
                };
            }
        }

        /// <summary>
        /// 处理物品合成逻辑（如锄头图纸残页 -> 锄头图纸）
        /// </summary>
        private ItemUseResult HandleItemSynthesis(ConfigSystem.ItemConfig config, int synthesisCount, int fragmentItemId)
        {
            try
            {
                // 解析EffectData中的物品合成信息
                var effectData = JsonUtility.FromJson<ItemSynthesisEffectData>(config.EffectData);
                
                // 🔧 修复：synthesisCount是想合成多少个，需要计算消耗的碎片数
                int requiredFragments = synthesisCount * effectData.requiredAmount;
                
                Debug.Log($"[ItemManager] 物品合成信息: 想合成{synthesisCount}个，每个需要{effectData.requiredAmount}个碎片，共需{requiredFragments}个，目标物品ID={effectData.resultItemID}");
                
                // 检查是否有足够的碎片
                int ownedFragments = GetItemAmount(fragmentItemId);
                if (ownedFragments < requiredFragments)
                {
                    Debug.LogWarning($"[ItemManager] 碎片数量不足: 需要{requiredFragments}个，只有{ownedFragments}个");
                    return new ItemUseResult 
                    { 
                        Success = false, 
                        Message = $"合成失败：需要{requiredFragments}个碎片，当前只有{ownedFragments}个" 
                    };
                }
                
                // 移除碎片
                if (!RemoveItem(fragmentItemId, requiredFragments, false))
                {
                    return new ItemUseResult { Success = false, Message = "移除碎片失败" };
                }
                
                // 给予合成的物品
                AddItem(effectData.resultItemID, synthesisCount, false);
                
                Debug.Log($"[ItemManager] 物品合成成功: 获得 {effectData.resultName} x{synthesisCount}");
                return new ItemUseResult 
                { 
                    Success = true, 
                    Message = $"合成成功！获得 {effectData.resultName} x{synthesisCount}" 
                };
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[ItemManager] 物品合成处理异常: {e.Message}");
                return new ItemUseResult 
                { 
                    Success = false, 
                    Message = "物品合成失败：数据解析错误" 
                };
            }
        }

        /// <summary>
        /// 处理功德簿使用
        /// </summary>
        private ItemUseResult HandleMeritBook(ConfigSystem.ItemConfig config, int amount)
        {
            try
            {
                Debug.Log($"[ItemManager] 开始处理功德簿使用: {config.DisplayName} x{amount}");
                Debug.Log($"[ItemManager] EffectData: {config.EffectData}");
                
                // 解析EffectData中的功德点数
                var effectData = JsonUtility.FromJson<MeritBookEffectData>(config.EffectData);
                Debug.Log($"[ItemManager] 解析后的功德点数: {effectData.meritPoints}");
                
                int totalMeritPoints = effectData.meritPoints * amount;
                Debug.Log($"[ItemManager] 总功德点数: {totalMeritPoints} = {effectData.meritPoints} x {amount}");
                
                // 直接添加功德到PlayerData，确保立即生效
                var player = DigManager.Instance?.Player;
                if (player == null)
                {
                    Debug.LogError("[ItemManager] Player数据为空！");
                    return new ItemUseResult { Success = false, Message = "玩家数据未初始化" };
                }
                
                long oldMerit = player.Merit;
                player.Merit += totalMeritPoints;
                Debug.Log($"[ItemManager] 功德点数直接添加到PlayerData: {oldMerit} → {player.Merit} (+{totalMeritPoints})");
                
                // 保存数据
                DigManager.Instance.SavePlayerData();
                
                // 如果RankManager存在，也通过它触发事件
                var rankManager = RankSystem.RankManager.Instance;
                if (rankManager != null)
                {
                    Debug.Log($"[ItemManager] 通过RankManager触发功德变化事件");
                    rankManager.OnMeritPointsChanged?.Invoke(player.Merit);
                }
                else
                {
                    Debug.LogWarning("[ItemManager] RankManager未初始化，功德已添加但UI可能不会立即刷新");
                }
                
                Debug.Log($"[ItemManager] 使用功德簿成功: 获得功德 {totalMeritPoints} 点");
                
                return new ItemUseResult 
                { 
                    Success = true, 
                    Message = $"使用功德簿成功！获得功德 {totalMeritPoints} 点" 
                };
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[ItemManager] 功德簿处理异常: {e.Message}");
                return new ItemUseResult 
                { 
                    Success = false, 
                    Message = "功德簿使用失败：数据解析错误" 
                };
            }
        }

        /// <summary>
        /// 处理金币包使用
        /// </summary>
        private ItemUseResult HandleGoldPack(ConfigSystem.ItemConfig config, int amount)
        {
            try
            {
                Debug.Log($"[ItemManager] 开始处理金币包使用: {config.DisplayName} x{amount}");
                
                // 解析EffectData中的金币数量
                var effectData = JsonUtility.FromJson<GoldPackEffectData>(config.EffectData);
                
                long totalGold = (long)effectData.goldAmount * amount;
                Debug.Log($"[ItemManager] 总金币数量: {totalGold} = {effectData.goldAmount} x {amount}");
                
                // 直接添加金币到PlayerData
                var player = DigManager.Instance?.Player;
                if (player == null)
                {
                    Debug.LogError("[ItemManager] Player数据为空！");
                    return new ItemUseResult { Success = false, Message = "玩家数据未初始化" };
                }
                
                long oldGold = player.Gold;
                player.Gold += totalGold;
                Debug.Log($"[ItemManager] 金币直接添加到PlayerData: {oldGold} → {player.Gold} (+{totalGold})");
                
                // 保存数据
                DigManager.Instance.SavePlayerData();
                
                Debug.Log($"[ItemManager] 使用金币包成功: 获得金币 {totalGold}");
                
                return new ItemUseResult 
                { 
                    Success = true, 
                    Message = $"使用{config.DisplayName}成功！获得金币 {totalGold}" 
                };
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[ItemManager] 金币包处理异常: {e.Message}");
                return new ItemUseResult 
                { 
                    Success = false, 
                    Message = "金币包使用失败：数据解析错误" 
                };
            }
        }

        /// <summary>
        /// 处理锄头图纸使用
        /// </summary>
        private ItemUseResult HandlePickaxeBlueprint(ConfigSystem.ItemConfig config, int amount)
        {
            try
            {
                // 解析EffectData中的锄头信息
                var effectData = JsonUtility.FromJson<PickaxeBlueprintEffectData>(config.EffectData);
                
                if (amount < effectData.requiredAmount)
                {
                    return new ItemUseResult 
                    { 
                        Success = false, 
                        Message = $"图纸数量不足！需要 {effectData.requiredAmount} 张图纸" 
                    };
                }
                
                // 给予锄头给玩家
                if (GivePickaxeToPlayer(effectData.resultPickaxeID, amount / effectData.requiredAmount))
                {
                    Debug.Log($"[ItemManager] 使用锄头图纸: 获得锄头 {effectData.resultName} x{amount / effectData.requiredAmount}");
                    
                    return new ItemUseResult 
                    { 
                        Success = true, 
                        Message = $"锄头制作成功！获得 {effectData.resultName} x{amount / effectData.requiredAmount}" 
                    };
                }
                else
                {
                    return new ItemUseResult 
                    { 
                        Success = false, 
                        Message = "锄头制作失败：锄头系统未初始化" 
                    };
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[ItemManager] 锄头图纸处理异常: {e.Message}");
                return new ItemUseResult 
                { 
                    Success = false, 
                    Message = "锄头图纸使用失败：数据解析错误" 
                };
            }
        }

        /// <summary>
        /// 给予锄头给玩家
        /// </summary>
        private bool GivePickaxeToPlayer(int pickaxeID, int count = 1)
        {
            try
            {
                // 获取DigManager实例
                var digManager = DigManager.Instance;
                if (digManager?.Player == null)
                {
                    Debug.LogError("[ItemManager] DigManager或Player为空");
                    return false;
                }
                
                // 查找锄头数据库
                var pickaxeDatabase = Resources.Load<PickaxeDatabase>("Data/PickaxeDatabase");
                if (pickaxeDatabase == null)
                {
                    Debug.LogError("[ItemManager] 找不到锄头数据库");
                    return false;
                }
                
                // 获取锄头配置
                var pickaxeConfig = pickaxeDatabase.GetPickaxeById(pickaxeID);
                if (pickaxeConfig == null)
                {
                    Debug.LogError($"[ItemManager] 锄头配置不存在: ID={pickaxeID}");
                    return false;
                }
                
                // 🔧 修复：同时更新PickaxeDatabase和PlayerData，确保数据一致性
                pickaxeConfig.OwnedCount += count;
                pickaxeConfig.TotalOwnedCount += count;
                
                // 同步到PlayerData（与商店购买逻辑一致）
                for (int i = 0; i < count; i++)
                {
                    digManager.Player.OwnedPickaxeIDs.Add(pickaxeID);
                }
                
                Debug.Log($"[ItemManager] 添加锄头: {pickaxeConfig.Name} x{count}, 总拥有: {pickaxeConfig.OwnedCount}");
                Debug.Log($"[ItemManager] PlayerData中的锄头ID: [{string.Join(", ", digManager.Player.OwnedPickaxeIDs)}]");
                
                // 保存数据
                digManager.SavePlayerData();
                
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[ItemManager] 给予锄头异常: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// 给予宝物给玩家
        /// </summary>
        private bool GiveTreasureToPlayer(string treasureID, int count = 1)
        {
            try
            {
                // 获取DigManager实例
                var digManager = DigManager.Instance;
                if (digManager == null || digManager.Player == null)
                {
                    Debug.LogError("[ItemManager] DigManager或Player为空");
                    return false;
                }

                // 获取宝物配置
                var treasureConfig = ConfigSystem.ConfigManager.Instance.GetTreasureConfigByName(treasureID);
                if (treasureConfig == null)
                {
                    Debug.LogError($"[ItemManager] 宝物配置不存在: {treasureID}");
                    return false;
                }

                // 创建宝物实例并添加到玩家背包
                for (int i = 0; i < count; i++)
                {
                    var treasureInstance = new TreasureInstance(treasureID); // 使用正确的构造函数
                    treasureInstance.Level = 1; // 设置等级
                    treasureInstance.Exp = 0;   // 设置经验
                    digManager.Player.Inventory.Add(treasureInstance);
                    Debug.Log($"[ItemManager] 添加宝物到背包: {treasureConfig.DisplayName} Lv.{treasureInstance.Level}");
                }

                // 保存玩家数据
                SavePlayerData();
                
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[ItemManager] 给予宝物异常: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// 批量消耗物品（兼容性方法）
        /// </summary>
        public bool ConsumeItems(Dictionary<int, int> items)
        {
            // 先检查所有物品是否足够
            foreach (var kvp in items)
            {
                if (GetItemAmount(kvp.Key) < kvp.Value)
                {
                    var config = GetItemConfig(kvp.Key);
                    Debug.LogWarning($"[ItemManager] 物品数量不足: {config?.DisplayName ?? kvp.Key.ToString()}");
                    return false;
                }
            }

            // 批量消耗
            foreach (var kvp in items)
            {
                RemoveItem(kvp.Key, kvp.Value, false);
            }

            Debug.Log($"[ItemManager] 批量消耗了 {items.Count} 种物品");
            return true;
        }

        /// <summary>
        /// 批量获得物品（兼容性方法）
        /// </summary>
        public void AddItems(List<ItemReward> rewards)
        {
            foreach (var reward in rewards)
            {
                AddItem(reward.ItemID, reward.Amount, false);
            }

            OnItemsObtained?.Invoke(rewards);
            Debug.Log($"[ItemManager] 批量获得了 {rewards.Count} 种物品");
        }

        /// <summary>
        /// 清空所有物品（调试用）
        /// </summary>
        [ContextMenu("清空所有物品")]
        public void ClearAllItems()
        {
            if (DigManager.Instance?.Player?.PlayerItems != null)
            {
                DigManager.Instance.Player.PlayerItems.Clear();
                SavePlayerData();
                OnInventoryChanged?.Invoke();
                Debug.Log("[ItemManager] 所有物品已清空");
            }
        }

        /// <summary>
        /// 添加测试物品（调试用）
        /// </summary>
        [ContextMenu("添加测试物品")]
        public void AddTestItems()
        {
            Debug.Log("[ItemManager] 添加测试物品");
            
            AddItem(1, 10, true);   // 10个地契
            AddItem(12, 50, true);  // 50个炫灵魂珠碎片
            AddItem(13, 5, true);   // 5个淬灵髓液
            AddItem(99, 20, true);  // 20个暂时卡
            
            Debug.Log("[ItemManager] 测试物品添加完成");
        }

        /// <summary>
        /// 调试：打印所有物品
        /// </summary>
        [ContextMenu("打印所有物品")]
        public void DebugPrintAllItems()
        {
            if (DigManager.Instance?.Player?.PlayerItems == null)
            {
                Debug.Log("[ItemManager] PlayerData不可用");
                return;
            }

            var playerItems = DigManager.Instance.Player.PlayerItems;
            Debug.Log($"[ItemManager] 玩家物品数量: {playerItems.Count}");
            
            foreach (var kvp in playerItems)
            {
                var config = GetItemConfig(kvp.Key);
                string itemName = config?.DisplayName ?? $"未知物品({kvp.Key})";
                Debug.Log($"[ItemManager] {itemName}: {kvp.Value}");
            }
        }
    }
}
