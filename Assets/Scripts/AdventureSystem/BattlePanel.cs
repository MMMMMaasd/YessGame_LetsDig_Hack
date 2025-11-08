using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
namespace AdventureSystem
{
    /// <summary>
    /// 斗宝战斗弹出面板管理器
    /// </summary>
    public class BattlePanel : MonoBehaviour
    {
        [Header("面板控制")]
        [SerializeField] private GameObject panelRoot;                  // 面板根对象
        
        [Header("UI组件")]
        [SerializeField] private TextMeshProUGUI levelNameText;         // 关卡名称
        [SerializeField] private Image enemyIllustrationImage;          // 敌人插画（右上角）
        [SerializeField] private Image playerIllustrationImage;         // 玩家插画（左下角）
        [SerializeField] private TextMeshProUGUI enemyNetWorthText;     // 敌人身价（左上角）
        [SerializeField] private TextMeshProUGUI playerNetWorthText;    // 玩家身价（右下角）
        
        [Header("战斗控制")]
        [SerializeField] private Button skipBattleButton;               // 跳过战斗按钮
        
        [Header("伤害飘字")]
        [SerializeField] private Transform damagePopupParent;           // 伤害飘字父物体
        [SerializeField] private GameObject damagePopupPrefab;          // 伤害飘字预制体
        
        [Header("战斗结果弹窗")]
        [SerializeField] private GameObject victoryPopup;               // 胜利弹窗GameObject
        [SerializeField] private GameObject defeatPopup;                // 失败弹窗GameObject
        [SerializeField] private Transform victoryRewardContainer;     // 胜利弹窗的奖励容器（GridLayoutGroup）
        [SerializeField] private GameObject itemSlotPrefab;             // ItemSlot预制体（和背包界面使用相同的预制体）
        [SerializeField] private Button victoryBackgroundButton;        // 胜利弹窗背景按钮
        [SerializeField] private Button defeatBackgroundButton;         // 失败弹窗背景按钮
        
        // 战斗数据
        private Level currentLevel;
        private int playerCurrentNetWorth;
        private int enemyCurrentNetWorth;
        private int playerTotalNetWorth;
        private int enemyTotalNetWorth;
        
        // 战斗状态
        private bool isBattleActive = false;
        private bool isBattleFinished = false;
        private int currentRound = 0;
        
        // 战斗速度控制
        private float tickInterval = 0.2f; // 基础tick间隔（秒）- 快速战斗
        
        // 回调函数
        private System.Action<bool> onBattleComplete;
        
        // 当前战斗获得的奖励
        private List<(string rewardName, int amount)> currentBattleRewards = new List<(string, int)>();
        
        void Awake()
        {
            // 初始化UI事件
            skipBattleButton.onClick.AddListener(OnSkipBattle);
            victoryBackgroundButton.onClick.AddListener(OnVictoryPopupClose);
            defeatBackgroundButton.onClick.AddListener(OnDefeatPopupClose);
            
            Debug.Log("[BattlePanel] Awake - 组件已初始化");
        }
        
        void Start()
        {
            // 确保整个BattlePanel GameObject完全隐藏
            gameObject.SetActive(false);
            
            // 确保结果弹窗初始隐藏
            if (victoryPopup != null) victoryPopup.SetActive(false);
            if (defeatPopup != null) defeatPopup.SetActive(false);
            
            Debug.Log("[BattlePanel] Start - 战斗面板和结果弹窗已隐藏");
        }
        
