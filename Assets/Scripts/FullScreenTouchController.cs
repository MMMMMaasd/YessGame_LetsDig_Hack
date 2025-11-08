using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// 全屏触控移动控制器 - 无可见摇杆，全屏触控
/// </summary>
public class FullScreenTouchController : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
    [Header("触控设置")]
    public float movementSensitivity = 2f; // 移动灵敏度
    public float deadZone = 10f; // 死区（像素）
    public bool showTouchIndicator = true; // 是否显示触摸指示器
    public float maxMoveDistance = 150f; // 最大移动距离（用于计算输入强度）
    
    [Header("视觉反馈")]
    public GameObject touchIndicatorPrefab; // 触摸指示器预制体
    public Color touchIndicatorColor = new Color(1f, 1f, 1f, 0.5f); // 指示器颜色
    public float indicatorSize = 100f; // 指示器大小
    
    [Header("触控区域")]
    public bool useFullScreen = true; // 是否使用全屏触控
    public RectTransform touchArea; // 自定义触控区域（如果不使用全屏）
    
    // 触控状态
    private bool isTouching = false;
    private Vector2 touchStartPosition;
    private Vector2 currentTouchPosition;
    private Vector2 inputVector = Vector2.zero;
    private int currentTouchId = -1;
    
    // 视觉指示器
    private GameObject touchIndicator;
    private Image indicatorImage;
    private RectTransform indicatorRect;
    
    // 画布引用
    private Canvas parentCanvas;
    private RectTransform canvasRect;
    
    // 公共属性
    public Vector2 InputVector => inputVector;
    public bool IsTouching => isTouching;
    public float InputMagnitude => inputVector.magnitude;
    public Vector2 TouchStartPos => touchStartPosition;
    public Vector2 CurrentTouchPos => currentTouchPosition;
    
    // 事件
    public System.Action<Vector2> OnTouchStart;
    public System.Action<Vector2> OnTouchEnd;
    public System.Action<Vector2, Vector2> OnTouchMove; // 起始位置, 当前位置
    
    private void Start()
    {
        InitializeComponents();
        CreateTouchIndicator();
        
        Debug.Log("[FullScreenTouchController] 全屏触控系统初始化完成");
    }
    
    /// <summary>
    /// 初始化组件
    /// </summary>
    private void InitializeComponents()
    {
        // 获取画布
        parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null)
        {
            canvasRect = parentCanvas.GetComponent<RectTransform>();
        }
        
        // 如果使用全屏触控，设置为全屏大小
        if (useFullScreen)
        {
            RectTransform rect = GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = Vector2.zero;
            }
        }
        
        // 确保有Image组件用于接收触控事件
        Image image = GetComponent<Image>();
        if (image == null)
        {
            image = gameObject.AddComponent<Image>();
        }
        
        // 设置为完全透明，不可见但能接收事件
        image.color = Color.clear;
        image.raycastTarget = true;
    }
    
    /// <summary>
    /// 创建触摸指示器
    /// </summary>
    private void CreateTouchIndicator()
    {
        if (!showTouchIndicator) return;
        
        if (touchIndicatorPrefab != null)
        {
            // 使用预制体
            touchIndicator = Instantiate(touchIndicatorPrefab, transform.parent);
        }
        else
        {
            // 创建简单的圆形指示器
            touchIndicator = new GameObject("TouchIndicator");
            touchIndicator.transform.SetParent(transform.parent, false);
            
            indicatorRect = touchIndicator.AddComponent<RectTransform>();
            indicatorRect.sizeDelta = new Vector2(indicatorSize, indicatorSize);
            
            indicatorImage = touchIndicator.AddComponent<Image>();
            indicatorImage.sprite = CreateCircleSprite();
            indicatorImage.color = touchIndicatorColor;
            indicatorImage.raycastTarget = false; // 不阻挡触控事件
        }
        
        // 初始隐藏
        touchIndicator.SetActive(false);
    }
    
    /// <summary>
    /// 处理触摸开始
    /// </summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        // 如果已经有触摸在进行，忽略新的触摸
        if (isTouching && currentTouchId != eventData.pointerId)
        {
            return;
        }
        
        isTouching = true;
        currentTouchId = eventData.pointerId;
        
        // 记录触摸起始位置（屏幕坐标）
        touchStartPosition = eventData.position;
        currentTouchPosition = eventData.position;
        
        // 显示触摸指示器
        if (showTouchIndicator && touchIndicator != null)
        {
            Vector2 localPos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, 
                touchStartPosition, 
                parentCanvas.worldCamera, 
                out localPos
            );
            
            indicatorRect.anchoredPosition = localPos;
            touchIndicator.SetActive(true);
        }
        
        // 触发事件
        OnTouchStart?.Invoke(touchStartPosition);
        
        Debug.Log($"[FullScreenTouchController] 触摸开始: {touchStartPosition}");
    }
    
    /// <summary>
    /// 处理触摸拖拽
    /// </summary>
    public void OnDrag(PointerEventData eventData)
    {
        if (!isTouching || currentTouchId != eventData.pointerId) return;
        
        // 更新当前触摸位置
        currentTouchPosition = eventData.position;
        
        // 计算偏移量
        Vector2 touchDelta = currentTouchPosition - touchStartPosition;
        
        // 应用死区
        if (touchDelta.magnitude < deadZone)
        {
            inputVector = Vector2.zero;
        }
        else
        {
            // 计算输入向量
            Vector2 direction = touchDelta.normalized;
            float distance = Mathf.Min(touchDelta.magnitude - deadZone, maxMoveDistance);
            float intensity = distance / maxMoveDistance;
            
            inputVector = direction * intensity * movementSensitivity;
            
            // 限制输入强度
            inputVector = Vector2.ClampMagnitude(inputVector, 1f);
        }
        
        // 更新触摸指示器
        UpdateTouchIndicator();
        
        // 触发事件
        OnTouchMove?.Invoke(touchStartPosition, currentTouchPosition);
        
        Debug.Log($"[FullScreenTouchController] 触摸移动: 偏移={touchDelta}, 输入={inputVector}");
    }
    
    /// <summary>
    /// 处理触摸结束
    /// </summary>
    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isTouching || currentTouchId != eventData.pointerId) return;
        
        isTouching = false;
        currentTouchId = -1;
        inputVector = Vector2.zero;
        
        // 隐藏触摸指示器
        if (touchIndicator != null)
        {
            touchIndicator.SetActive(false);
        }
        
        // 触发事件
        OnTouchEnd?.Invoke(currentTouchPosition);
        
        Debug.Log("[FullScreenTouchController] 触摸结束");
    }
    
    /// <summary>
    /// 更新触摸指示器
    /// </summary>
    private void UpdateTouchIndicator()
    {
        if (!showTouchIndicator || touchIndicator == null || !isTouching) return;
        
        // 更新指示器位置到当前触摸位置
        Vector2 localPos;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect, 
            currentTouchPosition, 
            parentCanvas.worldCamera, 
            out localPos
        );
        
        indicatorRect.anchoredPosition = localPos;
        
        // 可选：根据输入强度调整指示器大小或颜色
        float intensity = inputVector.magnitude;
        if (indicatorImage != null)
        {
            Color color = touchIndicatorColor;
            color.a = 0.3f + intensity * 0.4f; // 根据强度调整透明度
            indicatorImage.color = color;
        }
    }
    
    /// <summary>
    /// 获取方向向量（8方向）
    /// </summary>
    public Vector2 GetDirection8Way()
    {
        if (inputVector.magnitude < 0.1f)
            return Vector2.zero;
        
        float angle = Mathf.Atan2(inputVector.y, inputVector.x) * Mathf.Rad2Deg;
        
        // 8方向量化
        int direction = Mathf.RoundToInt(angle / 45f);
        direction = (direction + 8) % 8;
        
        Vector2[] directions = {
            Vector2.right,      // 0°
            new Vector2(1, 1).normalized,   // 45°
            Vector2.up,         // 90°
            new Vector2(-1, 1).normalized,  // 135°
            Vector2.left,       // 180°
            new Vector2(-1, -1).normalized, // 225°
            Vector2.down,       // 270°
            new Vector2(1, -1).normalized   // 315°
        };
        
        return directions[direction];
    }
    
    /// <summary>
    /// 获取4方向向量
    /// </summary>
    public Vector2 GetDirection4Way()
    {
        if (inputVector.magnitude < 0.1f)
            return Vector2.zero;
        
        if (Mathf.Abs(inputVector.x) > Mathf.Abs(inputVector.y))
        {
            return inputVector.x > 0 ? Vector2.right : Vector2.left;
        }
        else
        {
            return inputVector.y > 0 ? Vector2.up : Vector2.down;
        }
    }
    
    /// <summary>
    /// 设置触控灵敏度
    /// </summary>
    public void SetSensitivity(float sensitivity)
    {
        movementSensitivity = sensitivity;
    }
    
    /// <summary>
    /// 设置死区大小
    /// </summary>
    public void SetDeadZone(float deadZone)
    {
        this.deadZone = deadZone;
    }
    
    /// <summary>
    /// 启用/禁用触摸指示器
    /// </summary>
    public void SetTouchIndicatorEnabled(bool enabled)
    {
        showTouchIndicator = enabled;
        if (touchIndicator != null)
        {
            touchIndicator.SetActive(enabled && isTouching);
        }
    }
    
    /// <summary>
    /// 创建圆形精灵
    /// </summary>
    private Sprite CreateCircleSprite()
    {
        int size = 64;
        Texture2D texture = new Texture2D(size, size);
        Color[] colors = new Color[size * size];
        
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float radius = size / 2f - 2f;
        
        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                if (distance <= radius)
                {
                    float alpha = 1f - (distance / radius) * 0.5f; // 渐变效果
                    colors[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
                else
                {
                    colors[y * size + x] = Color.clear;
                }
            }
        }
        
        texture.SetPixels(colors);
        texture.Apply();
        
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
    
    private void OnDestroy()
    {
        // 清理事件
        OnTouchStart = null;
        OnTouchEnd = null;
        OnTouchMove = null;
    }
    
    // 调试用：在Scene视图中显示触控信息
    private void OnDrawGizmos()
    {
        if (!isTouching) return;
        
        // 转换屏幕坐标到世界坐标（仅用于调试显示）
        Vector3 startWorld = Camera.main.ScreenToWorldPoint(new Vector3(touchStartPosition.x, touchStartPosition.y, 10f));
        Vector3 currentWorld = Camera.main.ScreenToWorldPoint(new Vector3(currentTouchPosition.x, currentTouchPosition.y, 10f));
        
        // 绘制触摸起始点
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(startWorld, 0.5f);
        
        // 绘制当前触摸点
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(currentWorld, 0.3f);
        
        // 绘制连线
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(startWorld, currentWorld);
        
        // 绘制输入向量
        Gizmos.color = Color.blue;
        Gizmos.DrawRay(startWorld, new Vector3(inputVector.x, inputVector.y, 0) * 2f);
    }
}
