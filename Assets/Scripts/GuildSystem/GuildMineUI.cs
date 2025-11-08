using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

namespace GuildSystem
{
    /// <summary>
    /// 公会矿山UI控制器
    /// 管理层切换、UI更新、体力显示
    /// </summary>
    public class GuildMineUI : MonoBehaviour
    {
        [Header("顶部UI")]
        public Button backButton;
        public TextMeshProUGUI titleText;
        
        [Header("体力显示")]
        public Image staminaBar;                    // 体力条fillAmount（和地块挖掘界面一样）
        public TextMeshProUGUI staminaText;         // 体力数字 "剩余次数: 20"
        public TextMeshProUGUI staminaLeftText;     // 剩余体力文本（可选，与staminaText二选一）
        public GameObject staminaPillUI;            // 🆕 体力丹UI（玩家可以使用体力丹增加体力）
        
        [Header("底部UI")]
        public Button layerDownButton;      // 上一层按钮
        public TextMeshProUGUI layerInfoText;  // 层数信息
        public Button layerUpButton;        // 下一层按钮
        public Button treasurePoolButton;   // 宝物池按钮
        
        [Header("生成器引用")]
        public GuildMineBoardSpawner boardSpawner;
        
        [Header("配置")]
        public int maxLayers = 5;
        
        private int currentLayer = 1;
        public int CurrentLayer => currentLayer;  // 🆕 公开当前层数供GridCell访问
        private GuildMineInfo currentMineInfo;
        
        /// <summary>
        /// 获取当前层级（供GridCell使用）
        /// </summary>
        public int GetCurrentLayer() => currentLayer;
        
        void Start()
        {
            // 绑定按钮事件
            if (layerUpButton != null)
                layerUpButton.onClick.AddListener(OnLayerUp);
                
            if (layerDownButton != null)
                layerDownButton.onClick.AddListener(OnLayerDown);
                
            if (backButton != null)
                backButton.onClick.AddListener(OnBack);
                
            if (treasurePoolButton != null)
                treasurePoolButton.onClick.AddListener(OnTreasurePool);
            
            // 初始化UI
            if (titleText != null)
                titleText.text = "藏山挖宝";
            
            // 🆕 激活体力丹UI并设置为矿山模式
            if (staminaPillUI != null)
            {
                staminaPillUI.SetActive(true);
                
                // 设置体力丹UI为矿山模式
                var pillUI = staminaPillUI.GetComponent<StaminaPillUI>();
                if (pillUI != null)
                {
                    pillUI.staminaMode = StaminaPillUI.StaminaMode.GuildMine;
                    Debug.Log("[GuildMineUI] 体力丹UI已激活并设置为矿山模式");
                }
                else
                {
                    Debug.LogWarning("[GuildMineUI] staminaPillUI上没有StaminaPillUI组件！");
                }
            }
                
            UpdateLayerUI();
            UpdateStaminaUI();
            
            // 🆕 异步加载矿山数据并生成
            StartCoroutine(InitializeMineAsync());
            
            // ❌ 移除定期保存，避免覆盖最新数据！
            // GridCell 在挖出宝物/物品时会立即保存到公会数据库
            // InvokeRepeating(nameof(SaveMineProgress), 2f, 2f);
        }
        
        void OnDestroy()
        {
            // 退出时保存一次当前挖掘进度
            SaveMineProgressOnExit();
        }
        