        /// <summary>
        /// 显示战斗面板并开始战斗
        /// </summary>
        public void ShowBattlePanel(Level level, System.Action<bool> onComplete = null)
        {
            Debug.Log("[BattlePanel] ShowBattlePanel 被调用");
            
            currentLevel = level;
            onBattleComplete = onComplete;
            
            Debug.Log($"[BattlePanel] 设置关卡: {level.EnemyName}");
            
            // 获取玩家身价
            playerTotalNetWorth = GetPlayerNetWorth();
            enemyTotalNetWorth = level.EnemyNetWorth;
            
            // 设置当前身价（使用真实的玩家身价）
            playerCurrentNetWorth = playerTotalNetWorth;
            enemyCurrentNetWorth = enemyTotalNetWorth;
            
            // 🔧 修复：不再预先计算战斗结果，让战斗真正进行
            Debug.Log($"[BattlePanel] 开始战斗 - 玩家身价: {playerTotalNetWorth}, 敌人身价: {enemyTotalNetWorth}");
            
            // 显示整个BattlePanel GameObject
            Debug.Log($"[BattlePanel] 显示整个战斗面板GameObject - gameObject.SetActive(true)");
            gameObject.SetActive(true);
            
            // 确保内部组件正确状态
            if (panelRoot != null) panelRoot.SetActive(true);
            if (victoryPopup != null) victoryPopup.SetActive(false);
            if (defeatPopup != null) defeatPopup.SetActive(false);
            if (skipBattleButton != null) skipBattleButton.gameObject.SetActive(true); // 跳过按钮从开始就显示
            
            // 验证面板是否真的显示了
            Debug.Log($"[BattlePanel] 面板状态检查 - gameObject.activeSelf: {gameObject.activeSelf}, panelRoot.activeSelf: {panelRoot?.activeSelf}");
            
            // 初始化UI
            InitializeBattleUI();
            
            // 直接开始战斗，不延时
            StartCoroutine(BattleLoop());
        }
        
        /// <summary>
        /// 初始化战斗UI
        /// </summary>
        void InitializeBattleUI()
        {
            // 设置关卡名称
            levelNameText.text = $"{currentLevel.ChapterName}{currentLevel.LevelNumber} - {currentLevel.EnemyName}";
            
            // 更新身价显示
            UpdateNetWorthDisplay();
            
            // 加载敌人插画
            LoadEnemyIllustration();
            
            // 加载玩家插画
            LoadPlayerIllustration();
        }
        
        /// <summary>
        /// 获取玩家总身价（现在直接使用NetWorth属性）
        /// </summary>
        int GetPlayerNetWorth()
        {
            if (DigManager.Instance != null && DigManager.Instance.Player != null)
            {
                var playerData = DigManager.Instance.Player;
                int netWorth = (int)playerData.NetWorth;
                Debug.Log($"[BattlePanel] 玩家总身价: {netWorth} (来自{playerData.Inventory.Count}个宝物)");
                return netWorth;
            }
            else
            {
                Debug.LogWarning("[BattlePanel] 无法获取玩家数据，使用临时身价");
                return 100000; // fallback值
            }
        }
        
        /// <summary>
        /// 更新身价显示
        /// </summary>
        void UpdateNetWorthDisplay()
        {
            enemyNetWorthText.text = $"身价：{NetWorthFormatter.FormatNetWorth(enemyCurrentNetWorth)}";
            playerNetWorthText.text = $"身价：{NetWorthFormatter.FormatNetWorth(playerCurrentNetWorth)}";
        }
        
        /// <summary>
        /// 加载敌人插画
        /// </summary>
        void LoadEnemyIllustration()
        {
            currentLevel.LoadEnemyIllustration((sprite) =>
            {
                if (sprite != null && enemyIllustrationImage != null)
                {
                    enemyIllustrationImage.sprite = sprite;
                }
            });
        }
        
        /// <summary>
        /// 加载玩家插画
        /// </summary>
        void LoadPlayerIllustration()
        {
            string playerIconPath = "player_default"; // 默认头像
            
            if (DigManager.Instance != null && DigManager.Instance.Player != null)
            {
                var playerData = DigManager.Instance.Player;
                if (!string.IsNullOrEmpty(playerData.PlayerIconPath))
                {
                    playerIconPath = playerData.PlayerIconPath;
                }
            }
            
            Debug.Log($"[BattlePanel] 加载玩家插画: {playerIconPath}");
            
            Addressables.LoadAssetAsync<Sprite>(playerIconPath).Completed += (handle) =>
            {
                if (handle.Status == AsyncOperationStatus.Succeeded)
                {
                    if (playerIllustrationImage != null)
                    {
                        playerIllustrationImage.sprite = handle.Result;
                    }
                }
                else
                {
                    Debug.LogError($"[BattlePanel] 无法加载玩家插画: {playerIconPath}");
                }
            };
        }
        
        
        /// <summary>
        /// 战斗循环
        /// </summary>
        IEnumerator BattleLoop()
        {
            isBattleActive = true;
            currentRound = 0;
            
            Debug.Log($"[BattlePanel] 战斗循环开始 - 玩家初始身价: {playerCurrentNetWorth}, 敌人初始身价: {enemyCurrentNetWorth}");
            
            // 清理之前可能残留的DamagePopup
            ClearAllDamagePopups();
            
            while (isBattleActive && !isBattleFinished)
            {
                currentRound++;
                
                Debug.Log($"[BattlePanel] 开始第 {currentRound} 回合");
                
                // 执行一次tick
                yield return StartCoroutine(ExecuteBattleTick());
                
                // 检查战斗是否结束
                if (playerCurrentNetWorth <= 0 || enemyCurrentNetWorth <= 0)
                {
                    Debug.Log($"[BattlePanel] 战斗结束条件触发 - 玩家: {playerCurrentNetWorth}, 敌人: {enemyCurrentNetWorth}");
                    EndBattle();
                    break;
                }
            }
        }
        
