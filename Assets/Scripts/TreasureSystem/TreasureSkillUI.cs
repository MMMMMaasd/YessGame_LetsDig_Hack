using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using TMPro;
using ConfigSystem;

/// <summary>
/// 宝物技能UI管理器
/// 显示宝物技能图标和详情
/// </summary>
public class TreasureSkillUI : MonoBehaviour
{
    [Header("技能图标网格")]
    [SerializeField] private Transform skillIconContainer;  // 技能图标的父容器
    [SerializeField] private GameObject skillIconPrefab;    // 技能图标预制体
    
    [Header("技能详情显示区")]
    [SerializeField] private GameObject skillDetailPanel;    // 技能详情面板
    [SerializeField] private Image skillDetailIcon;          // 详情-技能图标
    [SerializeField] private TextMeshProUGUI skillNameText;  // 详情-技能名称
    [SerializeField] private TextMeshProUGUI skillDescriptionText;  // 详情-技能描述
    [SerializeField] private TextMeshProUGUI skillEffectText;       // 详情-技能效果
    
    private List<GameObject> _spawnedSkillIcons = new List<GameObject>();
    private int _currentTreasureID = -1;
    private List<TreasureSkillConfig> _currentSkills = new List<TreasureSkillConfig>();
    
    private void Start()
    {
        // 初始隐藏面板，等待ShowTreasureSkills调用
        if (skillDetailPanel != null)
        {
            skillDetailPanel.SetActive(false);
        }
    }
    
    /// <summary>
    /// 显示宝物的技能
    /// </summary>
    public void ShowTreasureSkills(int treasureID)
    {
        Debug.Log($"[TreasureSkillUI] ========== ShowTreasureSkills 被调用 ==========");
        Debug.Log($"[TreasureSkillUI] 宝物ID: {treasureID}");
        
        _currentTreasureID = treasureID;
        
        // 清除旧的技能图标
        ClearSkillIcons();
        
        // 检查ConfigManager是否存在
        if (ConfigManager.Instance == null)
        {
            Debug.LogError("[TreasureSkillUI] ❌ ConfigManager.Instance 为 null！");
            ShowNoSkillsMessage();
            return;
        }
        
        // 获取宝物的所有技能配置
        _currentSkills = ConfigManager.Instance.GetTreasureSkills(treasureID);
        
        Debug.Log($"[TreasureSkillUI] 获取到 {_currentSkills.Count} 个技能配置");
        
        if (_currentSkills.Count == 0)
        {
            Debug.LogWarning($"[TreasureSkillUI] ⚠️ 宝物 {treasureID} 没有配置技能");
            ShowNoSkillsMessage();
            return;
        }
        
        // 确保面板是显示的
        if (skillDetailPanel != null)
        {
            skillDetailPanel.SetActive(true);
        }
        
        // 创建技能图标
        Debug.Log($"[TreasureSkillUI] 开始创建 {_currentSkills.Count} 个技能图标...");
        for (int i = 0; i < _currentSkills.Count; i++)
        {
            var skill = _currentSkills[i];
            Debug.Log($"[TreasureSkillUI] 创建技能 [{i}]: {skill.SkillName} (ID: {skill.SkillID})");
            CreateSkillIcon(skill, i);
        }
        
        // 默认显示第一个技能的详情（延迟一帧确保UI已准备好）
        if (_currentSkills.Count > 0)
        {
            StartCoroutine(ShowFirstSkillDelayed());
        }
    }
    
    /// <summary>
    /// 延迟显示第一个技能（确保UI已准备好）
    /// </summary>
    private System.Collections.IEnumerator ShowFirstSkillDelayed()
    {
        yield return null; // 等待一帧
        
        if (_currentSkills.Count > 0)
        {
            Debug.Log($"[TreasureSkillUI] 默认显示第一个技能: {_currentSkills[0].SkillName}");
            ShowSkillDetail(_currentSkills[0]);
        }
    }
    
    /// <summary>
    /// 显示"暂无技能"提示
    /// </summary>
    private void ShowNoSkillsMessage()
    {
        if (skillDetailPanel != null)
        {
            skillDetailPanel.SetActive(true);
        }
        
        if (skillNameText != null)
        {
            skillNameText.text = "暂无技能";
        }
        
        if (skillDescriptionText != null)
        {
            skillDescriptionText.text = "该宝物还没有配置技能";
        }
        
        if (skillEffectText != null)
        {
            skillEffectText.text = "";
        }
        
        if (skillDetailIcon != null)
        {
            skillDetailIcon.gameObject.SetActive(false);
        }
    }
    
