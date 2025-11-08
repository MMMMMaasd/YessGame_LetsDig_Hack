using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TreasureDetailPanel : MonoBehaviour
{
    [Header("宝物详情面板")]
    public GameObject detailPanel;
    public Image treasureIcon;
    public TMP_Text treasureNameText;
    public TMP_Text treasureRarityText;
    public TMP_Text treasureIncomeText;
    public TMP_Text treasureDescriptionText;
    public TMP_Text treasureLevelText;
    public Button equipButton;
    public Button closeButton;
    public GameObject equippedIndicator; // 已装配指示器
    
    private TreasureInstance currentTreasure;
    private bool isFromShowcase; // 是否来自展台选择
    private int targetShowcaseIndex = -1; // 目标展台索引
    
    private void Start()
    {
        if (equipButton != null)
            equipButton.onClick.AddListener(OnEquipClick);
            
        if (closeButton != null)
            closeButton.onClick.AddListener(OnCloseClick);
            
        // 订阅玩家数据变化事件，实时更新宝物信息
        DigManager.OnPlayerDataChanged += OnPlayerDataChanged;
    }
    
    /// <summary>
    /// 玩家数据变化时的事件处理
    /// </summary>
    private void OnPlayerDataChanged()
    {
        // 如果当前有显示的宝物且面板处于活跃状态，则更新UI
        if (currentTreasure != null && detailPanel != null && detailPanel.activeInHierarchy)
        {
            UpdateTreasureInfo();
            Debug.Log("[TreasureDetailPanel] 玩家数据变化，已更新宝物详情面板");
        }
    }
    
    /// <summary>
    /// 组件销毁时取消事件订阅
    /// </summary>
    private void OnDestroy()
    {
        // 取消事件订阅，避免内存泄漏
        DigManager.OnPlayerDataChanged -= OnPlayerDataChanged;
    }
    
    public void ShowTreasureDetail(TreasureInstance treasure, bool fromShowcase = false, int showcaseIndex = -1)
    {
        currentTreasure = treasure;
        isFromShowcase = fromShowcase;
        targetShowcaseIndex = showcaseIndex;
        
        if (detailPanel != null)
        {
            detailPanel.SetActive(true);
            UpdateTreasureInfo();
        }
    }
    
    private void UpdateTreasureInfo()
    {
        if (currentTreasure == null || currentTreasure.Template == null) return;
        
        var treasure = currentTreasure.Template;
        
        // 更新宝物图标
        if (treasureIcon != null)
        {
            treasureIcon.sprite = treasure.FullSprite;
        }
        
        // 更新宝物名称
        if (treasureNameText != null)
        {
            treasureNameText.text = treasure.treasureName;
        }
        
        // 更新稀有度（使用当前稀有度，考虑升阶）
        if (treasureRarityText != null)
        {
            treasureRarityText.text = $"稀有度：{currentTreasure.GetCurrentRarity()}";
        }
        
        // 更新赚钱速度
        if (treasureIncomeText != null)
        {
            // 🔧 修复：使用GetIncomePerVisitor方法（考虑等级、品质、星级、稀有度）
            float actualIncome = currentTreasure.GetTreasureIncome_WithoutShowcase();
            treasureIncomeText.text = $"赚钱速度：{actualIncome:F1}/访客";
        }
        
        // 更新等级
        if (treasureLevelText != null)
        {
            treasureLevelText.text = $"等级：{currentTreasure.Level}";
        }
        
        // 更新描述（如果有的话）（使用当前稀有度）
        if (treasureDescriptionText != null)
        {
            treasureDescriptionText.text = $"宝物描述：这是一个{currentTreasure.GetCurrentRarity()}级别的宝物，等级{currentTreasure.Level}。";
        }
        
        // 更新已装配指示器
        UpdateEquippedIndicator();
        
        // 更新按钮文本
        if (equipButton != null)
        {
            if (isFromShowcase)
            {
                equipButton.GetComponentInChildren<TMP_Text>().text = "上展台";
            }
            else
            {
                equipButton.GetComponentInChildren<TMP_Text>().text = "装备";
            }
        }
    }
    
    private void UpdateEquippedIndicator()
    {
        if (equippedIndicator == null) return;
        
        bool isEquipped = false;
        
        if (DigManager.Instance != null)
        {
            // 检查是否在展台上
            foreach (var showcase in DigManager.Instance.Player.Showcases)
            {
                if (showcase == currentTreasure)
                {
                    isEquipped = true;
                    break;
                }
            }
        }
        
        equippedIndicator.SetActive(isEquipped);
        
        // 更新按钮文本和状态
        if (equipButton != null)
        {
            var buttonText = equipButton.GetComponentInChildren<TMP_Text>();
            if (buttonText != null)
            {
                if (isEquipped)
                {
                    buttonText.text = "已装备";
                    equipButton.interactable = false;
                }
                else
                {
                    if (isFromShowcase)
                    {
                        buttonText.text = "上展台";
                    }
                    else
                    {
                        buttonText.text = "装备";
                    }
                    equipButton.interactable = true;
                }
            }
        }
    }
    
    public void OnEquipClick()
    {
        if (currentTreasure == null || DigManager.Instance == null) return;
        
        if (isFromShowcase)
        {
            // 来自展台选择，直接装备到指定展台
            if (targetShowcaseIndex >= 0 && targetShowcaseIndex < DigManager.Instance.Player.Showcases.Count)
            {
                // 使用新的展台维护方法
                DigManager.Instance.Player.PlaceTreasureOnShowcase(currentTreasure, targetShowcaseIndex);
                DigManager.Instance.SavePlayerData();
                Debug.Log($"宝物 {currentTreasure.Template.treasureName} 已装备到展台 {targetShowcaseIndex}");
            }
        }
        else
        {
            // 来自仓库，找到第一个空展台
            for (int i = 0; i < DigManager.Instance.Player.Showcases.Count; i++)
            {
                if (DigManager.Instance.Player.ShowcaseStatus[i] == 0)
                {
                    // 使用新的展台维护方法
                    DigManager.Instance.Player.PlaceTreasureOnShowcase(currentTreasure, i);
                    DigManager.Instance.SavePlayerData();
                    Debug.Log($"宝物 {currentTreasure.Template.treasureName} 已装备到展台 {i}");
                    break;
                }
            }
        }
        
        // 更新UI
        UpdateEquippedIndicator();
        
        // 通知主界面刷新
        var mainMenuUI = FindObjectOfType<MainMenuShowcaseManager>();
        if (mainMenuUI != null)
        {
            mainMenuUI.RefreshShowcases();
        }
    }
    
    public void OnCloseClick()
    {
        if (detailPanel != null)
        {
            detailPanel.SetActive(false);
        }
    }
}
