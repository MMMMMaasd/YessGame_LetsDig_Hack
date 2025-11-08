using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using ConfigSystem;

namespace BattleSystem
{
    /// <summary>
    /// 战斗宝物单位控制器
    /// 负责宝物在战斗中的表现：移动、攻击动画、受伤效果等
    /// </summary>
    public class BattleTreasureUnit : MonoBehaviour
    {
        [Header("==== 组件引用 ====")]
        [SerializeField] private Image treasureImage;           // 宝物图片
        [SerializeField] private Image spiritImage;             // 灵魂图片（宝物身后）🆕
        [SerializeField] private Image hpBarFill;               // 血条填充
        [SerializeField] private TextMeshProUGUI hpText;        // 血量文本
        [SerializeField] private TextMeshProUGUI nameText;      // 名称文本
        [SerializeField] private GameObject damageTextPrefab;   // 伤害数字预制体
        
        [Header("==== 动画参数 ====")]
        [SerializeField] private float moveSpeed = 100000f;       // 移动速度（像素/秒）🔥🔥再次加快移动速度！
        [SerializeField] private float attackDistance = 50f;    // 距离目标中心的攻击距离（像素，非常贴身）
        [SerializeField] private float attackAnimDuration = 0.15f; // 攻击动画单向时长（放大或缩小）
        
        [Header("==== 灵魂特效参数 ====")]
        [SerializeField] private float spiritShakeDuration = 0.5f;   // 灵魂抖动时长
        [SerializeField] private float spiritShakeIntensity = 15f;   // 灵魂抖动强度
        [SerializeField] private float spiritShakeSpeed = 30f;       // 灵魂抖动速度
        
        // ===== 数据 =====
        public BattleTreasureData BattleData { get; private set; }
        public bool IsPlayerSide { get; private set; }          // 是否玩家方
        
        // ===== 位置 =====
        private Vector2 originalPosition;                       // 原始位置（UI坐标使用Vector2）
        private Vector2 spiritOriginalPosition;                 // 灵魂图标原始位置 🆕
        private RectTransform rectTransform;                    // RectTransform组件
        
        // ===== 状态 =====
        private bool isMoving = false;
        private bool isPerformingAction = false;
        
        // ===== 事件 =====
        public event Action<BattleTreasureUnit> OnDeath;        // 死亡事件
        public event Action<BattleTreasureUnit> OnActionComplete; // 行动完成事件
        
        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
        }
        
        /// <summary>
        /// 初始化单位
        /// </summary>
        public void Initialize(BattleTreasureData battleData, bool isPlayerSide)
        {
            BattleData = battleData;
            IsPlayerSide = isPlayerSide;
            originalPosition = rectTransform.anchoredPosition;
            
            // 设置UI - 使用TreasureIconLoader加载动态/静态图标
            if (treasureImage != null)
            {
                // ✅ 使用TreasureIconLoader（支持动态宝物动画）
                TreasureIconLoader iconLoader = treasureImage.GetComponent<TreasureIconLoader>();
                if (iconLoader != null && !string.IsNullOrEmpty(battleData.TreasureID))
                {
                    iconLoader.LoadTreasureIcon(battleData.TreasureID);
                    Debug.Log($"[BattleTreasureUnit] ✅ 使用TreasureIconLoader加载宝物图标: {battleData.TreasureID}");
                }
                else if (battleData.TreasureSprite != null)
                {
                    // 备用方案：直接设置sprite（如果没有TreasureIconLoader组件）
                    treasureImage.sprite = battleData.TreasureSprite;
                    Debug.LogWarning($"[BattleTreasureUnit] ⚠️ treasureImage缺少TreasureIconLoader组件，使用备用静态加载");
                }
            }
            
            if (nameText != null)
            {
                nameText.text = battleData.DisplayName;
            }
            
            UpdateHPBar();
            
            // 🔥 加载灵魂图标
            LoadSpiritIcon();
            
            Debug.Log($"[BattleTreasureUnit] 初始化: {battleData.DisplayName} ({(isPlayerSide ? "玩家左" : "玩家右")}侧), 原始位置: {originalPosition}");
        }
        
