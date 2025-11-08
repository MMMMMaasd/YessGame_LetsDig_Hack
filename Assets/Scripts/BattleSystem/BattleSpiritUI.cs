using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using ConfigSystem;

namespace BattleSystem
{
    /// <summary>
    /// 战斗灵魂显示UI
    /// 管理战斗中宝物灵魂的显示和特效
    /// </summary>
    public class BattleSpiritUI : MonoBehaviour
    {
        [Header("==== 灵魂显示槽位 ====")]
        [SerializeField] private Image playerSpiritSlot;    // 玩家灵魂槽位
        [SerializeField] private Image enemySpiritSlot;     // 敌人灵魂槽位
        
        [Header("==== 抖动特效参数 ====")]
        [SerializeField] private float shakeDuration = 0.5f;    // 抖动持续时间
        [SerializeField] private float shakeIntensity = 20f;    // 抖动强度
        [SerializeField] private float shakeSpeed = 30f;        // 抖动速度
        
        private Vector3 playerOriginalPosition;
        private Vector3 enemyOriginalPosition;
        
        // 存储当前显示的灵魂图标Key
        private string currentPlayerSpiritKey;
        private string currentEnemySpiritKey;
        
        // 默认灵魂图标Key（Slot2对应的宝物）
        private string defaultPlayerSpiritKey;
        private string defaultEnemySpiritKey;
        
        private void Start()
        {
            // 记录原始位置
            if (playerSpiritSlot != null)
            {
                playerOriginalPosition = playerSpiritSlot.rectTransform.localPosition;
                playerSpiritSlot.gameObject.SetActive(false); // 初始隐藏，等待初始化
            }
            if (enemySpiritSlot != null)
            {
                enemyOriginalPosition = enemySpiritSlot.rectTransform.localPosition;
                enemySpiritSlot.gameObject.SetActive(false); // 初始隐藏，等待初始化
            }
        }
        
        /// <summary>
        /// 初始化默认灵魂显示（Slot2的宝物）
        /// </summary>
        public void InitializeDefaultSpirits(string playerSlot2TreasureID, string enemySlot2TreasureID)
        {
            Debug.Log($"[BattleSpiritUI] 初始化默认灵魂: Player={playerSlot2TreasureID}, Enemy={enemySlot2TreasureID}");
            
            // 获取默认宝物配置
            var playerConfig = ConfigManager.Instance?.GetTreasureConfigByName(playerSlot2TreasureID);
            var enemyConfig = ConfigManager.Instance?.GetTreasureConfigByName(enemySlot2TreasureID);
            
            if (playerConfig != null && !string.IsNullOrEmpty(playerConfig.SpiritIconKey))
            {
                defaultPlayerSpiritKey = playerConfig.SpiritIconKey;
                SwitchSpirit(playerSlot2TreasureID, true, false); // 切换但不抖动
            }
            
            if (enemyConfig != null && !string.IsNullOrEmpty(enemyConfig.SpiritIconKey))
            {
                defaultEnemySpiritKey = enemyConfig.SpiritIconKey;
                SwitchSpirit(enemySlot2TreasureID, false, false); // 切换但不抖动
            }
        }
        
        /// <summary>
        /// 切换灵魂图标（在宝物行动开始时调用）
        /// </summary>
        public void SwitchSpirit(string treasureID, bool isPlayerSide, bool playShake = true)
        {
            Debug.Log($"[BattleSpiritUI] 切换灵魂: {treasureID}, 玩家方: {isPlayerSide}, 抖动: {playShake}");
            
            // 获取宝物配置
            var treasureConfig = ConfigManager.Instance?.GetTreasureConfigByName(treasureID);
            if (treasureConfig == null)
            {
                Debug.LogWarning($"[BattleSpiritUI] ⚠️ 找不到宝物配置: {treasureID}");
                return;
            }
            
            // 获取目标槽位
            Image targetSlot = isPlayerSide ? playerSpiritSlot : enemySpiritSlot;
            if (targetSlot == null)
            {
                Debug.LogWarning($"[BattleSpiritUI] ⚠️ 目标槽位为空！");
                return;
            }
            
            // 加载灵魂图标
            if (!string.IsNullOrEmpty(treasureConfig.SpiritIconKey))
            {
                LoadSpiritIcon(treasureConfig.SpiritIconKey, targetSlot, isPlayerSide, playShake);
            }
            else
            {
                Debug.LogWarning($"[BattleSpiritUI] ⚠️ 宝物 {treasureID} 没有配置SpiritIconKey");
                targetSlot.gameObject.SetActive(false);
            }
        }
        
        /// <summary>
        /// 播放抖动特效（在宝物攻击时调用）
        /// </summary>
        public void PlayShakeEffect(bool isPlayerSide)
        {
            Image targetSlot = isPlayerSide ? playerSpiritSlot : enemySpiritSlot;
            if (targetSlot != null && targetSlot.gameObject.activeSelf)
            {
                StartCoroutine(ShakeSpirit(targetSlot, isPlayerSide));
            }
        }
        