        /// <summary>
        /// 🆕 退出时保存矿山挖掘进度（仅保存格子挖掘次数，不影响宝物/物品数据）
        /// </summary>
        async void SaveMineProgressOnExit()
        {
            if (currentMineInfo == null || boardSpawner == null)
                return;
            
            // 重新从服务器加载最新的矿山数据
            var guild = GuildManager.Instance?.GetMyGuild();
            if (guild == null) return;
            
            var latestMineInfo = await GuildManager.Instance.GetGuildMineInfo(guild.guildID);
            if (latestMineInfo == null) return;
            
            // 遍历所有GridCell，仅更新挖掘进度（不影响宝物/物品状态）
            var allCells = GameObject.FindObjectsOfType<GridCell>();
            bool hasChanges = false;
            
            foreach (var cell in allCells)
            {
                // 只保存矿山的格子（通过LandRef==null判断）
                if (cell.LandRef == null && cell.CurrentDig > 0)
                {
                    int savedProgress = latestMineInfo.GetCellDigProgress(currentLayer, cell.X, cell.Y);
                    if (savedProgress != cell.CurrentDig)
                    {
                        latestMineInfo.SetCellDigProgress(currentLayer, cell.X, cell.Y, cell.CurrentDig);
                        hasChanges = true;
                    }
                }
            }
            
            // 如果有变化，保存到数据库
            if (hasChanges)
            {
                await GuildManager.Instance.UpdateGuildMineInfo(latestMineInfo);
                Debug.Log($"[GuildMineUI] ✅ 退出时保存矿山挖掘进度（当前层：{currentLayer}）");
            }
        }
        
        /// <summary>
        /// ❌ 已弃用：定期保存会覆盖GridCell的最新数据！
        /// 保存矿山挖掘进度
        /// </summary>
        async void SaveMineProgress()
        {
            if (currentMineInfo == null || boardSpawner == null)
                return;
                
            // 遍历所有GridCell，保存挖掘进度
            var allCells = GameObject.FindObjectsOfType<GridCell>();
            bool hasChanges = false;
            
            foreach (var cell in allCells)
            {
                // 只保存矿山的格子（通过LandRef==null判断）
                if (cell.LandRef == null && cell.CurrentDig > 0)
                {
                    int savedProgress = currentMineInfo.GetCellDigProgress(currentLayer, cell.X, cell.Y);
                    if (savedProgress != cell.CurrentDig)
                    {
                        currentMineInfo.SetCellDigProgress(currentLayer, cell.X, cell.Y, cell.CurrentDig);
                        hasChanges = true;
                    }
                }
            }
            
            // 如果有变化，保存到数据库
            if (hasChanges)
            {
                await GuildManager.Instance.UpdateGuildMineInfo(currentMineInfo);
                Debug.Log($"[GuildMineUI] ✅ 矿山挖掘进度已保存（当前层：{currentLayer}）");
            }
        }
        
        /// <summary>
        /// 异步初始化矿山
        /// </summary>
        IEnumerator InitializeMineAsync()
        {
            Debug.Log("[GuildMineUI] 开始初始化矿山...");
            
            // 🆕 确保GuildMineManager存在
            if (GuildMineManager.Instance == null)
            {
                Debug.Log("[GuildMineUI] 创建GuildMineManager实例...");
                GameObject managerGO = new GameObject("GuildMineManager");
                managerGO.AddComponent<GuildMineManager>();
            }
            
            // 等待GuildMineManager加载配置
            float waitTime = 0f;
            while (GuildMineManager.Instance == null || !GuildMineManager.Instance.IsLoaded())
            {
                yield return null;
                waitTime += Time.deltaTime;
                
                if (waitTime > 10f)
                {
                    Debug.LogError("[GuildMineUI] ❌ 等待GuildMineManager超时！");
                    yield break;
                }
            }
            
            Debug.Log("[GuildMineUI] ✅ GuildMineManager已就绪");
            
            // 等待GuildManager准备好
            while (GuildManager.Instance == null)
            {
                yield return null;
            }
            
            var guild = GuildManager.Instance.GetMyGuild();
            if (guild == null)
            {
                Debug.LogError("[GuildMineUI] 未加入公会，无法加载矿山！");
                yield break;
            }
            
            Debug.Log($"[GuildMineUI] 正在加载公会 {guild.guildName} 的矿山数据...");
            
            // 异步获取矿山数据
            var task = GuildManager.Instance.GetGuildMineInfo(guild.guildID);
            while (!task.IsCompleted)
            {
                yield return null;
            }
            
            currentMineInfo = task.Result;
            
            if (currentMineInfo == null)
            {
                Debug.LogError("[GuildMineUI] 无法获取矿山数据！");
                yield break;
            }
            
            Debug.Log($"[GuildMineUI] ✅ 矿山数据加载成功！等级={currentMineInfo.mineLevel}, 经验={currentMineInfo.mineExp}");
            
            // 生成矿山地块
            if (boardSpawner != null)
            {
                boardSpawner.GenerateBoard(currentMineInfo, currentLayer);
                Debug.Log($"[GuildMineUI] ✅ 矿山地块已生成！当前第{currentLayer}层");
            }
            else
            {
                Debug.LogError("[GuildMineUI] boardSpawner未设置！");
            }
        }
        