        /// <summary>
        /// 更新血条
        /// </summary>
        public void UpdateHPBar()
        {
            if (BattleData == null) return;
            
            if (hpBarFill != null)
            {
                hpBarFill.fillAmount = BattleData.GetHPPercent();
            }
            
            if (hpText != null)
            {
                hpText.text = $"{BattleData.CurrentHP}/{BattleData.MaxHP}";
            }
        }
        
        /// <summary>
        /// 执行攻击行动（完整流程：前进 → 攻击 → 返回）
        /// </summary>
        public void PerformAttack(BattleTreasureUnit target, AttackResult attackResult, Action onComplete = null)
        {
            if (isPerformingAction)
            {
                Debug.LogWarning($"[BattleTreasureUnit] {BattleData.DisplayName} 正在执行行动，无法再次执行！");
                return;
            }
            
            StartCoroutine(AttackSequence(target, attackResult, onComplete));
        }
        
        /// <summary>
        /// 攻击序列协程
        /// </summary>
        private IEnumerator AttackSequence(BattleTreasureUnit target, AttackResult attackResult, Action onComplete)
        {
            isPerformingAction = true;
            
            // 1️⃣ 前进到目标附近
            Vector2 attackPosition = GetAttackPosition(target);
            yield return StartCoroutine(MoveToPosition(attackPosition));
            
            // 🔥 到达攻击位置，播放灵魂抖动特效
            StartCoroutine(PlaySpiritShake());
            Debug.Log($"[BattleTreasureUnit] {BattleData.DisplayName} 触发灵魂抖动");
            
            // 2️⃣ 播放攻击动画（这里用简单的缩放效果代替）
            yield return StartCoroutine(PlayAttackAnimation());
            
            // 3️⃣ 应用伤害和效果
            if (!attackResult.IsDodged)
            {
                target.TakeDamage(attackResult.Damage, attackResult.IsCritical);
            }
            else
            {
                target.ShowDodgeText();
            }
            
            // 等待一小段时间（缩短等待让战斗更流畅）
            yield return new WaitForSeconds(0.1f);
            
            // 4️⃣ 返回原位
            yield return StartCoroutine(MoveToPosition(originalPosition));
            
            isPerformingAction = false;
            
            // 5️⃣ 通知行动完成
            onComplete?.Invoke();
            OnActionComplete?.Invoke(this);
            
            Debug.Log($"[BattleTreasureUnit] {BattleData.DisplayName} 攻击序列完成");
        }
        
        /// <summary>
        /// 移动到指定位置
        /// </summary>
        private IEnumerator MoveToPosition(Vector2 targetPosition)
        {
            isMoving = true;
            
            while (Vector2.Distance(rectTransform.anchoredPosition, targetPosition) > 1f)
            {
                rectTransform.anchoredPosition = Vector2.MoveTowards(
                    rectTransform.anchoredPosition,
                    targetPosition,
                    moveSpeed * Time.deltaTime
                );
                
                yield return null;
            }
            
            rectTransform.anchoredPosition = targetPosition;
            isMoving = false;
        }
        
