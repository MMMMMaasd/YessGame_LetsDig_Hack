using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

/// <summary>
/// 单个战利品Item UI组件
/// </summary>
public class LootDropItemUI : MonoBehaviour
{
    [SerializeField] private Image iconImage;           // Icon子物体的Image
    [SerializeField] private TextMeshProUGUI quantityText;
    [SerializeField] private Button button;
    
    private string landID;
    private System.Action onClickCallback;
    private AsyncOperationHandle<Sprite> iconHandle;
    
    public void Initialize(LootDropData lootData, Vector2 position, System.Action onClick)
    {
        landID = lootData.landID;
        onClickCallback = onClick;
        
        // 🔥 数量固定为1，不显示数量文本
        if (quantityText != null)
        {
            quantityText.gameObject.SetActive(false);
        }
        
        // 绑定点击事件
        if (button != null)
        {
            button.onClick.AddListener(() => onClickCallback?.Invoke());
        }
        
        // 加载地块图标
        LoadLandIcon(landID);
    }
    
    /// <summary>
    /// 加载地块图标并设置稀有度背景颜色
    /// </summary>
    private async void LoadLandIcon(string landID)
    {
        var landConfig = ConfigSystem.ConfigManager.Instance?.GetLandConfig(landID);
        if (landConfig == null || string.IsNullOrEmpty(landConfig.IconPath))
        {
            Debug.LogWarning($"[LootDropItemUI] 找不到地块配置或IconPath: {landID}");
            return;
        }
        
        if (iconImage == null)
            return;
        
        try
        {
            // 加载地块图标
            iconHandle = Addressables.LoadAssetAsync<Sprite>(landConfig.IconPath);
            Sprite sprite = await iconHandle.Task;
            
            if (sprite != null && iconImage != null)
            {
                iconImage.sprite = sprite;
                
                // 🎨 设置稀有度背景颜色（直接设置Icon的Image颜色）
                iconImage.color = landConfig.GetRarityColor();
                
                Debug.Log($"[LootDropItemUI] 地块图标加载成功: {landID}, 稀有度颜色: {landConfig.GetRarityColor()}");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[LootDropItemUI] 加载地块图标失败: {landID}, {e.Message}");
        }
    }
    
    private void OnDestroy()
    {
        // 释放Addressables资源
        if (iconHandle.IsValid())
        {
            Addressables.Release(iconHandle);
        }
        
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
        }
    }
}