    /// <summary>
    /// 创建技能图标
    /// </summary>
    private void CreateSkillIcon(TreasureSkillConfig skill, int index)
    {
        Debug.Log($"[TreasureSkillUI] >>> CreateSkillIcon 开始: {skill.SkillName}");
        
        if (skillIconPrefab == null)
        {
            Debug.LogError("[TreasureSkillUI] ❌ skillIconPrefab 为 null！");
            return;
        }
        
        if (skillIconContainer == null)
        {
            Debug.LogError("[TreasureSkillUI] ❌ skillIconContainer 为 null！");
            return;
        }
        
        Debug.Log($"[TreasureSkillUI] skillIconPrefab: {skillIconPrefab.name}");
        Debug.Log($"[TreasureSkillUI] skillIconContainer: {skillIconContainer.name}");
        
        // 实例化技能图标
        GameObject iconObj = Instantiate(skillIconPrefab, skillIconContainer);
        iconObj.name = $"SkillIcon_{skill.SkillID}";
        iconObj.SetActive(true); // 确保激活
        _spawnedSkillIcons.Add(iconObj);
        
        Debug.Log($"[TreasureSkillUI] ✅ 实例化成功: {iconObj.name}");
        
        // 获取组件
        var iconImage = iconObj.transform.Find("Icon")?.GetComponent<Image>();
        if (iconImage == null)
        {
            Debug.LogWarning($"[TreasureSkillUI] ⚠️ 找不到Icon子物体！");
        }
        else
        {
            Debug.Log($"[TreasureSkillUI] ✅ 找到Icon组件");
        }
        
        var button = iconObj.GetComponent<Button>();
        if (button == null)
        {
            Debug.LogWarning($"[TreasureSkillUI] ⚠️ 找不到Button组件！");
        }
        else
        {
            Debug.Log($"[TreasureSkillUI] ✅ 找到Button组件");
        }
        
        // 加载技能图标
        if (iconImage != null && !string.IsNullOrEmpty(skill.IconKey))
        {
            LoadSkillIcon(skill.IconKey, iconImage);
        }
        
        // 绑定点击事件
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => ShowSkillDetail(skill));
        }
        
        Debug.Log($"[TreasureSkillUI] <<< CreateSkillIcon 完成: {skill.SkillName}");
    }
    
    /// <summary>
    /// 加载技能图标（Addressables）
    /// 注意：iconKey就是Addressables的Key，Group在Addressables配置中已设置为TreasureSkills
    /// </summary>
    private void LoadSkillIcon(string iconKey, Image targetImage)
    {
        if (string.IsNullOrEmpty(iconKey))
        {
            Debug.LogWarning("[TreasureSkillUI] ⚠️ 技能图标Key为空");
            if (targetImage != null)
                targetImage.gameObject.SetActive(false);
            return;
        }
        
        // 直接使用iconKey作为Addressables的Key加载
        Addressables.LoadAssetAsync<Sprite>(iconKey).Completed += (handle) =>
        {
            if (handle.Status == AsyncOperationStatus.Succeeded && targetImage != null)
            {
                targetImage.sprite = handle.Result;
                Debug.Log($"[TreasureSkillUI] ✅ 技能图标加载成功: {iconKey}");
            }
            else
            {
                Debug.LogWarning($"[TreasureSkillUI] ⚠️ 技能图标加载失败: {iconKey}");
                if (targetImage != null)
                {
                    targetImage.gameObject.SetActive(false);
                }
            }
        };
    }
    
    /// <summary>
    /// 显示技能详情
    /// </summary>
    private void ShowSkillDetail(TreasureSkillConfig skill)
    {
        Debug.Log($"[TreasureSkillUI] >>> ShowSkillDetail: {skill.SkillName}");
        
        if (skillDetailPanel == null)
        {
            Debug.LogWarning("[TreasureSkillUI] ⚠️ 技能详情面板未设置！");
            return;
        }
        
        skillDetailPanel.SetActive(true);
        
        // 设置技能名称
        if (skillNameText != null)
        {
            skillNameText.text = skill.SkillName;
            Debug.Log($"[TreasureSkillUI] 设置技能名称: {skill.SkillName}");
        }
        
        // 设置技能描述
        if (skillDescriptionText != null)
        {
            skillDescriptionText.text = skill.Description;
            Debug.Log($"[TreasureSkillUI] 设置技能描述");
        }
        
        // 设置技能效果
        if (skillEffectText != null)
        {
            string effectText = GetEffectText(skill);
            skillEffectText.text = effectText;
            Debug.Log($"[TreasureSkillUI] 设置技能效果: {effectText}");
        }
        
        // 加载技能图标到详情面板
        if (skillDetailIcon != null)
        {
            skillDetailIcon.gameObject.SetActive(true); // 确保激活
            if (!string.IsNullOrEmpty(skill.IconKey))
            {
                LoadSkillIcon(skill.IconKey, skillDetailIcon);
            }
        }
        
        Debug.Log($"[TreasureSkillUI] <<< ShowSkillDetail 完成");
    }
    
    /// <summary>
    /// 根据效果类型生成效果文本
    /// </summary>
    private string GetEffectText(TreasureSkillConfig skill)
    {
        switch (skill.EffectType)
        {
            case "IncomeBoost":
                return $"效果：产出速度提升 {skill.EffectValue1}%";
            
            case "ValueBoost":
                return $"效果：宝物价值提升 {skill.EffectValue1}%";
            
            case "GoldMultiplier":
                return $"效果：金币获取翻 {skill.EffectValue1} 倍";
            
            case "AllBoost":
                return $"效果：所有属性提升 {skill.EffectValue1}%";
            
            case "SuperBoost":
                return $"效果：所有产出翻 {skill.EffectValue1} 倍";
            
            default:
                return $"效果：{skill.EffectType} ({skill.EffectValue1}, {skill.EffectValue2})";
        }
    }
    
    /// <summary>
    /// 清除所有技能图标
    /// </summary>
    private void ClearSkillIcons()
    {
        foreach (var icon in _spawnedSkillIcons)
        {
            if (icon != null)
            {
                Destroy(icon);
            }
        }
        _spawnedSkillIcons.Clear();
    }
    
    /// <summary>
    /// 隐藏技能详情面板
    /// </summary>
    public void HideSkillDetail()
    {
        if (skillDetailPanel != null)
        {
            skillDetailPanel.SetActive(false);
        }
    }
    
    private void OnDestroy()
    {
        ClearSkillIcons();
    }
}