        /// <summary>
        /// 播放攻击动画（简单的缩放效果）
        /// </summary>
        private IEnumerator PlayAttackAnimation()
        {
            Vector3 originalScale = transform.localScale;
            Vector3 targetScale = originalScale * 1.2f;
            
            // 放大
            float elapsed = 0f;
            while (elapsed < attackAnimDuration)
            {
                transform.localScale = Vector3.Lerp(originalScale, targetScale, elapsed / attackAnimDuration);
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            // 缩小
            elapsed = 0f;
            while (elapsed < attackAnimDuration)
            {
                transform.localScale = Vector3.Lerp(targetScale, originalScale, elapsed / attackAnimDuration);
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            transform.localScale = originalScale;
        }
        
        /// <summary>
        /// 获取攻击位置（目标附近）
        /// 简化逻辑：直接在目标中心前方固定距离停下
        /// </summary>
        private Vector2 GetAttackPosition(BattleTreasureUnit target)
        {
            // 计算从攻击者原位置到目标的方向
            Vector2 direction = (target.rectTransform.anchoredPosition - originalPosition).normalized;
            
            // 🔥 临时硬编码距离为10，确保贴身攻击
            float finalAttackDistance = 50f; // 可以改为5, 10, 15测试
            
            // 从目标中心向攻击者方向后退固定距离
            Vector2 attackPos = target.rectTransform.anchoredPosition - direction * finalAttackDistance;
            
            Debug.Log($"[BattleTreasureUnit] {BattleData.DisplayName} 原位置: {originalPosition}, 目标位置: {target.rectTransform.anchoredPosition}, 攻击位置: {attackPos}, 距离目标: {finalAttackDistance}像素");
            return attackPos;
        }
        
        /// <summary>
        /// 受到伤害
        /// </summary>
        public void TakeDamage(int damage, bool isCritical)
        {
            if (BattleData == null || BattleData.IsDead) return;
            
            // 应用伤害
            BattleData.TakeDamage(damage);
            
            // 更新血条
            UpdateHPBar();
            
            // 显示伤害数字
            ShowDamageText(damage, isCritical);
            
            // 播放受伤效果
            StartCoroutine(PlayHitEffect());
            
            // 检查死亡
            if (BattleData.IsDead)
            {
                StartCoroutine(PlayDeathAnimation());
            }
        }
        
        /// <summary>
        /// 显示伤害数字
        /// </summary>
        private void ShowDamageText(int damage, bool isCritical)
        {
            if (damageTextPrefab == null) return;
            
            GameObject damageTextObj = Instantiate(damageTextPrefab, transform);
            RectTransform damageRT = damageTextObj.GetComponent<RectTransform>();
            damageRT.anchoredPosition = Vector2.zero;
            
            TextMeshProUGUI damageText = damageTextObj.GetComponent<TextMeshProUGUI>();
            if (damageText != null)
            {
                damageText.text = damage.ToString();
                
                if (isCritical)
                {
                    damageText.text = $"<color=red>{damage}!</color>";
                    damageText.fontSize = 48;
                }
            }
            
            // 飘字动画
            StartCoroutine(FloatAndFadeText(damageRT, damageText));
        }
        
        /// <summary>
        /// 飘字动画
        /// </summary>
        private IEnumerator FloatAndFadeText(RectTransform rt, TextMeshProUGUI text)
        {
            Vector2 startPos = rt.anchoredPosition;
            Vector2 endPos = startPos + Vector2.up * 100f;
            
            float duration = 1f;
            float elapsed = 0f;
            
            Color originalColor = text.color;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                rt.anchoredPosition = Vector2.Lerp(startPos, endPos, t);
                
                Color newColor = originalColor;
                newColor.a = 1f - t;
                text.color = newColor;
                
                yield return null;
            }
            
            Destroy(rt.gameObject);
        }
        
        /// <summary>
        /// 显示闪避文本
        /// </summary>
        private void ShowDodgeText()
        {
            if (damageTextPrefab == null) return;
            
            GameObject dodgeTextObj = Instantiate(damageTextPrefab, transform);
            RectTransform dodgeRT = dodgeTextObj.GetComponent<RectTransform>();
            dodgeRT.anchoredPosition = Vector2.zero;
            
            TextMeshProUGUI dodgeText = dodgeTextObj.GetComponent<TextMeshProUGUI>();
            if (dodgeText != null)
            {
                dodgeText.text = "<color=yellow>闪避!</color>";
                dodgeText.fontSize = 36;
            }
            
            StartCoroutine(FloatAndFadeText(dodgeRT, dodgeText));
        }
        
        /// <summary>
        /// 播放受伤效果（闪红）
        /// </summary>
        private IEnumerator PlayHitEffect()
        {
            if (treasureImage == null) yield break;
            
            Color originalColor = treasureImage.color;
            treasureImage.color = Color.red;
            
            yield return new WaitForSeconds(0.1f);
            
            treasureImage.color = originalColor;
        }
        
        /// <summary>
        /// 播放死亡动画
        /// </summary>
        private IEnumerator PlayDeathAnimation()
        {
            Debug.Log($"[BattleTreasureUnit] {BattleData.DisplayName} 死亡动画开始");
            
            // 淡出效果
            CanvasGroup canvasGroup = gameObject.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }
            
            float duration = 0.5f;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                canvasGroup.alpha = 1f - (elapsed / duration);
                yield return null;
            }
            