        /// <summary>
        /// 执行战斗tick
        /// </summary>
        IEnumerator ExecuteBattleTick()
        {
            const int damagePerTick = 100; // 改成每次扣减100
            
            Debug.Log($"[BattlePanel] Tick开始 - 减少前 玩家: {playerCurrentNetWorth}, 敌人: {enemyCurrentNetWorth}");
            
            // 🔧 修复：双方同时减少身价，但不能小于0
            int playerDamage = Mathf.Min(damagePerTick, playerCurrentNetWorth);
            int enemyDamage = Mathf.Min(damagePerTick, enemyCurrentNetWorth);
            
            playerCurrentNetWorth = Mathf.Max(0, playerCurrentNetWorth - damagePerTick);
            enemyCurrentNetWorth = Mathf.Max(0, enemyCurrentNetWorth - damagePerTick);
            
            Debug.Log($"[BattlePanel] 伤害计算 - 玩家受到 {playerDamage} 伤害, 敌人受到 {enemyDamage} 伤害");
            Debug.Log($"[BattlePanel] Tick结束 - 减少后 玩家: {playerCurrentNetWorth}, 敌人: {enemyCurrentNetWorth}");
            
            // 🔧 修复：显示伤害飘字（显示实际伤害值）
            if (playerDamage > 0)
                ShowDamagePopup(playerNetWorthText.transform, playerDamage, true); // true表示玩家侧
            if (enemyDamage > 0)
                ShowDamagePopup(enemyNetWorthText.transform, enemyDamage, false); // false表示敌人侧
            
            // 更新身价显示
            UpdateNetWorthDisplay();
            
            // 等待固定时间（快速战斗）
            Debug.Log($"[BattlePanel] Tick等待时间: {tickInterval} 秒");
            yield return new WaitForSeconds(tickInterval);
        }
        
