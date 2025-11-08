using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
    [Header("摇杆设置")]
    public RectTransform joystickBackground; // 摇杆背景圆圈
    public RectTransform joystickHandle; // 摇杆手柄
    public float joystickRange = 100f; // 摇杆活动范围
    public bool hideOnRelease = true; // 释放时是否隐藏摇杆
    
    [Header("输入设置")]
    public float deadZone = 0.1f; // 死区，避免微小输入
    
    // 输入值
    private Vector2 inputVector;
    private bool isPressed = false;
    private Vector2 joystickCenter;
    private Canvas parentCanvas;
    
    // 公共属性
    public Vector2 InputVector => inputVector;
    public bool IsPressed => isPressed;
    public float InputMagnitude => inputVector.magnitude;
    
    private void Start()
    {
        // 获取父Canvas用于坐标转换
        parentCanvas = GetComponentInParent<Canvas>();
        
        // 设置初始状态
        if (hideOnRelease)
        {
            SetJoystickVisibility(false);
        }
        
        // 记录摇杆中心位置
        joystickCenter = joystickBackground.anchoredPosition;
        
        Debug.Log("[VirtualJoystick] 虚拟摇杆初始化完成");
    }
    
    public void OnPointerDown(PointerEventData eventData)
    {
        isPressed = true;
        
        // 如果设置为隐藏，则在按下时显示并移动到触摸位置
        if (hideOnRelease)
        {
            SetJoystickVisibility(true);
            MoveJoystickToPosition(eventData.position);
        }
        
        // 开始拖拽
        OnDrag(eventData);
        
        Debug.Log("[VirtualJoystick] 摇杆按下");
    }
    
    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
        inputVector = Vector2.zero;
        
        // 重置手柄位置
        if (joystickHandle != null)
        {
            joystickHandle.anchoredPosition = Vector2.zero;
        }
        
        // 如果设置为隐藏，则释放时隐藏
        if (hideOnRelease)
        {
            SetJoystickVisibility(false);
        }
        
        Debug.Log("[VirtualJoystick] 摇杆释放");
    }
    
    public void OnDrag(PointerEventData eventData)
    {
        if (!isPressed) return;
        
        // 将屏幕坐标转换为Canvas坐标
        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            joystickBackground, 
            eventData.position, 
            parentCanvas.worldCamera, 
            out localPoint
        );
        
        // 限制在摇杆范围内
        localPoint = Vector2.ClampMagnitude(localPoint, joystickRange);
        
        // 更新手柄位置
        if (joystickHandle != null)
        {
            joystickHandle.anchoredPosition = localPoint;
        }
        
        // 计算输入向量 (-1 到 1)
        inputVector = localPoint / joystickRange;
        
        // 应用死区
        if (inputVector.magnitude < deadZone)
        {
            inputVector = Vector2.zero;
        }
        
        Debug.Log($"[VirtualJoystick] 输入向量: {inputVector}, 强度: {InputMagnitude:F2}");
    }
    
    /// <summary>
    /// 移动摇杆到指定屏幕位置
    /// </summary>
    private void MoveJoystickToPosition(Vector2 screenPosition)
    {
        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentCanvas.transform as RectTransform,
            screenPosition,
            parentCanvas.worldCamera,
            out localPoint
        );
        
        joystickBackground.anchoredPosition = localPoint;
        joystickCenter = localPoint;
    }
    
    /// <summary>
    /// 设置摇杆可见性
    /// </summary>
    private void SetJoystickVisibility(bool visible)
    {
        if (joystickBackground != null)
        {
            joystickBackground.gameObject.SetActive(visible);
        }
    }
    
    /// <summary>
    /// 获取方向向量（8方向）
    /// </summary>
    public Vector2 GetDirection8Way()
    {
        if (inputVector.magnitude < deadZone)
            return Vector2.zero;
        
        float angle = Mathf.Atan2(inputVector.y, inputVector.x) * Mathf.Rad2Deg;
        
        // 8方向量化
        int direction = Mathf.RoundToInt(angle / 45f);
        direction = (direction + 8) % 8; // 确保为正数
        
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
        if (inputVector.magnitude < deadZone)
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
}