            canvasGroup.alpha = 0f;
            
            // 触发死亡事件
            OnDeath?.Invoke(this);
            
            Debug.Log($"[BattleTreasureUnit] {BattleData.DisplayName} 死亡动画完成");
        }
        
        /// <summary>
        /// 治疗
        /// </summary>
        public void Heal(int healAmount)
        {
            if (BattleData == null || BattleData.IsDead) return;
            
            BattleData.CurrentHP = Mathf.Min(BattleData.MaxHP, BattleData.CurrentHP + healAmount);
            UpdateHPBar();
            
            // 显示治疗数字
            if (damageTextPrefab != null)
            {
                GameObject healTextObj = Instantiate(damageTextPrefab, transform);
                RectTransform healRT = healTextObj.GetComponent<RectTransform>();
                healRT.anchoredPosition = Vector2.zero;
                
                TextMeshProUGUI healText = healTextObj.GetComponent<TextMeshProUGUI>();
                if (healText != null)
                {
                    healText.text = $"<color=green>+{healAmount}</color>";
                }
                
                StartCoroutine(FloatAndFadeText(healRT, healText));
            }
        }
        
        /// <summary>
        /// 高亮显示（选中效果）
        /// </summary>
        public void SetHighlight(bool highlighted)
        {
            if (treasureImage == null) return;
            
            if (highlighted)
            {
                treasureImage.color = new Color(1f, 1f, 0.5f); // 淡黄色高亮
            }
            else
            {
                treasureImage.color = Color.white;
            }
        }
        
        /// <summary>
        /// 加载灵魂图标
        /// </summary>
        private void LoadSpiritIcon()
        {
            if (spiritImage == null)
            {
                Debug.LogWarning($"[BattleTreasureUnit] ⚠️ spiritImage 未设置！");
                return;
            }
            
            // 记录灵魂原始位置
            if (spiritImage.rectTransform != null)
            {
                spiritOriginalPosition = spiritImage.rectTransform.localPosition;
            }
            
            // 获取宝物配置，加载灵魂图标
            var treasureConfig = ConfigManager.Instance?.GetTreasureConfigByName(BattleData.TreasureID);
            if (treasureConfig == null)
            {
                Debug.LogWarning($"[BattleTreasureUnit] ⚠️ 找不到宝物配置: {BattleData.TreasureID}");
                spiritImage.gameObject.SetActive(false);
                return;
            }
            
            // 🔥 检查宝物是否拥有魂灵
            if (!treasureConfig.HasSpirit)
            {
                Debug.Log($"[BattleTreasureUnit] 宝物 {BattleData.DisplayName} 没有魂灵，隐藏灵魂图标");
                spiritImage.gameObject.SetActive(false);
                return;
            }
            
            if (string.IsNullOrEmpty(treasureConfig.SpiritIconKey))
            {
                Debug.LogWarning($"[BattleTreasureUnit] ⚠️ 宝物 {BattleData.TreasureID} 配置了HasSpirit但没有SpiritIconKey");
                spiritImage.gameObject.SetActive(false);
                return;
            }
            
            Debug.Log($"[BattleTreasureUnit] 加载灵魂图标: {treasureConfig.SpiritIconKey}");
            
            try
            {
                Addressables.LoadAssetAsync<Sprite>(treasureConfig.SpiritIconKey).Completed += (handle) =>
                {
                    if (handle.Status == AsyncOperationStatus.Succeeded && spiritImage != null && handle.Result != null)
                    {
                        spiritImage.sprite = handle.Result;
                        spiritImage.gameObject.SetActive(true);
                        Debug.Log($"[BattleTreasureUnit] ✅ 灵魂图标加载成功: {treasureConfig.SpiritIconKey}");
                    }
                    else
                    {
                        Debug.LogWarning($"[BattleTreasureUnit] ⚠️ 灵魂图标未在Addressables中配置: {treasureConfig.SpiritIconKey}");
                        Debug.LogWarning($"[BattleTreasureUnit] 💡 请在Addressables中添加Key为 '{treasureConfig.SpiritIconKey}' 的Sprite资源");
                        
                        // 容错：保持可见但使用空白
                        if (spiritImage != null)
                        {
                            spiritImage.sprite = null;
                            spiritImage.gameObject.SetActive(true);
                        }
                    }
                };
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[BattleTreasureUnit] ⚠️ 加载灵魂图标异常: {treasureConfig.SpiritIconKey}");
                Debug.LogWarning($"[BattleTreasureUnit] 异常信息: {ex.Message}");
                
                // 容错：保持可见
                if (spiritImage != null)
                {
                    spiritImage.sprite = null;
                    spiritImage.gameObject.SetActive(true);
                }
            }
        }
        
        /// <summary>
        /// 播放灵魂抖动特效
        /// </summary>
        private IEnumerator PlaySpiritShake()
        {
            if (spiritImage == null || !spiritImage.gameObject.activeSelf)
            {
                yield break;
            }
            
            RectTransform spiritRect = spiritImage.rectTransform;
            float elapsed = 0f;
            
            while (elapsed < spiritShakeDuration)
            {
                // 使用正弦波产生抖动
                float offsetX = Mathf.Sin(elapsed * spiritShakeSpeed) * spiritShakeIntensity;
                float offsetY = Mathf.Cos(elapsed * spiritShakeSpeed * 1.5f) * spiritShakeIntensity * 0.5f;
                
                // 随着时间衰减
                float decay = 1f - (elapsed / spiritShakeDuration);
                offsetX *= decay;
                offsetY *= decay;
                
                spiritRect.localPosition = spiritOriginalPosition + new Vector2(offsetX, offsetY);
                
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            // 恢复原位
            spiritRect.localPosition = spiritOriginalPosition;
            
            Debug.Log($"[BattleTreasureUnit] 灵魂抖动特效完成");
        }
        
        /// <summary>
        /// 🆕 播放治疗特效（简单的绿色闪光）
        /// </summary>
        public void PlayHealEffect()
        {
            StartCoroutine(PlayHealAnimation());
        }
        
        /// <summary>
        /// 🆕 治疗动画协程
        /// </summary>
        private IEnumerator PlayHealAnimation()
        {
            // 简单的绿色闪光特效
            Image unitImage = GetComponent<Image>();
            if (unitImage != null)
            {
                Color originalColor = unitImage.color;
                Color healColor = new Color(0.3f, 1f, 0.3f, 1f); // 亮绿色
                
                // 渐变到治疗色
                float elapsed = 0f;
                float duration = 0.3f;
                
                while (elapsed < duration)
                {
                    unitImage.color = Color.Lerp(originalColor, healColor, elapsed / duration);
                    elapsed += Time.deltaTime;
                    yield return null;
                }
                
                // 渐变回原色
                elapsed = 0f;
                while (elapsed < duration)
                {
                    unitImage.color = Color.Lerp(healColor, originalColor, elapsed / duration);
                    elapsed += Time.deltaTime;
                    yield return null;
                }
                
                // 确保恢复原色
                unitImage.color = originalColor;
            }
            
            Debug.Log($"[BattleTreasureUnit] {BattleData.DisplayName} 播放治疗特效完成");
        }
    }
}