        /// <summary>
        /// 显示伤害飘字
        /// </summary>
        void ShowDamagePopup(Transform target, int damage, bool isPlayer = true)
        {
            Debug.Log($"[BattlePanel] ShowDamagePopup调用 - 伤害: {damage}, 目标: {target?.name}");
            
            if (damagePopupPrefab == null)
            {
                Debug.LogError("[BattlePanel] damagePopupPrefab未设置！请在Inspector中配置");
                return;
            }
            
            if (damagePopupParent == null)
            {
                Debug.LogError("[BattlePanel] damagePopupParent未设置！请在Inspector中配置");
                return;
            }
            
            if (target == null)
            {
                Debug.LogError("[BattlePanel] target为空，无法显示飘字");
                return;
            }
            
            // 🔧 修复：直接在damagePopupParent下创建飘字，使用本地坐标
            GameObject popup = Instantiate(damagePopupPrefab, damagePopupParent);
            Debug.Log($"[BattlePanel] 飘字预制体已创建: {popup.name}");
            
            RectTransform popupRect = popup.GetComponent<RectTransform>();
            RectTransform targetRect = target.GetComponent<RectTransform>();
            RectTransform parentRect = damagePopupParent.GetComponent<RectTransform>();
            
            if (popupRect != null && targetRect != null && parentRect != null)
            {
                // 🔧 修复：将目标的世界坐标转换为damagePopupParent的本地坐标
                Vector3 targetWorldPos = targetRect.position;
                Vector3 localPos = parentRect.InverseTransformPoint(targetWorldPos);
                
                // 🔧 修复：根据玩家/敌人位置调整偏移
                Vector3 randomOffset;
                if (isPlayer)
                {
                    // 玩家侧：往右一些，往下一些
                    randomOffset = new Vector3(
                        UnityEngine.Random.Range(30f, 120f),   // 向右偏移
                        UnityEngine.Random.Range(0f, 60f),   // 稍微向下偏移
                        0f
                    );
                }
                else
                {
                    // 敌人侧：往右一些，往下一些
                    randomOffset = new Vector3(
                        UnityEngine.Random.Range(150f, 250f),   // 更多向右偏移（远离左边）
                        UnityEngine.Random.Range(-150f, 110f),   // 向下偏移
                        0f
                    );
                }
                
                // 设置本地位置
                popupRect.localPosition = localPos + randomOffset;
                Debug.Log($"[BattlePanel] 飘字位置设置: 世界坐标{targetWorldPos} -> 本地坐标{localPos} -> 最终位置{popupRect.localPosition}");
                
                // 设置伤害文本
                var popupScript = popup.GetComponent<DamagePopup>();
                if (popupScript != null)
                {
                    // 直接调用飘字动画，不需要位置转换
                    popupScript.ShowDamageUI(damage);
                    Debug.Log($"[BattlePanel] 飘字脚本已调用，显示伤害: {damage}");
                }
                else
                {
                    Debug.LogError("[BattlePanel] 飘字预制体上没有DamagePopup组件！");
                }
            }
            else
            {
                Debug.LogError("[BattlePanel] 飘字、目标或父容器没有RectTransform组件！");
                Debug.LogError($"popupRect: {popupRect}, targetRect: {targetRect}, parentRect: {parentRect}");
            }
        }
        
        /// <summary>
        /// 跳过战斗
        /// </summary>
        void OnSkipBattle()
        {
            Debug.Log("[BattlePanel] 玩家选择跳过战斗");
            
            // 跳过时立即清理所有DamagePopup
            ClearAllDamagePopups();
            
            // 立即结束战斗
            isBattleActive = false;
            EndBattle();
        }
        
        /// <summary>
        /// 结束战斗
        /// </summary>
        void EndBattle()
        {
            isBattleActive = false;
            isBattleFinished = true;
            
            // 隐藏战斗面板
            if (panelRoot != null) panelRoot.SetActive(false);
            
            // 显示战斗结果
            ShowBattleResult();
        }
        
        /// <summary>
        /// 显示战斗结果
        /// </summary>
        void ShowBattleResult()
        {
            // 基于实际战斗结果判定胜负
            bool playerWon = playerCurrentNetWorth > enemyCurrentNetWorth || 
                           (playerCurrentNetWorth == 0 && enemyCurrentNetWorth == 0 && playerTotalNetWorth >= enemyTotalNetWorth);
            
            if (playerWon)
            {
                Debug.Log($"[BattlePanel] 玩家胜利！玩家剩余: {playerCurrentNetWorth}, 敌人剩余: {enemyCurrentNetWorth}");
                
                // 给予奖励
                GiveRewards();
                
                // 更新玩家冒险进度
                UpdateAdventureProgress();
                
                // 显示奖励UI
                ShowVictoryRewards();
                
                // 显示胜利弹窗
                if (victoryPopup != null) victoryPopup.SetActive(true);
            }
            else
            {
                Debug.Log($"[BattlePanel] 玩家失败！玩家剩余: {playerCurrentNetWorth}, 敌人剩余: {enemyCurrentNetWorth}");
                
                // 失败时清空奖励列表
                currentBattleRewards.Clear();
                
                // 显示失败弹窗
                if (defeatPopup != null) defeatPopup.SetActive(true);
            }
        }
        
