using UnityEngine;
using UnityEngine.UI;
using System;

public class YardDecorInteractable : MonoBehaviour
{
    [Header("装饰品信息")]
    public int decorID = -1; // 装饰品ID，-1表示空位置
    public YardDecorType decorType; // 装饰品类型
    public bool isPlaceholder = false; // 是否为占位符
    
    [Header("交互设置")]
    public float interactionDistance = 2f; // 交互距离
    public bool showInteractionPrompt = true; // 是否显示交互提示
    public GameObject interactionPromptUI; // 交互提示UI
    public KeyCode interactionKey = KeyCode.E; // 交互按键（调试用）
    
    [Header("视觉反馈")]
    public bool enableHighlight = true; // 是否启用高亮效果
    public Color highlightColor = Color.yellow; // 高亮颜色
    public float highlightIntensity = 1.5f; // 高亮强度
    public bool enableOutline = true; // 是否启用描边效果
    
    [Header("碰撞设置")]
    public bool blockMovement = true; // 是否阻挡玩家移动
    public LayerMask playerLayerMask = 1; // 玩家图层
    
    // 事件
    public static event Action<YardDecorInteractable> OnDecorClicked;
    public static event Action<YardDecorInteractable> OnDecorInteracted;
    
    // 私有变量
    private Collider2D col2D;
    private SpriteRenderer spriteRenderer;
    private Color originalColor;
    private bool isHighlighted = false;
    private bool playerInRange = false;
    private Transform playerTransform;
    private YardPlayerController playerController;
    
    // 组件缓存
    private Outline outline;
    
    // 注意：YardDecorType 枚举已在 PersonalYardDecorData.cs 中定义
    // public enum YardDecorType { Roof, Wall, Well, Altar, Gate }
    
    private void Start()
    {
        InitializeComponents();
        SetupCollider();
        SetupVisuals();
        
        // 查找玩家
        var player = FindObjectOfType<YardPlayerController>();
        if (player != null)
        {
            playerTransform = player.transform;
            playerController = player;
        }
        
        Debug.Log($"[YardDecorInteractable] 装饰品交互组件初始化: ID={decorID}, 类型={decorType}");
    }
    
    private void Update()
    {
        // 检查玩家距离
        CheckPlayerDistance();
        
        // 处理键盘交互（调试用）
        if (playerInRange && Input.GetKeyDown(interactionKey))
        {
            Interact();
        }
    }
    
    /// <summary>
    /// 初始化组件
    /// </summary>
    private void InitializeComponents()
    {
        // 获取碰撞体
        col2D = GetComponent<Collider2D>();
        if (col2D == null)
        {
            col2D = gameObject.AddComponent<BoxCollider2D>();
        }
        
        // 获取精灵渲染器
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }
        
