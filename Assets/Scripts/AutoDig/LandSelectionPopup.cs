using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 地块选择弹窗（用于自动挖掘）
/// 样式类似UniversalSelectPanel，点击地块=选择，再点击=取消
/// </summary>
public class LandSelectionPopup : MonoBehaviour
{
    [Header("UI组件")]
    [SerializeField] private GameObject selectionPopup;         // 选择弹窗
    [SerializeField] private Transform landGridContent;         // 地块网格内容区
    [SerializeField] private GameObject landItemPrefab;         // 地块Item预制体
    [SerializeField] private Button closeButton;               // 关闭按钮
    [SerializeField] private TextMeshProUGUI titleText;        // 标题文本

    private List<GameObject> _spawnedItems = new List<GameObject>();
    private string _selectedLandID = "";                       // 当前选中的地块ID
    private int _targetSlotIndex = -1;                         // 目标slot索引

    private System.Action<string> _onLandSelected;             // 选择回调

    private void Awake()
    {
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(ClosePopup);
        }
    }

    private void OnDestroy()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(ClosePopup);
        }
    }

    /// <summary>
    /// 打开地块选择弹窗
    /// </summary>
    public void OpenPopup(int slotIndex, System.Action<string> onLandSelected)
    {
        _targetSlotIndex = slotIndex;
        _onLandSelected = onLandSelected;
        _selectedLandID = AutoDigManager.Instance?.GetAutoDigLand(slotIndex) ?? "";

        Debug.Log($"[LandSelectionPopup] 打开地块选择弹窗 - Slot {slotIndex}, 当前选中: {_selectedLandID}");

        if (selectionPopup != null)
        {
            selectionPopup.SetActive(true);
        }

        if (titleText != null)
        {
            titleText.text = $"选择灵脉生成地块 - 灵脉槽 {slotIndex + 1}";
        }

        GenerateLandGrid();
    }

    /// <summary>
    /// 关闭弹窗
    /// </summary>
    public void ClosePopup()
    {
        Debug.Log("[LandSelectionPopup] 关闭地块选择弹窗");

        if (selectionPopup != null)
        {
            selectionPopup.SetActive(false);
        }
    }

    /// <summary>
    /// 生成地块网格
    /// </summary>
    private void GenerateLandGrid()
    {
        // 清空旧的Item
        foreach (var item in _spawnedItems)
        {
            if (item != null) Destroy(item);
        }
        _spawnedItems.Clear();

        if (landItemPrefab == null || landGridContent == null)
        {
            Debug.LogError("[LandSelectionPopup] 预制体或容器未设置");
            return;
        }

        // 获取所有可以自动挖掘的地块
        var availableLands = AutoDigManager.Instance?.GetAvailableAutoDigLands();
        if (availableLands == null || availableLands.Count == 0)
        {
            Debug.LogWarning("[LandSelectionPopup] 没有可以自动挖掘的地块");
            return;
        }

        // 生成地块Item
        foreach (var landID in availableLands)
        {
            GameObject itemObj = Instantiate(landItemPrefab, landGridContent);
            SetupLandItem(itemObj, landID);
            _spawnedItems.Add(itemObj);
        }

        Debug.Log($"[LandSelectionPopup] 生成了 {_spawnedItems.Count} 个可选地块");
    }

    /// <summary>
    /// 设置地块Item
    /// </summary>
    private void SetupLandItem(GameObject itemObj, string landID)
    {
        // 获取地块配置
        var landConfig = ConfigSystem.ConfigManager.Instance?.GetLandConfig(landID);
        if (landConfig == null)
        {
            Debug.LogWarning($"[LandSelectionPopup] 找不到地块配置: {landID}");
            return;
        }

        // 🆕 设置地块图标
        var landIcon = itemObj.transform.Find("LandIcon")?.GetComponent<UnityEngine.UI.Image>();
        if (landIcon != null && landConfig != null)
        {
            landConfig.LoadIcon((sprite) => {
                if (landIcon != null && sprite != null)
                {
                    landIcon.sprite = sprite;
                }
            });
        }

        // 设置名称
        var nameText = itemObj.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
        if (nameText != null)
        {
            nameText.text = landConfig.LandName;
        }

        // 设置进度（可选）
        var progressText = itemObj.transform.Find("ProgressText")?.GetComponent<TextMeshProUGUI>();
        if (progressText != null)
        {
            var player = DigManager.Instance?.Player;
            if (player != null && player.LandExperiences.TryGetValue(landID, out var landExp))
            {
                var levelConfig = LandLevelManager.Instance?.GetLandLevelConfig(landID);
                if (levelConfig != null)
                {
                    int maxExp = levelConfig.GetRequiredExpForLevel(levelConfig.maxLevel);
                    float progress = (float)landExp.currentExp / maxExp * 100f;
                    progressText.text = $"进度: {progress:F1}%";
                }
            }
        }

        // 🔥 设置选中状态Mask（检查是否在任何slot中）
        var selectedMask = itemObj.transform.Find("SelectedMask")?.gameObject;
        var checkmark = itemObj.transform.Find("SelectedMask/Checkmark")?.gameObject;
        var occupiedMask = itemObj.transform.Find("OccupiedMask")?.gameObject; // 🆕 被占用遮罩
        var occupiedText = itemObj.transform.Find("OccupiedMask/OccupiedText")?.GetComponent<TextMeshProUGUI>(); // 🆕 被占用文本
        
        bool isSelected = (landID == _selectedLandID);
        bool isOccupiedByOtherSlot = IsLandAlreadyInOtherSlot(landID);
        
        // 选中状态（绿色勾勾）
        if (selectedMask != null)
        {
            selectedMask.SetActive(isSelected);
        }
        if (checkmark != null)
        {
            checkmark.SetActive(isSelected);
        }
        
        // 🆕 被占用状态（灰色遮罩+提示文字）
        if (occupiedMask != null)
        {
            occupiedMask.SetActive(isOccupiedByOtherSlot);
        }
        if (occupiedText != null && isOccupiedByOtherSlot)
        {
            // 查找是哪个slot占用了
            int occupiedSlotIndex = -1;
            var autoDigMgr = AutoDigManager.Instance;
            if (autoDigMgr != null)
            {
                for (int i = 0; i < autoDigMgr.MaxAutoDigSlots; i++)
                {
                    if (i == _targetSlotIndex) continue;
                    if (autoDigMgr.GetAutoDigLand(i) == landID)
                    {
                        occupiedSlotIndex = i;
                        break;
                    }
                }
            }
            occupiedText.text = occupiedSlotIndex >= 0 ? $"灵脉槽 {occupiedSlotIndex + 1}" : "已占用";
        }

        // 设置按钮事件
        var button = itemObj.GetComponent<Button>();
        if (button != null)
        {
            button.onClick.AddListener(() => OnLandItemClick(landID));
        }
    }

    /// <summary>
    /// 地块Item点击事件
    /// </summary>
    private void OnLandItemClick(string landID)
    {
        if (_selectedLandID == landID)
        {
            // 再次点击同一个地块 = 取消选择
            _selectedLandID = "";
            Debug.Log($"[LandSelectionPopup] 取消选择: {landID}");
        }
        else
        {
            // 🆕 检查是否已在其他slot中
            if (!string.IsNullOrEmpty(landID) && IsLandAlreadyInOtherSlot(landID))
            {
                Debug.LogWarning($"[LandSelectionPopup] ⚠️ 地块 {landID} 已在其他Slot中，无法重复选择！");
                return; // 不允许选择
            }

            // 点击其他地块 = 切换选择
            _selectedLandID = landID;
            Debug.Log($"[LandSelectionPopup] 选择地块: {landID}");
        }

        // 刷新UI
        RefreshSelection();

        // 立即应用选择
        _onLandSelected?.Invoke(_selectedLandID);
    }

    /// <summary>
    /// 🆕 检查地块是否已在其他slot中
    /// </summary>
    private bool IsLandAlreadyInOtherSlot(string landID)
    {
        var autoDigMgr = AutoDigManager.Instance;
        if (autoDigMgr == null) return false;

        for (int i = 0; i < autoDigMgr.MaxAutoDigSlots; i++)
        {
            // 跳过当前编辑的slot
            if (i == _targetSlotIndex)
                continue;

            string existingLandID = autoDigMgr.GetAutoDigLand(i);
            if (existingLandID == landID)
            {
                return true; // 已存在于其他slot
            }
        }

        return false;
    }

    /// <summary>
    /// 刷新选中状态显示
    /// </summary>
    private void RefreshSelection()
    {
        foreach (var itemObj in _spawnedItems)
        {
            if (itemObj == null)
                continue;

            // 获取地块ID（从Button的onClick事件中提取，或者存储在Item上）
            // 这里简单处理：重新生成网格
        }

        // 简单做法：重新生成整个网格
        GenerateLandGrid();
    }
}