        /// <summary>
        /// 给予奖励
        /// </summary>
        void GiveRewards()
        {
            var actualRewards = currentLevel.GenerateActualRewards();
            
            // 清空之前的奖励记录
            currentBattleRewards.Clear();
            
            if (DigManager.Instance != null && DigManager.Instance.Player != null)
            {
                var playerData = DigManager.Instance.Player;
                
                Debug.Log("[BattlePanel] === 战斗奖励 ===");
                foreach (var (rewardName, amount) in actualRewards)
                {
                    // 记录奖励用于UI显示
                    currentBattleRewards.Add((rewardName, amount));
                    
                    if (rewardName == "金币")
                    {
                        playerData.Gold += amount;
                        Debug.Log($"[BattlePanel] 获得金币: {amount}，当前金币: {playerData.Gold}");
                    }
                    else
                    {
                        // 给予物品奖励
                        var itemConfig = ConfigSystem.ConfigManager.Instance.GetItemConfigByName(rewardName);
                        if (itemConfig != null)
                        {
                            ItemSystem.ItemManager.Instance.AddItem(itemConfig.ID, amount);
                            Debug.Log($"[BattlePanel] 获得物品: {rewardName} x{amount}");
                        }
                        else
                        {
                            Debug.LogWarning($"[BattlePanel] 找不到物品配置: {rewardName}");
                        }
                    }
                }
                Debug.Log("[BattlePanel] === 奖励结束 ===");
                
                // 保存玩家数据
                DigManager.Instance.SavePlayerData();
            }
            else
            {
                Debug.LogError("[BattlePanel] 无法获取玩家数据，无法发放奖励");
            }
        }
        
        /// <summary>
        /// 胜利弹窗关闭按钮
        /// </summary>
        void OnVictoryPopupClose()
        {
            Debug.Log("[BattlePanel] 关闭胜利弹窗");
            
            // 隐藏胜利弹窗
            if (victoryPopup != null) victoryPopup.SetActive(false);
            
            // 关闭战斗面板
            CloseBattlePanel();
            
            // 调用完成回调（胜利）
            onBattleComplete?.Invoke(true);
        }
        
        /// <summary>
        /// 失败弹窗关闭按钮
        /// </summary>
        void OnDefeatPopupClose()
        {
            Debug.Log("[BattlePanel] 关闭失败弹窗");
            
            // 隐藏失败弹窗
            if (defeatPopup != null) defeatPopup.SetActive(false);
            
            // 关闭战斗面板
            CloseBattlePanel();
            
            // 调用完成回调（失败）
            onBattleComplete?.Invoke(false);
        }
        
        
        /// <summary>
        /// 关闭战斗面板
        /// </summary>
        void CloseBattlePanel()
        {
            // 停止战斗
            isBattleActive = false;
            
            // 清理所有DamagePopup
            ClearAllDamagePopups();
            
            // 隐藏整个BattlePanel GameObject
            gameObject.SetActive(false);
            
            // 重置状态
            isBattleFinished = false;
            currentRound = 0;
            
            Debug.Log("[BattlePanel] 整个战斗面板GameObject已关闭");
        }
        
        /// <summary>
        /// 清理所有DamagePopup对象
        /// </summary>
        void ClearAllDamagePopups()
        {
            if (damagePopupParent == null) return;
            
            // 查找并销毁所有DamagePopup子对象
            DamagePopup[] popups = damagePopupParent.GetComponentsInChildren<DamagePopup>();
            foreach (var popup in popups)
            {
                if (popup != null && popup.gameObject != null)
                {
                    Debug.Log($"[BattlePanel] 清理DamagePopup: {popup.gameObject.name}");
                    Destroy(popup.gameObject);
                }
            }
            
            // 额外保险：清理所有子对象（防止有些DamagePopup没有DamagePopup组件）
            foreach (Transform child in damagePopupParent)
            {
                if (child != null && child.gameObject != null)
                {
                    Debug.Log($"[BattlePanel] 清理飘字子对象: {child.gameObject.name}");
                    Destroy(child.gameObject);
                }
            }
            
            Debug.Log("[BattlePanel] 所有DamagePopup已清理");
        }
        
        /// <summary>
        /// 获取玩家等级
        /// </summary>
        int GetPlayerLevel()
        {
            if (DigManager.Instance != null && DigManager.Instance.Player != null)
            {
                var playerData = DigManager.Instance.Player;
                
                // 根据经验值计算等级，或者使用其他等级计算逻辑
                // 这里假设有Level字段，如果没有可以根据其他数据计算
                // 临时返回1，可以根据实际PlayerData结构调整
                return 1; // TODO: 根据实际PlayerData结构实现等级计算
            }
            
            return 1; // 默认等级
        }
        