        // 获取或添加描边组件
        if (enableOutline)
        {
            outline = GetComponent<Outline>();
            if (outline == null && spriteRenderer != null)
            {
                // 注意：Outline通常用于UI，对于2D精灵可能需要使用其他描边解决方案
                // 这里仅作示例，实际项目中可能需要自定义描边效果
            }
        }
    }
    
    /// <summary>
    /// 设置碰撞体
    /// </summary>
    private void SetupCollider()
    {
        if (col2D == null) return;
        
        // 设置为触发器，用于检测玩家接近
        col2D.isTrigger = !blockMovement;
        
        // 如果需要阻挡移动，添加额外的碰撞体
        if (blockMovement)
        {
            // 主碰撞体用于阻挡
            col2D.isTrigger = false;
            
            // 添加触发器用于检测交互
            GameObject triggerObj = new GameObject("InteractionTrigger");
            triggerObj.transform.SetParent(transform);
            triggerObj.transform.localPosition = Vector3.zero;
            triggerObj.layer = gameObject.layer;
            
            CircleCollider2D triggerCollider = triggerObj.AddComponent<CircleCollider2D>();
            triggerCollider.isTrigger = true;
            triggerCollider.radius = interactionDistance;
            
            // 添加触发器脚本
            YardDecorTrigger trigger = triggerObj.AddComponent<YardDecorTrigger>();
            trigger.parentInteractable = this;
        }
        else
        {
            // 直接使用主碰撞体作为触发器
            if (col2D is CircleCollider2D circleCol)
            {
                circleCol.radius = interactionDistance;
            }
            else if (col2D is BoxCollider2D boxCol)
            {
                boxCol.size = Vector2.one * interactionDistance * 2f;
            }
        }
    }
    
    /// <summary>
    /// 设置视觉效果
    /// </summary>
    private void SetupVisuals()
    {
        // 初始化交互提示UI
        if (interactionPromptUI != null)
        {
            interactionPromptUI.SetActive(false);
        }
    }
    
    /// <summary>
    /// 检查玩家距离
    /// </summary>
    private void CheckPlayerDistance()
    {
        if (playerTransform == null) return;
        
        float distance = Vector2.Distance(transform.position, playerTransform.position);
        bool inRange = distance <= interactionDistance;
        
        if (inRange != playerInRange)
        {
            playerInRange = inRange;
            
            if (playerInRange)
            {
                OnPlayerEnterRange();
            }
            else
            {
                OnPlayerExitRange();
            }
        }
    }
    
    /// <summary>
    /// 玩家进入交互范围
    /// </summary>
    public void OnPlayerEnterRange()
    {
        if (enableHighlight)
        {
            SetHighlight(true);
        }
        
        if (showInteractionPrompt && interactionPromptUI != null)
        {
            interactionPromptUI.SetActive(true);
        }
        
        Debug.Log($"[YardDecorInteractable] 玩家进入交互范围: {decorType}");
    }
    
    /// <summary>
    /// 玩家离开交互范围
    /// </summary>
    public void OnPlayerExitRange()
    {
        if (enableHighlight)
        {
            SetHighlight(false);
        }
        
        if (interactionPromptUI != null)
        {
            interactionPromptUI.SetActive(false);
        }
        
        Debug.Log($"[YardDecorInteractable] 玩家离开交互范围: {decorType}");
    }
    
    /// <summary>
    /// 设置高亮效果
    /// </summary>
    private void SetHighlight(bool highlight)
    {
        if (spriteRenderer == null || !enableHighlight) return;
        
        isHighlighted = highlight;
        
        if (highlight)
        {
            spriteRenderer.color = originalColor * highlightColor * highlightIntensity;
        }
        else
        {
            spriteRenderer.color = originalColor;
        }
        
        // 设置描边效果
        if (outline != null)
        {
            outline.enabled = highlight;
        }
    }
    
    /// <summary>
    /// 交互方法
    /// </summary>
    public void Interact()
    {
        if (!playerInRange) return;
        
        Debug.Log($"[YardDecorInteractable] 交互触发: ID={decorID}, 类型={decorType}");
        
        // 触发交互事件
        OnDecorInteracted?.Invoke(this);
        
        // 如果是占位符，直接打开选择界面
        if (isPlaceholder)
        {
            OpenDecorSelectionUI();
        }
        else
        {
            // 如果已有装饰品，显示替换选项
            OpenDecorReplaceUI();
        }
    }
    
    /// <summary>
    /// 点击交互（用于触屏）
    /// </summary>
    public void OnClick()
    {
        // 检查玩家是否在范围内
        if (!playerInRange)
        {
            // 如果玩家不在范围内，让玩家移动到这里
            MovePlayerToInteraction();
            return;
        }
        
        // 触发点击事件
        OnDecorClicked?.Invoke(this);
        
        // 执行交互
        Interact();
    }
    
    /// <summary>
    /// 让玩家移动到交互位置
    /// </summary>
    private void MovePlayerToInteraction()
    {
        if (playerController == null) return;
        
        // 计算玩家应该移动到的位置
        Vector2 direction = (playerTransform.position - transform.position).normalized;
        Vector2 targetPosition = (Vector2)transform.position + direction * (interactionDistance * 0.8f);
        
        // 这里可以实现自动寻路或简单的移动逻辑
        // 暂时只是提示玩家需要靠近
        Debug.Log($"[YardDecorInteractable] 玩家需要靠近才能交互: {decorType}");
    }
    
    /// <summary>
    /// 打开装饰品选择UI
    /// </summary>
    private void OpenDecorSelectionUI()
    {
        // 调用现有的院子装饰品选择系统
        var yardUI = FindObjectOfType<PersonalYardUI>();
        if (yardUI != null)
        {
            // 根据装饰品类型调用相应的按钮点击事件
            switch (decorType)
            {
                case YardDecorType.Roof:
                    if (yardUI.roofButton != null)
                        yardUI.roofButton.onClick.Invoke();
                    break;
                case YardDecorType.Wall:
                    // 左墙或右墙，这里选择左墙作为默认
                    if (yardUI.leftWallButton != null)
                        yardUI.leftWallButton.onClick.Invoke();
                    break;
                case YardDecorType.Well:
                    // 井没有直接按钮，需要通过其他方式触发
                    Debug.Log("[YardDecorInteractable] 井的选择需要特殊处理");
                    break;
                case YardDecorType.Altar:
                    if (yardUI.altarButton != null)
                        yardUI.altarButton.onClick.Invoke();
                    break;
                case YardDecorType.Gate:
                    if (yardUI.gateButton != null)
                        yardUI.gateButton.onClick.Invoke();
                    break;
                default:
                    Debug.LogWarning($"[YardDecorInteractable] 未知装饰品类型: {decorType}");
                    break;
            }
        }
        else
        {
            Debug.LogError("[YardDecorInteractable] 未找到PersonalYardUI组件");
        }
        
        Debug.Log($"[YardDecorInteractable] 打开装饰品选择UI: {decorType}");
    }
    
    /// <summary>
    /// 打开装饰品替换UI
    /// </summary>
    private void OpenDecorReplaceUI()
    {
        Debug.Log($"[YardDecorInteractable] 打开装饰品替换UI: ID={decorID}, 类型={decorType}");
        
        // 这里可以显示当前装饰品的信息和替换选项
        OpenDecorSelectionUI(); // 暂时复用选择UI
    }
    
    /// <summary>
    /// 设置装饰品ID
    /// </summary>
    public void SetDecorID(int id)
    {
        decorID = id;
        isPlaceholder = (id == -1);
    }
    
    /// <summary>
    /// 设置装饰品类型
    /// </summary>
    public void SetDecorType(YardDecorType type)
    {
        decorType = type;
    }
    
    /// <summary>
    /// 启用/禁用交互
    /// </summary>
    public void SetInteractionEnabled(bool enabled)
    {
        this.enabled = enabled;
        if (col2D != null)
        {
            col2D.enabled = enabled;
        }
    }
    
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (blockMovement) return; // 如果阻挡移动，由专门的触发器处理
        
        if (((1 << other.gameObject.layer) & playerLayerMask) != 0)
        {
            OnPlayerEnterRange();
        }
    }
    
    private void OnTriggerExit2D(Collider2D other)
    {
        if (blockMovement) return;
        
        if (((1 << other.gameObject.layer) & playerLayerMask) != 0)
        {
            OnPlayerExitRange();
        }
    }
    
    private void OnDrawGizmosSelected()
    {
        // 绘制交互范围
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, interactionDistance);
        
        // 绘制碰撞体
        if (col2D != null && blockMovement)
        {
            Gizmos.color = Color.red;
            if (col2D is BoxCollider2D boxCol)
            {
                Gizmos.DrawWireCube(transform.position, boxCol.size);
            }
            else if (col2D is CircleCollider2D circleCol)
            {
                Gizmos.DrawWireSphere(transform.position, circleCol.radius);
            }
        }
    }
}

/// <summary>
/// 装饰品触发器辅助类
/// </summary>
public class YardDecorTrigger : MonoBehaviour
{
    [HideInInspector]
    public YardDecorInteractable parentInteractable;
    
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (parentInteractable != null && 
            ((1 << other.gameObject.layer) & parentInteractable.playerLayerMask) != 0)
        {
            parentInteractable.OnPlayerEnterRange();
        }
    }
    
    private void OnTriggerExit2D(Collider2D other)
    {
        if (parentInteractable != null && 
            ((1 << other.gameObject.layer) & parentInteractable.playerLayerMask) != 0)
        {
            parentInteractable.OnPlayerExitRange();
        }
    }
}