        /// <summary>
        /// 恢复默认灵魂显示
        /// </summary>
        public void RestoreDefaultSpirit(bool isPlayerSide)
        {
            string defaultKey = isPlayerSide ? defaultPlayerSpiritKey : defaultEnemySpiritKey;
            if (!string.IsNullOrEmpty(defaultKey))
            {
                Image targetSlot = isPlayerSide ? playerSpiritSlot : enemySpiritSlot;
                if (targetSlot != null)
                {
                    LoadSpiritIconDirect(defaultKey, targetSlot, isPlayerSide, false);
                }
            }
        }
        
        /// <summary>
        /// 加载灵魂图标（带抖动控制）
        /// </summary>
        private void LoadSpiritIcon(string iconKey, Image targetSlot, bool isPlayerSide, bool playShake)
        {
            if (string.IsNullOrEmpty(iconKey))
            {
                Debug.LogWarning($"[BattleSpiritUI] ⚠️ 灵魂图标Key为空");
                return;
            }
            
            Debug.Log($"[BattleSpiritUI] 加载灵魂图标: {iconKey}, 抖动: {playShake}");
            
            try
            {
                Addressables.LoadAssetAsync<Sprite>(iconKey).Completed += (handle) =>
                {
                    if (handle.Status == AsyncOperationStatus.Succeeded && targetSlot != null && handle.Result != null)
                    {
                        targetSlot.sprite = handle.Result;
                        targetSlot.gameObject.SetActive(true);
                        
                        // 更新当前显示的Key
                        if (isPlayerSide)
                            currentPlayerSpiritKey = iconKey;
                        else
                            currentEnemySpiritKey = iconKey;
                        
                        // 根据参数决定是否播放抖动
                        if (playShake)
                        {
                            StartCoroutine(ShakeSpirit(targetSlot, isPlayerSide));
                        }
                        
                        Debug.Log($"[BattleSpiritUI] ✅ 灵魂图标加载成功: {iconKey}, 抖动: {playShake}");
                    }
                    else
                    {
                        Debug.LogWarning($"[BattleSpiritUI] ⚠️ 灵魂图标未在Addressables中配置: {iconKey}");
                        Debug.LogWarning($"[BattleSpiritUI] 💡 请在Addressables中添加Key为 '{iconKey}' 的Sprite资源");
                        
                        // 容错：保持槽位可见，但使用空白图标（不影响游戏进行）
                        if (targetSlot != null)
                        {
                            targetSlot.sprite = null;
                            targetSlot.gameObject.SetActive(true);
                        }
                    }
                };
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[BattleSpiritUI] ⚠️ 加载灵魂图标异常: {iconKey}");
                Debug.LogWarning($"[BattleSpiritUI] 异常信息: {ex.Message}");
                
                // 容错：保持槽位可见
                if (targetSlot != null)
                {
                    targetSlot.sprite = null;
                    targetSlot.gameObject.SetActive(true);
                }
            }
        }
        
        /// <summary>
        /// 直接加载灵魂图标（用于恢复默认）
        /// </summary>
        private void LoadSpiritIconDirect(string iconKey, Image targetSlot, bool isPlayerSide, bool playShake)
        {
            LoadSpiritIcon(iconKey, targetSlot, isPlayerSide, playShake);
        }
        
        /// <summary>
        /// 抖动特效协程
        /// </summary>
        private IEnumerator ShakeSpirit(Image spiritSlot, bool isPlayerSide)
        {
            if (spiritSlot == null) yield break;
            
            RectTransform rectTransform = spiritSlot.rectTransform;
            Vector3 originalPosition = isPlayerSide ? playerOriginalPosition : enemyOriginalPosition;
            
            float elapsed = 0f;
            
            while (elapsed < shakeDuration)
            {
                // 使用正弦波产生抖动
                float offsetX = Mathf.Sin(elapsed * shakeSpeed) * shakeIntensity;
                float offsetY = Mathf.Cos(elapsed * shakeSpeed * 1.5f) * shakeIntensity * 0.5f;
                
                // 随着时间衰减
                float decay = 1f - (elapsed / shakeDuration);
                offsetX *= decay;
                offsetY *= decay;
                
                rectTransform.localPosition = originalPosition + new Vector3(offsetX, offsetY, 0);
                
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            // 恢复原位
            rectTransform.localPosition = originalPosition;
            
            Debug.Log($"[BattleSpiritUI] 抖动特效完成");
        }
        
        /// <summary>
        /// 隐藏灵魂
        /// </summary>
        public void HideSpirit(bool isPlayerSide)
        {
            Image targetSlot = isPlayerSide ? playerSpiritSlot : enemySpiritSlot;
            if (targetSlot != null)
            {
                targetSlot.gameObject.SetActive(false);
            }
        }
        
        /// <summary>
        /// 清空所有灵魂显示
        /// </summary>
        public void ClearAll()
        {
            HideSpirit(true);
            HideSpirit(false);
        }
    }
}

