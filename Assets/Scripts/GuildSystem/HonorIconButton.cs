using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AddressableAssets;
using TMPro;

namespace GuildSystem
{
    /// <summary>
    /// 荣誉图标按钮 - 显示荣誉的图标和名称，点击后显示详情
    /// </summary>
    public class HonorIconButton : MonoBehaviour
    {
        [Header("UI组件")]
        [SerializeField] private TMP_Text honorNameText;             // 荣誉名称（可选）
        
        private Image iconImage;                                     // 荣誉图标（根物体的Image）
        private Button button;                                       // 按钮组件
        private GuildHonorConfig honorConfig;
        private GuildHonorSceneUI sceneUI;
        
        private void Awake()
        {
            // 获取根物体的Image和Button组件
            iconImage = GetComponent<Image>();
            button = GetComponent<Button>();
            
            button?.onClick.AddListener(OnClick);
        }
        
        /// <summary>
        /// 初始化荣誉图标
        /// </summary>
        public void Initialize(GuildHonorConfig config, GuildHonorSceneUI ui)
        {
            honorConfig = config;
            sceneUI = ui;
            
            // 设置名称（可选）
            if (honorNameText != null)
            {
                honorNameText.text = config.HonorName;
            }
            
            // 刷新状态（会加载对应的图标）
            RefreshState();
        }
        
        /// <summary>
        /// 刷新荣誉状态（加载对应的已解锁/未解锁图标）
        /// </summary>
        public void RefreshState()
        {
            if (honorConfig == null) return;
            
            var guild = GuildManager.Instance.GetMyGuild();
            if (guild == null) return;
            
            bool isUnlocked = guild.unlockedHonors != null && guild.unlockedHonors.Contains(honorConfig.ID);
            
            // 根据解锁状态加载不同的图标
            string iconPath = isUnlocked ? honorConfig.UnlockedIconPath : honorConfig.LockedIconPath;
            
            if (iconImage != null && !string.IsNullOrEmpty(iconPath))
            {
                StartCoroutine(LoadHonorIcon(iconPath));
            }
        }
        
        /// <summary>
        /// 点击荣誉图标
        /// </summary>
        private void OnClick()
        {
            if (honorConfig != null && sceneUI != null)
            {
                sceneUI.ShowHonorDetail(honorConfig);
            }
        }
        
        /// <summary>
        /// 加载荣誉图标
        /// </summary>
        private IEnumerator LoadHonorIcon(string iconPath)
        {
            var handle = Addressables.LoadAssetAsync<Sprite>(iconPath);
            yield return handle;
            
            if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
            {
                if (iconImage != null)
                {
                    iconImage.sprite = handle.Result;
                }
            }
            else
            {
                Debug.LogWarning($"[HonorIconButton] 加载荣誉图标失败: {iconPath}");
            }
        }
    }
}