        /// <summary>
        /// 更新玩家冒险进度
        /// </summary>
        void UpdateAdventureProgress()
        {
            if (currentLevel != null && DigManager.Instance?.Player != null)
            {
                var player = DigManager.Instance.Player;
                
                // 如果当前关卡ID >= 玩家进度，说明是新通关的关卡
                if (currentLevel.ID >= player.AdventureProgress)
                {
                    player.AdventureProgress = currentLevel.ID + 1; // 解锁下一关
                    Debug.Log($"[BattlePanel] 玩家冒险进度更新: {currentLevel.ID} -> {player.AdventureProgress}");
                    
                    // 保存玩家数据
                    DigManager.Instance.SavePlayerData();
                }
                else
                {
                    Debug.Log($"[BattlePanel] 重复通关关卡 {currentLevel.ID}，进度不变: {player.AdventureProgress}");
                }
            }
        }
        
        /// <summary>
        /// 显示胜利奖励UI（使用ItemSlot预制体）
        /// </summary>
        void ShowVictoryRewards()
        {
            if (victoryRewardContainer == null || itemSlotPrefab == null)
            {
                Debug.LogWarning("[BattlePanel] 胜利奖励容器或ItemSlot预制体未设置，无法显示奖励");
                return;
            }
            
            // 清空现有奖励显示
            foreach (Transform child in victoryRewardContainer)
            {
                Destroy(child.gameObject);
            }
            
            // 为每个奖励创建ItemSlot（参考UniversalRewardPopup的CreateRewardItems方法）
            foreach (var (rewardName, amount) in currentBattleRewards)
            {
                GameObject slot = Instantiate(itemSlotPrefab, victoryRewardContainer);
                slot.name = $"RewardSlot_{rewardName}";
                
                // 设置ItemSlot
                SetupRewardItemSlot(slot, rewardName, amount);
                
                Debug.Log($"[BattlePanel] 创建奖励ItemSlot: {rewardName} x{amount}");
            }
        }
        
        /// <summary>
        /// 设置奖励ItemSlot（参考UniversalRewardPopup的SetupItemSlot方法）
        /// </summary>
        void SetupRewardItemSlot(GameObject slot, string rewardName, int amount)
        {
            // 获取物品配置
            var itemConfig = ConfigSystem.ConfigManager.Instance.GetItemConfigByName(rewardName);
            string displayName = itemConfig != null ? itemConfig.DisplayName : rewardName;
            string rarityString = itemConfig != null ? itemConfig.Rarity : "Common";
            string iconPath = GetRewardIconPath(rewardName);
            
            // 1. 设置物品图标（路径：RarityBG/IconArea/Icon）
            var iconImage = slot.transform.Find("RarityBG/IconArea/Icon")?.GetComponent<Image>();
            if (iconImage != null && !string.IsNullOrEmpty(iconPath))
            {
                LoadRewardIcon(iconPath, iconImage);
            }

            // 2. 设置物品名称（路径：Name）
            var nameText = slot.transform.Find("Name")?.GetComponent<TMPro.TextMeshProUGUI>();
            if (nameText != null)
            {
                nameText.text = displayName;
            }

            // 3. 设置物品数量（路径：RarityBG/TagPos/tag/Quantity）
            var quantityText = slot.transform.Find("RarityBG/TagPos/tag/Quantity")?.GetComponent<TMPro.TextMeshProUGUI>();
            if (quantityText != null)
            {
                quantityText.text = $"{amount}";
            }

            // 4. 设置稀有度背景（路径：RarityBG）
            var rarityBg = slot.transform.Find("RarityBG")?.GetComponent<Image>();
            if (rarityBg != null)
            {
                rarityBg.color = GetRewardRarityColor(rewardName, rarityString);
            }
            
            // 5. 根据稀有度设置特效（路径：Glow_Effect）
            var glow_effect = slot.transform.Find("Glow_Effect")?.GetComponent<ParticleSystem>();
            if (glow_effect != null)
            {
                if (System.Enum.TryParse<ItemSystem.ItemRarity>(rarityString, true, out var rarity))
                {
                    if (rarity == ItemSystem.ItemRarity.Mythic || rarity == ItemSystem.ItemRarity.Legendary)
                    {
                        glow_effect.gameObject.SetActive(true);
                        glow_effect.Play();
                    }
                    else
                    {
                        glow_effect.gameObject.SetActive(false);
                    }
                }
            }
        }
        
