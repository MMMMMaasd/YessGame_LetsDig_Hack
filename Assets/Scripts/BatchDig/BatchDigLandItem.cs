using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

/// <summary>
/// 批量挖掘地块Item
/// </summary>
public class BatchDigLandItem : MonoBehaviour
{
    [Header("UI组件")]
    [SerializeField] private Image landIcon;          // 地块图标
    [SerializeField] private TextMeshProUGUI landNameText;  // 地块名称
    [SerializeField] private TextMeshProUGUI countText;     // 数量文本
    [SerializeField] private Toggle selectToggle;     // 选择开关

    private string landID;
    private int digCount;
    private Action<string, bool> onSelectedCallback;
    private AsyncOperationHandle<Sprite> iconHandle;

    /// <summary>
    /// 初始化地块item
    /// </summary>
    public void Initialize(string landID, string landName, string iconPath, int digCount, Action<string, bool> onSelectedCallback)
    {
        this.landID = landID;
        this.digCount = digCount;
        this.onSelectedCallback = onSelectedCallback;

        // 设置地块名称
        if (landNameText != null)
            landNameText.text = landName;

        // 获取拥有数量
        int ownedCount = DigManager.Instance?.Player?.GetLandCount(landID) ?? 0;

        // 设置数量（显示拥有数量和本次可开启数量）
        if (countText != null)
        {
            // 🔧 根据实际开启数量显示
            // 如果本次开启数量等于拥有数量，显示"全部开启"
            // 否则显示"本次开启X个"
            if (digCount >= ownedCount)
            {
                countText.text = $"拥有{ownedCount}个 (全部开启)";
            }
            else
            {
                countText.text = $"拥有{ownedCount}个 (本次开启{digCount}个)";
            }
        }

        // 异步加载图标
        if (landIcon != null && !string.IsNullOrEmpty(iconPath))
        {
            LoadIconAsync(iconPath);
        }

        // 绑定Toggle事件
        if (selectToggle != null)
        {
            selectToggle.isOn = false;
            selectToggle.onValueChanged.AddListener(OnToggleChanged);
        }
    }

    /// <summary>
    /// 异步加载地块图标
    /// </summary>
    private async void LoadIconAsync(string iconPath)
    {
        try
        {
            iconHandle = Addressables.LoadAssetAsync<Sprite>(iconPath);
            await iconHandle.Task;

            if (iconHandle.Status == AsyncOperationStatus.Succeeded && landIcon != null)
            {
                landIcon.sprite = iconHandle.Result;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[BatchDigLandItem] 加载地块图标失败: {iconPath}, 错误: {e.Message}");
        }
    }

    /// <summary>
    /// Toggle改变回调
    /// </summary>
    private void OnToggleChanged(bool isOn)
    {
        onSelectedCallback?.Invoke(landID, isOn);
    }

    private void OnDestroy()
    {
        if (selectToggle != null)
            selectToggle.onValueChanged.RemoveListener(OnToggleChanged);

        // 释放Addressables资源
        if (iconHandle.IsValid())
        {
            Addressables.Release(iconHandle);
        }
    }
}

