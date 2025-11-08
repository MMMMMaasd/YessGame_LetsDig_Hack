using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class DigStatusManager : MonoBehaviour, IUIRefreshable
{
    public Image staminaBar;
    public TMP_Text staminaText; // 只显示剩余体力数字
    // public Button nextLandButton; // "再来一张"按钮
    public Button finishDigButton; // "结束挖掘"按钮
    public TMP_Text goldText;
    public TMP_Text landDeedText; // 🆕 地契数量显示
    public GameObject digFinishPopup; // 挖掘结束 弹窗
    public GameObject blackBackground; // 半透明黑色背景
    
    [Header("地块经验显示")]
    public LandExpUI landExpUI; // 地块经验UI组件
    
    public static DigStatusManager Instance { get; private set; }

    private int staminaLeft;
    private PersonalEquipDatabase equipDatabase;
    
    // 存储本次挖掘获得的宝物列表
    public List<TreasureInstance> dugTreasuresInThisSession = new List<TreasureInstance>();
    
    // 存储本次挖掘获得的物品列表（来自挖掘获得）
    public List<ItemInstance> dugItemInstancesInThisSession = new List<ItemInstance>();
    
    // 存储本次挖掘掉落的物品列表（来自概率掉落）
    public List<ItemSystem.ItemReward> dugItemsInThisSession = new List<ItemSystem.ItemReward>();
    
    // 标记是否已经显示了挖掘结束弹窗
    private bool hasShownFinishPopup = false;
    
    // 公共属性，用于访问当前体力值
    public int CurrentStamina => staminaLeft;

    void Awake()
    {
        Instance = this;
        // 优先查找场景中已存在的PersonalEquipDatabase引用
        equipDatabase = FindObjectOfType<PersonalEquipDatabase>();
        if (equipDatabase == null)
            equipDatabase = Resources.Load<PersonalEquipDatabase>("Data/PersonalEquipDatabase");
            
        // 如果没有在Inspector中设置Black背景，自动查找
        if (blackBackground == null)
        {
            blackBackground = GameObject.Find("Black");
            if (blackBackground == null)
            {
                Debug.LogWarning("找不到名为'Black'的半透明背景对象");
            }
        }
    }

    void Start()
    {
        ResetStaminaForNewLand();
        ResetDigSession(); // 重置本次挖掘记录
        if (finishDigButton != null)
            finishDigButton.onClick.AddListener(OnFinishDig);
        RefreshGold();
        RefreshLandDeed(); // 🆕 刷新地契显示
        
        // 🆕 初始化地块经验显示
        InitializeLandExpDisplay();
        
        // 监听玩家数据变化事件，实时更新金币和地契显示
        DigManager.OnPlayerDataChanged += RefreshGold;
        DigManager.OnPlayerDataChanged += RefreshLandDeed; // 🆕 监听地契变化
        
        // 🆕 监听地块经验变化事件，实时更新经验显示
        if (LandLevelManager.Instance != null)
        {
            LandLevelManager.Instance.OnLandExpGained += OnLandExpGained;
            LandLevelManager.Instance.OnLandLevelUp += OnLandLevelUp;
        }
        
        // 等待DigManager和UIRefreshManager初始化后再注册
        StartCoroutine(InitializeAfterManagers());
    }

    void Update()
    {
        RefreshStaminaBar();
    }
    
    
    private System.Collections.IEnumerator InitializeAfterManagers()
    {
        // 等待DigManager实例存在
        while (DigManager.Instance == null)
        {
            yield return null;
        }
        
        // 等待Player数据加载
        while (DigManager.Instance.Player == null)
        {
            yield return null;
        }
        
        // 等待UIRefreshManager创建
        while (UIRefreshManager.Instance == null)
        {
            yield return null;
        }
        
        // 注册到UI刷新管理器
        UIRefreshManager.Instance.RegisterUI(this);
    }
    
    void OnDestroy()
    {
        // 注销UI刷新管理器
        if (UIRefreshManager.Instance != null)
        {
            UIRefreshManager.Instance.UnregisterUI(this);
        }
        
        // 取消事件监听，避免内存泄漏
        DigManager.OnPlayerDataChanged -= RefreshGold;
        
        // 🆕 取消地块经验事件监听
        if (LandLevelManager.Instance != null)
        {
            LandLevelManager.Instance.OnLandExpGained -= OnLandExpGained;
            LandLevelManager.Instance.OnLandLevelUp -= OnLandLevelUp;
        }
    }
    

    public void ResetStaminaForNewLand()
    {
        if (equipDatabase == null)
        {
            equipDatabase = FindObjectOfType<PersonalEquipDatabase>();
            if (equipDatabase == null)
                equipDatabase = Resources.Load<PersonalEquipDatabase>("Data/PersonalEquipDatabase");
        }
        staminaLeft = DigManager.Instance.Player.GetTotalStamina(equipDatabase);
        RefreshStaminaBar();
    }

    public bool UseStamina()
    {
        if (staminaLeft > 0)
        {
            staminaLeft--;
            RefreshStaminaBar();
            
            // 检查体力是否耗尽
            if (staminaLeft <= 0)
            {
                // 延迟一帧显示弹窗，确保UI更新完成
                StartCoroutine(ShowDigFinishPopupDelayed());
            }
            
            return true;
        }
        RefreshStaminaBar();
        return false;
    }
    
    /// <summary>
    /// 恢复体力（供体力丹使用）
    /// </summary>
    /// <param name="amount">恢复的体力数量</param>
    /// <returns>实际恢复的体力数量</returns>
    public int RestoreStamina(int amount)
    {
        if (amount <= 0) return 0;
        
        // 获取最大体力
        int maxStamina = DigManager.Instance.Player.GetTotalStamina(equipDatabase);
        
        // 计算实际恢复数量
        int actualRestore = Mathf.Min(amount, maxStamina - staminaLeft);
        
        if (actualRestore > 0)
        {
            staminaLeft += actualRestore;
            RefreshStaminaBar();
            Debug.Log($"[DigStatusManager] 恢复体力 {actualRestore} 点，当前体力: {staminaLeft}/{maxStamina}");
        }
        
        return actualRestore;
    }
    
    /// <summary>
    /// 获取最大体力
    /// </summary>
    /// <returns>最大体力值</returns>
    public int GetMaxStamina()
    {
        if (DigManager.Instance?.Player != null)
        {
            return DigManager.Instance.Player.GetTotalStamina(equipDatabase);
        }
        return 0;
    }
    
    private System.Collections.IEnumerator ShowDigFinishPopupDelayed()
    {
        // 等待一帧确保UI更新完成，然后启动挖掘结束流程
        yield return new WaitForEndOfFrame();
        ShowDigFinishPopup();
    }

    public void RefreshStaminaBar()
    {
        if (equipDatabase == null)
        {
            equipDatabase = FindObjectOfType<PersonalEquipDatabase>();
            if (equipDatabase == null)
                equipDatabase = Resources.Load<PersonalEquipDatabase>("Data/PersonalEquipDatabase");
        }
        float current = staminaLeft;
        float max = DigManager.Instance.Player.GetTotalStamina(equipDatabase);
        if (staminaBar != null)
            staminaBar.fillAmount = current / max;
        if (staminaText != null)
            staminaText.text = ((int)current).ToString(); // 只显示剩余体力
    }

    public static void Refresh()
    {
        if (Instance != null)
            Instance.RefreshStaminaBar();
    }

    // "再来一张"按钮事件
    public void OnNextLand()
    {
        // 🆕 检查当前地块是否挖到任何对象（宝物或物品）
        bool hasDugAnyObject = false;
        if (DigManager.Instance != null && DigManager.Instance.CurrentLand != null)
        {
            // 检查宝物
            foreach (var treasure in DigManager.Instance.CurrentLand.Treasures)
            {
                if (treasure.IsDug)
                {
                    hasDugAnyObject = true;
                    break;
                }
            }
            
            // 检查物品
            if (!hasDugAnyObject && DigManager.Instance.CurrentLand.Items != null)
            {
                foreach (var item in DigManager.Instance.CurrentLand.Items)
                {
                    if (item.IsDug)
                    {
                        hasDugAnyObject = true;
                        break;
                    }
                }
            }
        }
        
        // 🆕 如果没有挖到任何对象，清零幸运值
        if (!hasDugAnyObject)
        {
            if (DigManager.Instance != null)
            {
                DigManager.Instance.ClearLuckValue();
                Debug.Log("当前地块没有挖到任何对象，幸运值已清零");
            }
        }
        else
        {
            Debug.Log($"当前地块挖到了对象，保持幸运值: {DigManager.Instance?.Player?.CurrentLuckValue}");
        }
        
        // 输出下一张地块的宝物概率（考虑幸运值加成）
        if (DigManager.Instance != null && DigManager.Instance.Player != null)
        {
            var player = DigManager.Instance.Player;
            var current_grade_id = DigManager.Instance.CurrentLandGradeID;
            
            Debug.Log($"下一张{current_grade_id}宝物概率 (幸运值:{player.CurrentLuckValue}):");
            
            if (GameConfigManager.Instance != null)
            {
                var treasureDrops = GameConfigManager.Instance.GetLandTreasureDrops(current_grade_id);
                if (treasureDrops != null && treasureDrops.Count > 0)
                {
                    // 确保所有宝物都已解析
                    foreach (var drop in treasureDrops)
                    {
                        if (drop.treasure == null && !string.IsNullOrEmpty(drop.treasureID))
                        {
                            drop.ResolveTreasure();
                        }
                    }
                    
                    Debug.Log($"该地块可抽取{treasureDrops.Count}种宝物:");
                    foreach (var drop in treasureDrops)
                    {
                        if (drop.treasure != null)
                        {
                            Debug.Log($"- {drop.treasure.treasureName} ({drop.treasure.Rarity}): {drop.probability * 100:F1}%");
                        }
                    }
                }
                else
                {
                    Debug.LogWarning($"地块{current_grade_id}没有配置宝物抽取列表");
                }
            }
        }
        
        // 检查玩家是否还有剩余地块
        bool hasRemainingLand = false;
        int remainingCount = 0;
        if (DigManager.Instance != null)
        {
            var player = DigManager.Instance.Player;
            var landID = DigManager.Instance.CurrentLandGradeID;
            
            // 获取玩家拥有的地块数量
            remainingCount = player.GetLandCount(landID);
            
            hasRemainingLand = remainingCount > 0;
        }
        
        // 根据是否有剩余地块决定扣费逻辑
        if (hasRemainingLand)
        {
            // 有剩余地块，不扣费，只减少拥有数量
            if (DigManager.Instance != null)
            {
                var player = DigManager.Instance.Player;
                var landID = DigManager.Instance.CurrentLandGradeID;
                
                // 减少对应地块的数量
                switch (landID)
                {
                    case "land_D": player.RemoveLandCount("land_D", 1); break;
                    case "land_C": player.RemoveLandCount("land_C", 1); break;
                    case "land_B": player.RemoveLandCount("land_B", 1); break;
                    case "land_A": player.RemoveLandCount("land_A", 1); break;
                    case "land_S": player.RemoveLandCount("land_S", 1); break;
                    case "land_SSS": player.RemoveLandCount("land_SSS", 1); break;
                    default: player.RemoveLandCount(landID, 1); break;
                }
                
                Debug.Log($"使用剩余地块，剩余数量: {remainingCount - 1}");
                DigManager.Instance.SavePlayerData();
            }
        }
        else
        {
            // 没有剩余地块，需要扣费
            int price = 100; // 默认D级地块价格，可根据当前地块等级调整
            string landID = DigManager.Instance != null ? DigManager.Instance.CurrentLandGradeID : "land_D";
            if (GameConfigManager.Instance != null)
            {
                price = GameConfigManager.Instance.GetLandPrice(landID);
            }
            else
            {
                // 默认价格
                switch (landID)
                {
                    case "land_D": price = 100; break;
                    case "land_C": price = 200; break;
                    case "land_B": price = 500; break;
                    case "land_A": price = 1000; break;
                    case "land_S": price = 2000; break;
                    case "land_SSS": price = 5000; break;
                    default: price = 100; break;
                }
            }
            
            if (DigManager.Instance != null && DigManager.Instance.SpendGold(price))
            {
                Debug.Log($"购买地块，花费: {price}金币");
            }
            else
            {
                Debug.Log("金币不足，无法再来一块");
                return; // 金币不足，不重新加载场景
            }
        }
        
        // 重新加载当前挖掘场景
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // "结束挖掘"按钮事件
    public void OnFinishDig()
    {
        // 退出地块界面时清零幸运值
        ClearLuckValueOnExit();
        
        // 返回地块购买界面
        SceneManager.LoadScene("地块购买");
    }
    
    /// <summary>
    /// 退出地块界面时清零幸运值的统一方法
    /// </summary>
    public static void ClearLuckValueOnExit()
    {
        if (LuckValueManager.Instance != null)
        {
            LuckValueManager.Instance.ClearLuckValueOnExitDigScene();
            Debug.Log("[DigStatusManager] 退出地块界面，幸运值已清零");
        }
        else if (DigManager.Instance != null)
        {
            // 备用方案
            DigManager.Instance.ClearLuckValue();
            Debug.Log("[DigStatusManager] 退出地块界面，幸运值已清零（备用方案）");
        }
    }

    
    /// <summary>
    /// 初始化地块经验显示
    /// </summary>
    private void InitializeLandExpDisplay()
    {
        if (landExpUI != null && DigManager.Instance?.CurrentLand != null)
        {
            landExpUI.SetDisplayMode(false, false); // 挖掘界面只显示基本信息
            landExpUI.UpdateLandExpDisplay(DigManager.Instance.CurrentLand.LandID);
            Debug.Log($"[DigStatusManager] 初始化地块经验显示: {DigManager.Instance.CurrentLand.LandID}");
        }
    }
    
    /// <summary>
    /// 刷新地块经验显示（每次挖掘后调用）
    /// </summary>
    public void RefreshLandExpDisplay()
    {
        if (landExpUI != null && DigManager.Instance?.CurrentLand != null)
        {
            landExpUI.RefreshDisplay();
            Debug.Log($"[DigStatusManager] 刷新地块经验显示: {DigManager.Instance.CurrentLand.LandID}");
        }
    }
    
    /// <summary>
    /// 地块获得经验时的事件处理
    /// </summary>
    private void OnLandExpGained(string landID, int expGained)
    {
        // 只有当前地块的经验变化才刷新UI
        if (DigManager.Instance?.CurrentLand != null && DigManager.Instance.CurrentLand.LandID == landID)
        {
            Debug.Log($"[DigStatusManager] 地块 {landID} 获得 {expGained} 经验，刷新UI");
            RefreshLandExpDisplay();
        }
    }
    
    /// <summary>
    /// 地块升级时的事件处理
    /// </summary>
    private void OnLandLevelUp(string landID, int newLevel)
    {
        // 只有当前地块升级才处理
        if (DigManager.Instance?.CurrentLand != null && DigManager.Instance.CurrentLand.LandID == landID)
        {
            Debug.Log($"[DigStatusManager] 🎉 地块 {landID} 升级到 {newLevel} 级！播放升级效果");
            RefreshLandExpDisplay();
            
            // 播放升级特效
            if (landExpUI != null)
            {
                landExpUI.PlayLevelUpEffect();
            }
        }
    }
    
    /// <summary>
    /// 实现IUIRefreshable接口 - 由UIRefreshManager调用
    /// </summary>
    public void RefreshUI()
    {
        RefreshGold();
        RefreshLandDeed(); // 🆕 刷新地契
        RefreshLandExpDisplay();
    }
    
    void RefreshGold()
    {
        if (goldText != null && DigManager.Instance != null && DigManager.Instance.Player != null)
        {
            goldText.text = ItemSystem.NumberFormatter.FormatNumber(DigManager.Instance.Player.Gold);
            // Debug.Log($"[DigStatusManager] 刷新金币显示: {DigManager.Instance.Player.Gold}");
        }
    }
    
    /// <summary>
    /// 🆕 刷新地契数量显示
    /// </summary>
    void RefreshLandDeed()
    {
        if (landDeedText != null && ItemSystem.ItemManager.Instance != null)
        {
            int landDeedCount = ItemSystem.ItemManager.Instance.GetItemAmount(1); // 地契ID为1
            landDeedText.text = ItemSystem.NumberFormatter.FormatNumber(landDeedCount);
            // Debug.Log($"[DigStatusManager] 刷新地契显示: {landDeedCount}");
        }
    }
    
    // 检查挖掘是否结束（体力耗尽或宝物全部挖出）
    public bool CheckDigFinished()
    {
        // 如果已经显示过弹窗，直接返回false避免重复触发
        if (hasShownFinishPopup)
            return false;
            
        // 体力耗尽
        if (staminaLeft <= 0)
        {
            return true;
        }
        
        // 所有宝物和物品都被挖出
        if (DigManager.Instance != null && DigManager.Instance.CurrentLand != null)
        {
            if (!DigManager.Instance.CurrentLand.HasUndugTreasuresOrItems())
            {
                return true;
            }
        }
        
        return false;
    }
    
    // 显示挖掘结束流程：先显示黑色背景，等待1秒，然后显示弹窗
    public void ShowDigFinishPopup()
    {
        if (hasShownFinishPopup)
        {
            Debug.Log("挖掘结束弹窗已经显示过，跳过重复显示");
            return;
        }
        
        // 标记已经显示过弹窗流程
        hasShownFinishPopup = true;
        
        // 启动挖掘结束流程
        Debug.Log("开始显示挖掘结束弹窗序列");
        StartCoroutine(DigFinishSequence());
    }
    
    // 挖掘结束序列
    private System.Collections.IEnumerator DigFinishSequence()
    {
        // 第一步：等待1秒再开始显示结束序列
        Debug.Log("挖掘结束，等待1秒后显示结束弹窗序列");
        yield return new WaitForSeconds(1f);
        
        // 第二步：显示半透明黑色背景
        if (blackBackground != null)
        {
            blackBackground.SetActive(true);
            Debug.Log("显示挖掘结束黑色背景");
        }
        else
        {
            Debug.LogWarning("黑色背景对象未找到，跳过背景显示");
        }
        
        // 第三步：等待0.5秒
        yield return new WaitForSeconds(0.5f);
        
        // 第四步：处理挖掘到的物品（仅转换为ItemReward用于UI显示，已在GridCell中立即添加到背包）
        List<ItemSystem.ItemReward> itemRewardsForUI = new List<ItemSystem.ItemReward>();
        if (dugItemInstancesInThisSession.Count > 0)
        {
            Debug.Log($"[DigStatusManager] 本次挖掘获得 {dugItemInstancesInThisSession.Count} 个物品（已在挖出时立即添加到背包）：");
            foreach (var itemInstance in dugItemInstancesInThisSession)
            {
                // 将ItemInstance转换为ItemReward用于UI显示
                var itemReward = new ItemSystem.ItemReward(itemInstance.ItemID, itemInstance.Amount, itemInstance.DisplayName);
                itemRewardsForUI.Add(itemReward);
                
                Debug.Log($"[DigStatusManager]   - {itemInstance.DisplayName} x{itemInstance.Amount}");
                
                // 🔴 已移除：不在这里添加物品，因为已在GridCell.OnClick()中立即添加
                // 物品已在GridCell第340行立即添加到背包
            }
        }
        else
        {
            Debug.Log("[DigStatusManager] 本次挖掘没有获得任何物品");
        }
        
        // 保存转换后的物品列表用于UI显示
        dugItemsInThisSession = itemRewardsForUI;
        
        // 第五步：先设置弹窗内容（在宝物被收集到数据库之前）
        if (digFinishPopup != null)
        {
            // 获取弹窗管理器
            DigFinishPopupManager popupManager = digFinishPopup.GetComponent<DigFinishPopupManager>();
            if (popupManager == null)
            {
                popupManager = digFinishPopup.AddComponent<DigFinishPopupManager>();
                Debug.LogError("DigFinishPopup prefab 未设置 DigFinishPopupManager");
            }
            
            // 设置弹窗内容（包含宝物和物品）
            popupManager.SetupPopup(dugTreasuresInThisSession, dugItemsInThisSession);
            Debug.Log("设置挖掘结束弹窗内容（包含宝物和物品）");
        }
        
        // 第六步：检查是否挖到宝物，如果没有则清零幸运值
        if (dugTreasuresInThisSession.Count == 0 && dugItemsInThisSession.Count == 0)
        {
            Debug.Log("[DigStatusManager] 本次挖掘没有获得任何宝物或物品，清零幸运值");
            if (LuckValueManager.Instance != null)
            {
                LuckValueManager.Instance.ClearLuckValueForEmptyLand();
            }
        }
        
        // 第七步：宝物已在GridCell中立即收集，这里不需要再次收集
        if (dugTreasuresInThisSession.Count > 0)
        {
            Debug.Log($"[DigStatusManager] 本次挖掘获得 {dugTreasuresInThisSession.Count} 个宝物（已在挖出时立即添加到背包）");
            // 🔴 已移除：不在这里收集宝物，因为已在GridCell.OnClick()中立即收集
            // 宝物已在GridCell第280行立即收集到背包
        }
        
        // 🆕 第七点五步：强制保存所有数据（确保在显示弹窗前数据已完全持久化）
        // 注意：SavePlayerData会保存所有玩家数据，包括宝物、物品、金币等
        if (DigManager.Instance != null)
        {
            DigManager.Instance.SavePlayerData();
            Debug.Log($"[DigStatusManager] ✅ 挖掘完成，数据已强制保存（宝物: {dugTreasuresInThisSession.Count}个，物品: {dugItemsInThisSession.Count}个）");
        }
        
        // 第八步：显示弹窗
        if (digFinishPopup != null)
        {
            digFinishPopup.SetActive(true);
            Debug.Log("显示挖掘结束弹窗");
            
            // 弹窗激活后，更新UI显示
            var popupManager = digFinishPopup.GetComponent<DigFinishPopupManager>();
            if (popupManager != null)
            {
                popupManager.UpdateUIAfterActivation();
            }
        }
        else
        {
            Debug.LogError("找不到DigFinishPopup对象");
        }
    }
    
    // 添加本次挖掘获得的宝物
    public void AddDugTreasure(TreasureInstance treasure)
    {
        if (treasure != null && !dugTreasuresInThisSession.Contains(treasure))
        {
            dugTreasuresInThisSession.Add(treasure);
        }
    }
    
    // 添加本次挖掘获得的物品
    public void AddDugItem(ItemInstance item)
    {
        if (item != null && !dugItemInstancesInThisSession.Contains(item))
        {
            dugItemInstancesInThisSession.Add(item);
        }
    }
    
    // 重置本次挖掘记录
    public void ResetDigSession()
    {
        dugTreasuresInThisSession.Clear();
        dugItemInstancesInThisSession.Clear(); // 清空挖掘物品记录
        dugItemsInThisSession.Clear(); // 清空掉落物品记录
        hasShownFinishPopup = false; // 重置弹窗显示标志
        
        // 隐藏黑色背景（如果显示了的话）
        if (blackBackground != null)
        {
            blackBackground.SetActive(false);
        }
    }
}