        /// <summary>
        /// 获取奖励图标路径
        /// </summary>
        string GetRewardIconPath(string rewardName)
        {
            // 特殊处理金币
            if (rewardName == "金币")
            {
                return "gold_icon";
            }
            
            // 特殊处理元宝
            if (rewardName == "元宝")
            {
                return "ingot_icon";
            }
            
            // 其他所有物品都通过ItemConfig获取图标路径
            var itemConfig = ConfigSystem.ConfigManager.Instance.GetItemConfigByName(rewardName);
            if (itemConfig != null && !string.IsNullOrEmpty(itemConfig.IconPath))
            {
                return itemConfig.IconPath;
            }
            
            Debug.LogWarning($"[BattlePanel] 未找到物品图标路径: {rewardName}");
            return "";
        }
        
        /// <summary>
        /// 获取奖励稀有度颜色（参考UniversalRewardPopup）
        /// </summary>
        Color GetRewardRarityColor(string rewardName, string rarityString)
        {
            // 特殊处理金币和元宝
            if (rewardName == "金币")
            {
                return Color.white;
            }
            
            if (rewardName == "元宝")
            {
                return new Color(1f, 0.8f, 0f, 1f);
            }

            // 解析稀有度
            if (System.Enum.TryParse<ItemSystem.ItemRarity>(rarityString, true, out var rarity))
            {
                // 使用GameConfigManager获取颜色
                if (GameConfigManager.Instance != null)
                {
                    return GameConfigManager.Instance.GetItemRarityColor(rarity);
                }
            }
            
            return Color.white;
        }
        
        /// <summary>
        /// 设置奖励背景颜色
        /// </summary>
        void SetRewardBackgroundColor(UnityEngine.UI.Image backgroundImage, string rewardName)
        {
            if (backgroundImage == null || GameConfigManager.Instance == null) return;
            
            // 特殊处理金币和元宝
            if (rewardName == "金币")
            {
                backgroundImage.color = Color.white; // 金币用白色
                return;
            }
            
            if (rewardName == "元宝")
            {
                backgroundImage.color = new Color(1f, 0.8f, 0f, 1f); // 元宝用金黄色
                return;
            }
            
            // 从ItemConfig获取物品稀有度
            var itemConfig = ConfigSystem.ConfigManager.Instance.GetItemConfigByName(rewardName);
            if (itemConfig != null)
            {
                // 解析稀有度字符串到枚举
                if (System.Enum.TryParse<ItemSystem.ItemRarity>(itemConfig.Rarity, true, out var rarity))
                {
                    Color rarityColor = GameConfigManager.Instance.GetItemRarityColor(rarity);
                    backgroundImage.color = rarityColor;
                    Debug.Log($"[BattlePanel] 设置奖励背景颜色: {rewardName} ({itemConfig.Rarity}) -> {rarityColor}");
                }
                else
                {
                    Debug.LogWarning($"[BattlePanel] 无法解析物品稀有度: {rewardName} -> {itemConfig.Rarity}");
                    backgroundImage.color = Color.white; // 默认白色
                }
            }
            else
            {
                Debug.LogWarning($"[BattlePanel] 未找到物品配置: {rewardName}");
                backgroundImage.color = Color.white; // 默认白色
            }
        }
        
        /// <summary>
        /// 加载奖励图标
        /// </summary>
        void LoadRewardIcon(string iconPath, UnityEngine.UI.Image iconImage)
        {
            if (string.IsNullOrEmpty(iconPath) || iconImage == null)
                return;
            
            UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(iconPath).Completed += (handle) =>
            {
                if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                {
                    if (iconImage != null)
                    {
                        iconImage.sprite = handle.Result;
                    }
                }
                else
                {
                    Debug.LogWarning($"[BattlePanel] 加载奖励图标失败: {iconPath}");
                }
            };
        }
    }
}
