using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;

namespace GuildSystem
{
    /// <summary>
    /// 🆕 待领取宝箱弹窗 - 显示可领取的宝物列表
    /// </summary>
    public class MineTreasureClaimPopout : MonoBehaviour
    {
        [Header("UI元素")]
        public TMP_Text titleText;                // 标题："待领取宝箱"
        public TMP_Text treasureListText;         // 宝物列表文本
        public Button claimAllButton;             // 一键领取按钮
        public Button closeButton;                // 关闭按钮
        
        private GuildMineInfo currentMineInfo;
        private List<UncollectedMineTreasure> unclaimedTreasures = new List<UncollectedMineTreasure>();
        private List<UncollectedMineItem> unclaimedItems = new List<UncollectedMineItem>();
        
        private void Start()
        {
            SetupButtons();
        }
        
        private void SetupButtons()
        {
            if (claimAllButton != null)
                claimAllButton.onClick.AddListener(OnClaimAllClicked);
            
            if (closeButton != null)
                closeButton.onClick.AddListener(OnCloseClicked);
        }
        
        /// <summary>
        /// 🆕 刷新UI显示
        /// </summary>
        public void RefreshUI(GuildMineInfo mineInfo)
        {
            currentMineInfo = mineInfo;
            
            if (titleText != null)
                titleText.text = "待领取宝箱";
            
            // 获取玩家数据
            var player = DigManager.Instance?.Player;
            if (player == null)
            {
                Debug.LogWarning("[MineTreasureClaimPopout] 无法获取玩家数据");
                return;
            }
            
            Debug.Log($"[MineTreasureClaimPopout] 刷新待领取宝箱UI...");
            Debug.Log($"  - 公会待领取宝物总数: {mineInfo.uncollectedTreasures.Count}");
            Debug.Log($"  - 公会待领取物品总数: {mineInfo.uncollectedItems.Count}");
            Debug.Log($"  - 玩家已领取宝物数: {player.ClaimedMineTreasureIDs.Count}");
            Debug.Log($"  - 玩家已领取物品数: {player.ClaimedMineItemIDs.Count}");
            
            // 筛选未领取的宝物
            unclaimedTreasures = mineInfo.uncollectedTreasures
                .Where(t => !player.ClaimedMineTreasureIDs.Contains(t.treasureUniqueID))
                .ToList();
            
            // 🆕 筛选未领取的物品
            unclaimedItems = mineInfo.uncollectedItems
                .Where(i => !player.ClaimedMineItemIDs.Contains(i.itemUniqueID))
                .ToList();
            
            Debug.Log($"[MineTreasureClaimPopout] 筛选后:");
            Debug.Log($"  - 玩家可领取宝物数: {unclaimedTreasures.Count}");
            Debug.Log($"  - 玩家可领取物品数: {unclaimedItems.Count}");
            
            // 更新宝物和物品列表文本
            UpdateTreasureListText();
            
            // 更新按钮状态
            if (claimAllButton != null)
            {
                int totalUnclaimed = unclaimedTreasures.Count + unclaimedItems.Count;
                claimAllButton.interactable = totalUnclaimed > 0;
                var buttonText = claimAllButton.GetComponentInChildren<TMP_Text>();
                if (buttonText != null)
                {
                    buttonText.text = totalUnclaimed > 0 ? 
                        $"领取全部 ({totalUnclaimed})" : "暂无可领取";
                }
            }
        }
        
        /// <summary>
        /// 🆕 更新宝物和物品列表文本
        /// </summary>
        private void UpdateTreasureListText()
        {
            if (treasureListText == null)
                return;
            
            if (unclaimedTreasures.Count == 0 && unclaimedItems.Count == 0)
            {
                treasureListText.text = "暂无待领取的宝物和物品";
                return;
            }
            
            string listText = "待领取的宝物和物品：\n\n";
            
            // 显示宝物
            if (unclaimedTreasures.Count > 0)
            {
                listText += "【宝物】\n";
                foreach (var uncollected in unclaimedTreasures)
                {
                    var treasure = TreasureAdapter.GetTreasureByID(uncollected.treasureID);
                    if (treasure != null)
                    {
                        string rarityStr = treasure.Rarity.ToString();
                        listText += $"  [{rarityStr}] {treasure.treasureName}\n";
                        listText += $"    挖掘者：{uncollected.diggerPlayerName} (第{uncollected.layer}层)\n";
                    }
                }
                listText += "\n";
            }
            
            // 🆕 显示物品
            if (unclaimedItems.Count > 0)
            {
                listText += "【物品】\n";
                foreach (var uncollected in unclaimedItems)
                {
                    var itemConfig = ItemSystem.ItemManager.Instance?.GetItemConfig(uncollected.itemID);
                    if (itemConfig != null)
                    {
                        listText += $"  {itemConfig.DisplayName} x{uncollected.count}\n";
                        listText += $"    挖掘者：{uncollected.diggerPlayerName} (第{uncollected.layer}层)\n";
                    }
                }
            }
            
            treasureListText.text = listText.TrimEnd();
        }
        