        async void OnLayerUp()
        {
            if (currentLayer < maxLayers)
            {
                currentLayer++;
                
                // 🆕 从服务器重新加载最新矿山数据，确保显示其他玩家的挖掘进度
                await ReloadMineData();
                
                if (boardSpawner != null && currentMineInfo != null)
                {
                    boardSpawner.GenerateBoard(currentMineInfo, currentLayer);
                    Debug.Log($"[GuildMineUI] 切换到第{currentLayer}层（已加载最新数据）");
                }
                UpdateLayerUI();
            }
        }
        
        async void OnLayerDown()
        {
            if (currentLayer > 1)
            {
                currentLayer--;
                
                // 🆕 从服务器重新加载最新矿山数据，确保显示其他玩家的挖掘进度
                await ReloadMineData();
                
                if (boardSpawner != null && currentMineInfo != null)
                {
                    boardSpawner.GenerateBoard(currentMineInfo, currentLayer);
                    Debug.Log($"[GuildMineUI] 切换到第{currentLayer}层（已加载最新数据）");
                }
                UpdateLayerUI();
            }
        }
        
        /// <summary>
        /// 🆕 从服务器重新加载最新矿山数据
        /// </summary>
        private async System.Threading.Tasks.Task ReloadMineData()
        {
            var guild = GuildManager.Instance?.GetMyGuild();
            if (guild == null) return;
            
            currentMineInfo = await GuildManager.Instance.GetGuildMineInfo(guild.guildID);
            Debug.Log($"[GuildMineUI] 已重新加载矿山数据（第{currentLayer}层）");
        }
        
        void OnBack()
        {
            Debug.Log("[GuildMineUI] 返回公会主界面");
            SceneManager.LoadScene("公会界面_已加入");
        }
        
        void OnTreasurePool()
        {
            // TODO: 打开宝物池界面
            Debug.Log("[GuildMineUI] 打开宝物池");
        }
        
        void UpdateLayerUI()
        {
            if (layerInfoText != null)
                layerInfoText.text = $"第{currentLayer}层 / 共{maxLayers}层";
                
            if (layerUpButton != null)
                layerUpButton.interactable = (currentLayer < maxLayers);
                
            if (layerDownButton != null)
                layerDownButton.interactable = (currentLayer > 1);
        }
        
        public void UpdateStaminaUI()
        {
            var player = DigManager.Instance?.Player;
            if (player != null)
            {
                // 检查并重置每日体力
                player.CheckAndResetMineDaily();
                
                int currentStamina = player.MineStamina;
                int maxStamina = player.MaxMineStamina;
                
                // 🆕 更新体力条fillAmount（和地块挖掘界面一样）
                if (staminaBar != null)
                {
                    staminaBar.fillAmount = (float)currentStamina / maxStamina;
                }
                
                // 🆕 更新体力文本
                if (staminaText != null)
                {
                    staminaText.text = $"{currentStamina}";
                }
                
                // 🆕 更新StaminaLeftText（如果有）
                if (staminaLeftText != null)
                {
                    staminaLeftText.text = $"剩余次数: {currentStamina}";
                }
            }
            else
            {
                // 默认显示
                if (staminaBar != null)
                    staminaBar.fillAmount = 1f;
                    
                if (staminaText != null)
                    staminaText.text = "20";
                    
                if (staminaLeftText != null)
                    staminaLeftText.text = "剩余次数: 20";
            }
        }
    }
}

