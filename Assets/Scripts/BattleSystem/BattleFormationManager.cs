using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace BattleSystem
{
    /// <summary>
    /// 战斗布阵管理器
    /// </summary>
    public class BattleFormationManager : MonoBehaviour
    {
        [Header("UI引用")]
        public GameObject formationPopup;           // 布阵Popup根对象
        public Transform formationSlotsParent;      // 槽位父对象（FormationSlots）
        public Transform treasureListContent;       // 宝物列表Content
        public GameObject treasureItemPrefab;       // 宝物Item Prefab
        public TextMeshProUGUI totalPowerText;      // 总战力文本
        public Button autoFormationButton;          // 一键上阵按钮
        public Button clearButton;                  // 一键下阵按钮
        public Button startBattleButton;            // 开始战斗按钮
        public Button closeButton;                  // 关闭按钮
        
        [Header("数据")]
        private List<TreasureInstance> playerTreasures = new List<TreasureInstance>();
        private string[] selectedTreasureIDs = new string[3];  // 选中的3个宝物ID
        private FormationSlot[] formationSlots = new FormationSlot[3];
        private List<FormationTreasureItem> treasureItems = new List<FormationTreasureItem>();
        private int selectedSlotIndex = -1;  // 当前选中的槽位索引（-1表示没有选中）
        
        private void Start()
        {
            // 初始化
            InitializeSlots();
            
            // 绑定按钮事件
            if (autoFormationButton != null)
                autoFormationButton.onClick.AddListener(AutoFormation);
            
            if (clearButton != null)
                clearButton.onClick.AddListener(ClearFormation);
            
            if (startBattleButton != null)
                startBattleButton.onClick.AddListener(StartBattle);
            
            if (closeButton != null)
                closeButton.onClick.AddListener(ClosePopup);
            
            // 默认关闭
            if (formationPopup != null)
                formationPopup.SetActive(false);
        }
        
        /// <summary>
        /// 初始化槽位
        /// </summary>
        private void InitializeSlots()
        {
            if (formationSlotsParent == null) return;
            
            for (int i = 0; i < 3; i++)
            {
                Transform slotTransform = formationSlotsParent.GetChild(i);
                if (slotTransform != null)
                {
                    formationSlots[i] = slotTransform.GetComponent<FormationSlot>();
                    if (formationSlots[i] != null)
                    {
                        formationSlots[i].Initialize(i, this);
                    }
                }
            }
        }
        
        /// <summary>
        /// 打开布阵界面
        /// </summary>
        public void OpenFormation()
        {
            if (formationPopup != null)
                formationPopup.SetActive(true);
            
            LoadPlayerTreasures();
            
            // 加载上次的阵容
            LoadLastFormation();
            
            UpdateUI();
        }
        
        /// <summary>
        /// 加载上次的阵容
        /// </summary>
        private void LoadLastFormation()
        {
            var playerData = DigManager.Instance?.Player;
            if (playerData == null || playerData.LastBattleFormation == null || playerData.LastBattleFormation.Count == 0)
            {
                Debug.Log("[BattleFormationManager] 没有上次的阵容数据");
                return;
            }
            
            // 清空当前选择
            for (int i = 0; i < 3; i++)
            {
                selectedTreasureIDs[i] = null;
                if (formationSlots[i] != null)
                {
                    formationSlots[i].ClearSlot();
                }
            }
            
            // 恢复上次的阵容
            for (int i = 0; i < playerData.LastBattleFormation.Count && i < 3; i++)
            {
                string treasureID = playerData.LastBattleFormation[i];
                
                // 确保玩家还拥有这个宝物
                if (!string.IsNullOrEmpty(treasureID) && playerTreasures.Exists(t => t.TreasureID == treasureID))
                {
                    selectedTreasureIDs[i] = treasureID;
                    if (formationSlots[i] != null)
                    {
                        formationSlots[i].SetTreasure(treasureID);
                    }
                    
                    Debug.Log($"[BattleFormationManager] 恢复槽位 {i} 的宝物: {treasureID}");
                }
            }
            
            Debug.Log($"[BattleFormationManager] 加载上次阵容完成");
        }
        
        /// <summary>
        /// 关闭布阵界面
        /// </summary>
        public void ClosePopup()
        {
            // ⭐⭐⭐ 如果是PVP战斗，先重新打开PVPChallengeListPopup（因为它被隐藏了）
            if (PVPSystem.PVPBattleConnector.Instance != null && PVPSystem.PVPBattleConnector.Instance.IsPVPBattle())
            {
                // ⭐ 使用includeInactive=true来查找已隐藏的对象
                var challengeListPanel = FindObjectOfType<PVPSystem.PVPChallengeListPanel>(true);
                if (challengeListPanel != null)
                {
                    challengeListPanel.gameObject.SetActive(true);
                    Debug.Log("[BattleFormationManager] ✅ 重新打开PVPChallengeListPopup");
                }
                else
                {
                    Debug.LogWarning("[BattleFormationManager] ⚠️ 找不到PVPChallengeListPanel！");
                }
            }
            
            // 然后关闭自己
            if (formationPopup != null)
            {
                formationPopup.SetActive(false);
                Debug.Log("[BattleFormationManager] ✅ 关闭BattleFormationPopup");
            }
        }
        
        /// <summary>
        /// 加载玩家拥有的宝物
        /// </summary>
        private void LoadPlayerTreasures()
        {
            playerTreasures.Clear();
            
            // 从DigManager获取玩家宝物
            if (DigManager.Instance?.Player?.Inventory != null)
            {
                playerTreasures.AddRange(DigManager.Instance.Player.Inventory);
                Debug.Log($"[BattleFormationManager] 加载玩家宝物，共 {playerTreasures.Count} 个");
            }
            
            // 生成宝物列表UI
            GenerateTreasureList();
        }
        
        /// <summary>
        /// 生成宝物列表UI
        /// </summary>
        private void GenerateTreasureList()
        {
            if (treasureListContent == null || treasureItemPrefab == null) return;
            
            // 清空旧的
            foreach (Transform child in treasureListContent)
            {
                Destroy(child.gameObject);
            }
            treasureItems.Clear();
            
            // 按战力排序（从高到低）
            var sortedTreasures = playerTreasures.OrderByDescending(t => CalculateTreasurePower(t)).ToList();
            
            // 生成新的
            foreach (var treasure in sortedTreasures)
            {
                GameObject itemObj = Instantiate(treasureItemPrefab, treasureListContent);
                FormationTreasureItem item = itemObj.GetComponent<FormationTreasureItem>();
                if (item != null)
                {
                    item.Initialize(treasure, this);
                    treasureItems.Add(item);
                }
            }
            
            Debug.Log($"[BattleFormationManager] 生成宝物列表UI，共 {treasureItems.Count} 个（已按战力排序）");
        }
        
        /// <summary>
        /// 选中槽位（等待玩家点击宝物）
        /// </summary>
        public void SelectSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= 3) return;
            
            // 取消之前选中的槽位
            if (selectedSlotIndex >= 0 && selectedSlotIndex < 3)
            {
                if (formationSlots[selectedSlotIndex] != null)
                {
                    formationSlots[selectedSlotIndex].SetSelected(false);
                }
            }
            
            // 选中新槽位
            selectedSlotIndex = slotIndex;
            if (formationSlots[selectedSlotIndex] != null)
            {
                formationSlots[selectedSlotIndex].SetSelected(true);
            }
            
            Debug.Log($"[BattleFormationManager] 选中槽位 {slotIndex}，等待选择宝物");
        }
        
        /// <summary>
        /// 点击宝物Item（将宝物放到选中的槽位）
        /// </summary>
        public void OnTreasureItemClick(string treasureID)
        {
            // 如果没有选中槽位，不做任何操作
            if (selectedSlotIndex < 0 || selectedSlotIndex >= 3)
            {
                Debug.LogWarning("[BattleFormationManager] 请先点击一个空槽位");
                return;
            }
            
            // 如果其他槽位已经有这个宝物，先清除
            for (int i = 0; i < 3; i++)
            {
                if (i != selectedSlotIndex && selectedTreasureIDs[i] == treasureID)
                {
                    selectedTreasureIDs[i] = null;
                    if (formationSlots[i] != null)
                        formationSlots[i].ClearSlot();
                }
            }
            
            // 设置到当前选中的槽位
            selectedTreasureIDs[selectedSlotIndex] = treasureID;
            if (formationSlots[selectedSlotIndex] != null)
            {
                formationSlots[selectedSlotIndex].SetTreasure(treasureID);
                formationSlots[selectedSlotIndex].SetSelected(false); // 取消选中状态
            }
            
            // 取消槽位选中
            selectedSlotIndex = -1;
            
            UpdateUI();
            
            Debug.Log($"[BattleFormationManager] 宝物 {treasureID} 上阵到槽位");
        }
        
        /// <summary>
        /// 取消选择槽位
        /// </summary>
        public void DeselectSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= 3) return;
            
            selectedTreasureIDs[slotIndex] = null;
            if (formationSlots[slotIndex] != null)
                formationSlots[slotIndex].ClearSlot();
            
            UpdateUI();
        }
        
        /// <summary>
        /// 一键上阵
        /// </summary>
        private void AutoFormation()
        {
            Debug.Log("[BattleFormationManager] 一键上阵...");
            
            // 清空当前选择
            for (int i = 0; i < 3; i++)
            {
                selectedTreasureIDs[i] = null;
                if (formationSlots[i] != null)
                {
                    formationSlots[i].ClearSlot();
                    Debug.Log($"[BattleFormationManager] 清空槽位 {i}");
                }
            }
            
            // 计算所有宝物的战力
            var sortedTreasures = playerTreasures
                .Select(t => new { Treasure = t, Power = CalculateTreasurePower(t) })
                .OrderByDescending(x => x.Power)
                .ToList();
            
            Debug.Log($"[BattleFormationManager] 可用宝物数量: {sortedTreasures.Count}");
            
            if (sortedTreasures.Count == 0)
            {
                Debug.LogWarning("[BattleFormationManager] ⚠️ 没有可用的宝物！");
                UpdateUI();
                return;
            }
            
            // 两阶段选择策略：
            // 第一阶段：尽量选择不同类型的宝物（最多遍历一次）
            // 第二阶段：如果还没选满3个，直接按战力选择剩余的
            
            HashSet<string> selectedTypes = new HashSet<string>();
            List<int> selectedIndices = new List<int>(); // 记录已选择的索引
            int selectedCount = 0;
            
            // 第一阶段：优先选择不同类型的宝物
            for (int i = 0; i < sortedTreasures.Count && selectedCount < 3; i++)
            {
                var item = sortedTreasures[i];
                string battleType = GetTreasureBattleType(item.Treasure);
                
                // 如果类型未选择过，直接选中
                if (!selectedTypes.Contains(battleType))
                {
                    selectedTreasureIDs[selectedCount] = item.Treasure.TreasureID;
                    if (formationSlots[selectedCount] != null)
                    {
                        formationSlots[selectedCount].SetTreasure(item.Treasure.TreasureID);
                    }
                    
                    selectedTypes.Add(battleType);
                    selectedIndices.Add(i);
                    selectedCount++;
                    
                    Debug.Log($"[BattleFormationManager] 第一阶段选择槽位{selectedCount}: {item.Treasure.Template?.treasureName}, 战力: {item.Power}, 类型: {battleType}");
                }
            }
            
            // 第二阶段：如果还没选满，直接按战力选择（不限制类型）
            if (selectedCount < 3)
            {
                Debug.Log($"[BattleFormationManager] 第一阶段只选了 {selectedCount} 个，开始第二阶段...");
                
                for (int i = 0; i < sortedTreasures.Count && selectedCount < 3; i++)
                {
                    // 跳过已选择的
                    if (selectedIndices.Contains(i)) continue;
                    
                    var item = sortedTreasures[i];
                    string battleType = GetTreasureBattleType(item.Treasure);
                    
                    selectedTreasureIDs[selectedCount] = item.Treasure.TreasureID;
                    if (formationSlots[selectedCount] != null)
                    {
                        formationSlots[selectedCount].SetTreasure(item.Treasure.TreasureID);
                    }
                    
                    selectedCount++;
                    
                    Debug.Log($"[BattleFormationManager] 第二阶段选择槽位{selectedCount}: {item.Treasure.Template?.treasureName}, 战力: {item.Power}, 类型: {battleType}");
                }
            }
            
            UpdateUI();
            
            Debug.Log($"[BattleFormationManager] ✅ 一键上阵完成，选择了 {selectedCount} 个宝物");
        }
        
        /// <summary>
        /// 一键下阵（清空所有槽位）
        /// </summary>
        private void ClearFormation()
        {
            Debug.Log("[BattleFormationManager] 一键下阵...");
            
            // 清空所有槽位
            for (int i = 0; i < 3; i++)
            {
                selectedTreasureIDs[i] = null;
                if (formationSlots[i] != null)
                {
                    formationSlots[i].ClearSlot();
                    Debug.Log($"[BattleFormationManager] 清空槽位 {i}");
                }
            }
            
            // 取消槽位选中状态
            if (selectedSlotIndex >= 0 && selectedSlotIndex < 3)
            {
                if (formationSlots[selectedSlotIndex] != null)
                {
                    formationSlots[selectedSlotIndex].SetSelected(false);
                }
                selectedSlotIndex = -1;
            }
            
            // 更新UI显示
            UpdateUI();
            
            Debug.Log("[BattleFormationManager] ✅ 一键下阵完成，所有槽位已清空");
        }
        
        /// <summary>
        /// 计算宝物战力
        /// </summary>
        private int CalculateTreasurePower(TreasureInstance treasure)
        {
            if (treasure == null) return 0;
            
            int power = 0;
            power += treasure.Level * 10;
            power += treasure.Star * 5;
            power += treasure.Quality * 2;
            
            // 稀有度加成
            var rarity = treasure.GetCurrentRarity();
            power += (int)rarity * 20;
            
            return power;
        }
        
        /// <summary>
        /// 获取宝物战斗类型
        /// </summary>
        private string GetTreasureBattleType(TreasureInstance treasure)
        {
            if (treasure?.Template == null) return "Balanced";
            
            var config = ConfigSystem.ConfigManager.Instance?.GetTreasureConfigByName(treasure.TreasureID);
            if (config != null && !string.IsNullOrEmpty(config.BattleType))
            {
                return config.BattleType;
            }
            
            return "Balanced";
        }
        
        /// <summary>
        /// 更新UI显示
        /// </summary>
        private void UpdateUI()
        {
            // 更新所有宝物Item的选中状态
            foreach (var item in treasureItems)
            {
                bool isSelected = System.Array.Exists(selectedTreasureIDs, id => id == item.TreasureID);
                item.SetSelected(isSelected);
            }
            
            // 更新总战力
            int totalPower = 0;
            for (int i = 0; i < 3; i++)
            {
                if (!string.IsNullOrEmpty(selectedTreasureIDs[i]))
                {
                    var treasure = playerTreasures.Find(t => t.TreasureID == selectedTreasureIDs[i]);
                    if (treasure != null)
                    {
                        totalPower += CalculateTreasurePower(treasure);
                    }
                }
            }
            
            if (totalPowerText != null)
            {
                totalPowerText.text = $"总战力: {totalPower}";
            }
        }
        
        /// <summary>
        /// 保存当前阵容到PlayerData
        /// </summary>
        private void SaveCurrentFormation(List<string> formationIDs)
        {
            var playerData = DigManager.Instance?.Player;
            if (playerData == null)
            {
                Debug.LogWarning("[BattleFormationManager] 无法保存阵容：玩家数据为空");
                return;
            }
            
            // 只保存非空的宝物ID
            playerData.LastBattleFormation.Clear();
            foreach (var id in formationIDs)
            {
                if (!string.IsNullOrEmpty(id))
                {
                    playerData.LastBattleFormation.Add(id);
                }
            }
            
            // 保存到磁盘
            DigManager.Instance?.SavePlayerData();
            
            Debug.Log($"[BattleFormationManager] 保存阵容成功：{string.Join(", ", playerData.LastBattleFormation)}");
        }
        
        /// <summary>
        /// 开始战斗
        /// </summary>
        private void StartBattle()
        {
            // ⭐⭐⭐ 移除：挑战契已在PVPBattlePreparePanel.OnBattleButtonClicked()中消耗
            // 避免重复扣除挑战契！
            // 正确的消耗时机：点击"开始战斗"按钮时（在PVPRankingManager_V2.Challenge()中）
            if (PVPSystem.PVPBattleConnector.Instance != null && PVPSystem.PVPBattleConnector.Instance.IsPVPBattle())
            {
                Debug.Log("[BattleFormationManager] 🎯 PVP战斗，挑战契已在准备阶段消耗");
            }
            
            // 检查是否至少选择了1个宝物，并保持槽位顺序
            List<string> selectedIDs = new List<string>();
            
            // 按槽位顺序添加，保持位置对应（slot1 -> battle slot1）
            for (int i = 0; i < 3; i++)
            {
                if (!string.IsNullOrEmpty(selectedTreasureIDs[i]))
                {
                    selectedIDs.Add(selectedTreasureIDs[i]);
                }
                else
                {
                    selectedIDs.Add(null); // 空槽位用null占位
                }
            }
            
            // 检查是否至少有一个宝物
            int actualCount = selectedIDs.Count(id => !string.IsNullOrEmpty(id));
            if (actualCount == 0)
            {
                Debug.LogWarning("[BattleFormationManager] ⚠️ 请至少选择一个宝物！");
                return;
            }
            
            Debug.Log($"[BattleFormationManager] 开始战斗，已选择 {actualCount} 个宝物");
            Debug.Log($"[BattleFormationManager] 槽位1: {selectedIDs[0] ?? "空"}, 槽位2: {selectedIDs[1] ?? "空"}, 槽位3: {selectedIDs[2] ?? "空"}");
            
            // 保存当前阵容到PlayerData
            SaveCurrentFormation(selectedIDs);
            
            // 获取敌人宝物数据
            List<string> enemyIDs = GetEnemyTreasureIDs();
            
            // 进入战斗
            if (BattleEntryController.Instance != null)
            {
                BattleEntryController.Instance.EnterBattle(selectedIDs, enemyIDs);
            }
            else
            {
                Debug.LogError("[BattleFormationManager] ❌ BattleEntryController.Instance 为空！");
            }
        }
        
        /// <summary>
        /// 获取敌人宝物ID列表
        /// </summary>
        private List<string> GetEnemyTreasureIDs()
        {
            // 检查是否是PVP战斗
            if (PVPSystem.PVPBattleConnector.Instance != null && PVPSystem.PVPBattleConnector.Instance.IsPVPBattle())
            {
                // 从PVPBattleConnector获取对手守擂宝物
                var defenseFormation = PVPSystem.PVPBattleConnector.Instance.GetOpponentDefenseFormation();
                
                if (defenseFormation != null && defenseFormation.Count > 0)
                {
                    Debug.Log($"[BattleFormationManager] 🎯 PVP战斗：对手守擂宝物 {string.Join(", ", defenseFormation)}");
                    return defenseFormation;
                }
                else
                {
                    Debug.LogWarning("[BattleFormationManager] ⚠️ PVP战斗但对手守擂阵容为空，使用默认敌人");
                }
            }
            
            // 非PVP战斗或数据无效，使用默认测试宝物
            var defaultEnemyIDs = new List<string> { "T_tongqian", "T_SilverBracelet", "T_CyanJadeRing" };
            Debug.Log($"[BattleFormationManager] 非PVP战斗：使用默认敌人宝物 {string.Join(", ", defaultEnemyIDs)}");
            return defaultEnemyIDs;
        }
    }
}