        /// <summary>
        /// 点击一键领取按钮
        /// </summary>
        private void OnClaimAllClicked()
        {
            if (unclaimedTreasures.Count == 0 && unclaimedItems.Count == 0)
                return;
            
            var player = DigManager.Instance?.Player;
            if (player == null)
            {
                Debug.LogWarning("[MineTreasureClaimPopout] 无法获取玩家数据");
                return;
            }
            
            int claimedTreasureCount = 0;
            int claimedItemCount = 0;
            
            // 领取所有宝物
            foreach (var uncollected in unclaimedTreasures)
            {
                var treasure = TreasureAdapter.GetTreasureByID(uncollected.treasureID);
                if (treasure != null)
                {
                    // 🆕 检查玩家是否已经拥有这个宝物
                    bool alreadyOwned = player.Inventory.Any(t => t.TreasureID == treasure.Treasure_ID);
                    
                    if (alreadyOwned)
                    {
                        // 已拥有 → 给玩家该宝物的灵魄道具
                        int essenceItemID = 2000 + uncollected.treasureID; // 灵魄ItemID = 2000 + 宝物ID
                        
                        if (player.PlayerItems.ContainsKey(essenceItemID))
                        {
                            player.PlayerItems[essenceItemID].Quantity += 1;
                        }
                        else
                        {
                            player.PlayerItems[essenceItemID] = new ItemSystem.PlayerItem(essenceItemID, 1);
                        }
                        
                        Debug.Log($"[MineTreasureClaimPopout] ✅ 领取重复宝物 → 转化为灵魄: {treasure.treasureName}灵魄 (ItemID:{essenceItemID})");
                    }
                    else
                    {
                        // 未拥有 → 创建新的宝物实例
                        var treasureInstance = new TreasureInstance(treasure.Treasure_ID);
                        treasureInstance.Level = 1;
                        treasureInstance.Exp = 0;
                        player.Inventory.Add(treasureInstance);
                        
                        Debug.Log($"[MineTreasureClaimPopout] ✅ 领取新宝物: {treasure.treasureName}");
                    }
                    
                    // 记录已领取
                    player.ClaimedMineTreasureIDs.Add(uncollected.treasureUniqueID);
                    claimedTreasureCount++;
                }
            }
            
            // 🆕 领取所有物品
            foreach (var uncollected in unclaimedItems)
            {
                var itemConfig = ItemSystem.ItemManager.Instance?.GetItemConfig(uncollected.itemID);
                if (itemConfig != null)
                {
                    // 添加到玩家背包
                    if (player.PlayerItems.ContainsKey(uncollected.itemID))
                    {
                        player.PlayerItems[uncollected.itemID].Quantity += uncollected.count;
                    }
                    else
                    {
                        player.PlayerItems[uncollected.itemID] = new ItemSystem.PlayerItem(uncollected.itemID, uncollected.count);
                    }
                    
                    // 记录已领取
                    player.ClaimedMineItemIDs.Add(uncollected.itemUniqueID);
                    
                    claimedItemCount++;
                    Debug.Log($"[MineTreasureClaimPopout] ✅ 领取物品: {itemConfig.DisplayName} x{uncollected.count}");
                }
            }
            
            // 保存玩家数据
            DigManager.Instance.SavePlayerData();
            
            // 显示提示
            Debug.Log($"[MineTreasureClaimPopout] 成功领取 {claimedTreasureCount} 个宝物，{claimedItemCount} 个物品！");
            
            // 刷新UI
            RefreshUI(currentMineInfo);
            
            // 通知父级UI刷新
            var mineInfoPopout = GetComponentInParent<MineInfoPopout>();
            if (mineInfoPopout != null)
            {
                mineInfoPopout.RefreshUI();
            }
        }
        
        /// <summary>
        /// 点击关闭按钮
        /// </summary>
        private void OnCloseClicked()
        {
            gameObject.SetActive(false);
        }
    }
}
