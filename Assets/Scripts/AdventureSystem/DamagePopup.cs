using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

namespace AdventureSystem
{
    /// <summary>
    /// 伤害飘字组件
    /// </summary>
    public class DamagePopup : MonoBehaviour
    {
        [Header("飘字设置")]
        [SerializeField] private Image damageText;
        [SerializeField] private float floatDistance = 100f;    // 飘字距离
        [SerializeField] private float floatDuration = 1.5f;    // 飘字持续时间
        [SerializeField] private AnimationCurve floatCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 1f));
        [SerializeField] private AnimationCurve fadeCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
        
        void Awake()
        {
            // 如果没有指定damageText，尝试获取子组件
            if (damageText == null)
            {
                damageText = GetComponentInChildren<Image>();
            }
        }
        
        /// <summary>
        /// 显示伤害数字
        /// </summary>
        public void ShowDamage(Vector3 worldPosition, int damage)
        {
            /*// 设置伤害文本
            if (damageText != null)
            {
                damageText.text = $"-{damage}";
                damageText.color = Color.red;
            }*/
            
            // 转换世界坐标到屏幕坐标
            Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPosition);
            transform.position = screenPos;
            
            // 开始飘字动画
            StartCoroutine(FloatAnimation());
        }
        
        /// <summary>
        /// 显示伤害飘字（UI版本，用于UI界面）
        /// </summary>
        public void ShowDamageUI(int damage)
        {
            /*// 设置伤害文本
            if (damageText != null)
            {
                damageText.text = $"-{damage}";
                damageText.color = Color.red;
                Debug.Log($"[DamagePopup] 设置飘字文本: {damageText.text}");
            }*/
            
            // 位置已经在外部设置，直接开始飘字动画
            Debug.Log($"[DamagePopup] 开始飘字动画，当前位置: {transform.position}");
            StartCoroutine(FloatAnimation());
        }
        
        /// <summary>
        /// 飘字动画协程
        /// </summary>
        IEnumerator FloatAnimation()
        {
            // 🔧 修复：使用本地坐标而不是世界坐标
            RectTransform rectTransform = GetComponent<RectTransform>();
            Vector3 startPos = rectTransform.localPosition;
            Vector3 endPos = startPos + Vector3.up * floatDistance;
            
            float elapsedTime = 0f;
            Color originalColor = damageText.color;
            
            Debug.Log($"[DamagePopup] 开始飘字动画: {startPos} -> {endPos}");
            
            while (elapsedTime < floatDuration)
            {
                float progress = elapsedTime / floatDuration;
                
                // 位置插值（使用本地坐标）
                float positionProgress = floatCurve.Evaluate(progress);
                rectTransform.localPosition = Vector3.Lerp(startPos, endPos, positionProgress);
                
                // 透明度插值
                float alphaProgress = fadeCurve.Evaluate(progress);
                Color newColor = originalColor;
                newColor.a = alphaProgress;
                damageText.color = newColor;
                
                elapsedTime += Time.deltaTime;
                yield return null;
            }
            
            Debug.Log($"[DamagePopup] 飘字动画结束，销毁对象");
            
            // 动画结束，销毁对象
            Destroy(gameObject);
        }
    }
}
