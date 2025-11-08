using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace AdventureSystem
{
    /// <summary>
    /// 章节按钮UI组件 - 用于章节按钮预制体
    /// </summary>
    public class ChapterButtonUI : MonoBehaviour
    {
        [Header("UI组件引用")]
        [SerializeField] private TextMeshProUGUI chapterTitleText;      // 章节标题 ("第1章")
        [SerializeField] private TextMeshProUGUI chapterSubtitleText;   // 章节副标题 ("钱塘关")
        [SerializeField] private TextMeshProUGUI progressText;          // 进度文本 ("5/10")
        [SerializeField] private Slider progressBar;                    // 进度条
        [SerializeField] private GameObject lockIcon;                   // 锁定图标
        [SerializeField] private Image backgroundImage;                 // 背景图片
        [SerializeField] private Button button;                         // 按钮组件
        
        [Header("视觉设置")]
        [SerializeField] private Color unlockedColor = Color.white;     // 解锁状态颜色
        [SerializeField] private Color lockedColor = new Color(0.7f, 0.7f, 0.7f, 1f); // 锁定状态颜色
        
        /// <summary>
        /// 设置章节信息
        /// </summary>
        public void SetChapterInfo(int chapterNumber, string chapterName, int completed, int total, bool isUnlocked)
        {
            // 设置文本内容
            if (chapterTitleText != null)
                chapterTitleText.text = $"第{chapterNumber}章";
            
            if (chapterSubtitleText != null)
                chapterSubtitleText.text = chapterName;
            
            if (progressText != null)
                progressText.text = $"{completed}/{total}";
            
            // 设置进度条
            if (progressBar != null)
            {
                float progress = total > 0 ? (float)completed / total : 0f;
                progressBar.value = progress;
            }
            
            // 设置解锁状态
            SetUnlockedState(isUnlocked);
        }
        
        /// <summary>
        /// 设置解锁状态
        /// </summary>
        public void SetUnlockedState(bool isUnlocked)
        {
            // 设置按钮可交互性
            if (button != null)
                button.interactable = isUnlocked;
            
            // 显示/隐藏锁定图标
            if (lockIcon != null)
                lockIcon.SetActive(!isUnlocked);
            
            // 设置背景颜色
            if (backgroundImage != null)
                backgroundImage.color = isUnlocked ? unlockedColor : lockedColor;
        }
        
        /// <summary>
        /// 添加点击事件监听
        /// </summary>
        public void AddClickListener(System.Action callback)
        {
            if (button != null)
                button.onClick.AddListener(() => callback?.Invoke());
        }
        
        /// <summary>
        /// 移除所有点击事件监听
        /// </summary>
        public void RemoveAllClickListeners()
        {
            if (button != null)
                button.onClick.RemoveAllListeners();
        }
        
        private void Awake()
        {
            // 自动获取组件引用（如果没有手动设置）
            if (button == null)
                button = GetComponent<Button>();
            
            if (backgroundImage == null)
                backgroundImage = GetComponent<Image>();
        }
        
        /// <summary>
        /// 验证组件引用（编辑器用）
        /// </summary>
        [ContextMenu("验证组件引用")]
        void ValidateReferences()
        {
            bool allValid = true;
            
            if (chapterTitleText == null)
            {
                Debug.LogWarning($"[ChapterButtonUI] {gameObject.name}: chapterTitleText 未设置");
                allValid = false;
            }
            
            if (chapterSubtitleText == null)
            {
                Debug.LogWarning($"[ChapterButtonUI] {gameObject.name}: chapterSubtitleText 未设置");
                allValid = false;
            }
            
            if (progressText == null)
            {
                Debug.LogWarning($"[ChapterButtonUI] {gameObject.name}: progressText 未设置");
                allValid = false;
            }
            
            if (progressBar == null)
            {
                Debug.LogWarning($"[ChapterButtonUI] {gameObject.name}: progressBar 未设置");
                allValid = false;
            }
            
            if (button == null)
            {
                Debug.LogWarning($"[ChapterButtonUI] {gameObject.name}: button 未设置");
                allValid = false;
            }
            
            if (allValid)
            {
                Debug.Log($"[ChapterButtonUI] {gameObject.name}: 所有组件引用都已正确设置");
            }
        }
    }
}
