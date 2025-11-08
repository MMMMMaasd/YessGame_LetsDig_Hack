using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 院子移动端控制管理器 - 全屏触控移动系统
/// </summary>
public class YardMobileController : MonoBehaviour
{
    [Header("核心组件")]
    public Canvas uiCanvas; // UI画布（必需）
    public Camera yardCamera; // 院子摄像机（可选，自动查找）
    
    [Header("玩家设置")]
    public GameObject existingPlayer; // 现有的玩家对象（优先使用）
    public Vector3 playerSpawnPosition = Vector3.zero; // 玩家出生位置（如果需要创建新玩家）
    public Sprite playerSprite; // 玩家精灵图片（可选）
    public Color playerColor = Color.blue; // 玩家颜色
    
    [Header("触控设置")]
    public float movementSensitivity = 1.5f; // 移动灵敏度
    public float deadZone = 15f; // 死区大小
    public bool showTouchIndicator = true; // 是否显示触摸指示器
    
    [Header("摄像机设置")]
    public float cameraFollowSpeed = 5f; // 摄像机跟随速度
    public float cameraSmoothTime = 0.3f; // 摄像机平滑时间
    public Vector2 cameraBoundsSize = new Vector2(2000f, 2000f); // 摄像机边界大小
    
    [Header("装饰品交互")]
    public float interactionDistance = 100f; // 交互距离
    public bool enableDecorInteraction = true; // 是否启用装饰品交互
    
    // 私有变量
    private GameObject playerInstance;
    private FullScreenTouchController touchController;
    private YardPlayerController playerController;
    private YardCameraController cameraController;
    private bool isInitialized = false;
    
    private void Start()
    {
        InitializeSystem();
    }
    
    /// <summary>
    /// 初始化系统
    /// </summary>
    private void InitializeSystem()
    {
        Debug.Log("[YardMobileController] 开始初始化全屏触控院子系统...");
        
        // 1. 自动查找或验证组件
        ValidateComponents();
        
        // 2. 设置玩家
        SetupPlayer();
        
        // 3. 创建全屏触控
        CreateTouchController();
        
        // 4. 设置摄像机跟随
        SetupCameraFollow();
        
        // 5. 设置装饰品交互
        if (enableDecorInteraction)
        {
            SetupDecorInteractions();
        }
        
        isInitialized = true;
        Debug.Log("[YardMobileController] 系统初始化完成！");
    }
    
    /// <summary>
    /// 验证和自动查找组件
    /// </summary>
    private void ValidateComponents()
    {
        // 查找UI画布
        if (uiCanvas == null)
        {
            uiCanvas = FindObjectOfType<Canvas>();
            if (uiCanvas == null)
            {
                Debug.LogError("[YardMobileController] 未找到Canvas！请确保场景中有Canvas组件。");
                return;
            }
        }
        
        // 查找摄像机
        if (yardCamera == null)
        {
            yardCamera = Camera.main;
            if (yardCamera == null)
            {
                yardCamera = FindObjectOfType<Camera>();
            }
        }
        
        if (yardCamera != null)
        {
            // 确保是正交摄像机
            yardCamera.orthographic = true;
            if (yardCamera.orthographicSize < 3f)
            {
                yardCamera.orthographicSize = 5f;
            }
        }
        
        Debug.Log("[YardMobileController] 组件验证完成");
    }
    
    /// <summary>
    /// 设置玩家（使用现有玩家或创建新玩家）
    /// </summary>
    private void SetupPlayer()
    {
        // 优先使用现有玩家
        if (existingPlayer != null)
        {
            playerInstance = existingPlayer;
            Debug.Log($"[YardMobileController] 使用现有玩家: {existingPlayer.name}");
        }
        else
        {
            // 尝试在场景中查找名为YardPlayer的对象
            GameObject foundPlayer = GameObject.Find("YardPlayer");
            if (foundPlayer != null)
            {
                playerInstance = foundPlayer;
                Debug.Log($"[YardMobileController] 找到现有玩家: {foundPlayer.name}");
            }
            else
            {
                // 如果没有找到现有玩家，创建新的
                CreateNewPlayer();
                return;
            }
        }
        
        // 配置现有玩家
        SetupExistingPlayer();
    }
    
    /// <summary>
    /// 配置现有玩家
    /// </summary>
    private void SetupExistingPlayer()
    {
        // 获取或添加玩家控制器
        playerController = playerInstance.GetComponent<YardPlayerController>();
        if (playerController == null)
        {
            playerController = playerInstance.AddComponent<YardPlayerController>();
        }
        
        // 配置控制器
        playerController.useImageComponent = true;
        playerController.useFullScreenTouch = true;
        playerController.moveSpeed = 200f;
        
        // 确保有必要的组件
        if (playerInstance.GetComponent<RectTransform>() == null)
        {
            Debug.LogWarning("[YardMobileController] 现有玩家缺少RectTransform组件，可能不是UI对象");
        }
        
        // 确保有碰撞体（用于交互检测）
        if (playerInstance.GetComponent<Collider2D>() == null)
        {
            CircleCollider2D collider = playerInstance.AddComponent<CircleCollider2D>();
            collider.radius = 32f;
            collider.isTrigger = true;
        }
        
        Debug.Log("[YardMobileController] 现有玩家配置完成");
    }
    
    /// <summary>
    /// 创建新玩家（仅在没有现有玩家时使用）
    /// </summary>
    private void CreateNewPlayer()
    {
        Debug.Log("[YardMobileController] 未找到现有玩家，创建新玩家...");
        
        // 创建玩家UI对象
        playerInstance = new GameObject("YardPlayer");
        playerInstance.transform.SetParent(uiCanvas.transform, false);
        
        // 设置RectTransform
        RectTransform rectTransform = playerInstance.AddComponent<RectTransform>();
        rectTransform.sizeDelta = new Vector2(64f, 64f);
        rectTransform.anchoredPosition = playerSpawnPosition;
        
        // 添加Image组件
        Image playerImage = playerInstance.AddComponent<Image>();
        if (playerSprite != null)
        {
            playerImage.sprite = playerSprite;
        }
        else
        {
            playerImage.sprite = CreateDefaultPlayerSprite();
        }
        playerImage.color = playerColor;
        
        // 添加碰撞体（用于交互检测）
        CircleCollider2D collider = playerInstance.AddComponent<CircleCollider2D>();
        collider.radius = 32f;
        collider.isTrigger = true;
        
        // 添加玩家控制器
        playerController = playerInstance.AddComponent<YardPlayerController>();
        playerController.useImageComponent = true;
        playerController.useFullScreenTouch = true;
        playerController.moveSpeed = 200f;
        
        Debug.Log("[YardMobileController] 新玩家创建完成");
    }
    
    /// <summary>
    /// 创建全屏触控控制器
    /// </summary>
    private void CreateTouchController()
    {
        // 创建全屏触控区域
        GameObject touchArea = new GameObject("FullScreenTouchArea");
        touchArea.transform.SetParent(uiCanvas.transform, false);
        
        // 设置为全屏
        RectTransform touchRect = touchArea.AddComponent<RectTransform>();
        touchRect.anchorMin = Vector2.zero;
        touchRect.anchorMax = Vector2.one;
        touchRect.anchoredPosition = Vector2.zero;
        touchRect.sizeDelta = Vector2.zero;
        
        // 添加全屏触控脚本
        touchController = touchArea.AddComponent<FullScreenTouchController>();
        touchController.movementSensitivity = movementSensitivity;
        touchController.deadZone = deadZone;
        touchController.maxMoveDistance = 200f;
        touchController.showTouchIndicator = showTouchIndicator;
        touchController.useFullScreen = true;
        
        // 连接到玩家控制器
        if (playerController != null)
        {
            playerController.fullScreenTouch = touchController;
        }
        
        Debug.Log("[YardMobileController] 全屏触控创建完成");
    }
    
    /// <summary>
    /// 设置摄像机跟随
    /// </summary>
    private void SetupCameraFollow()
    {
        if (yardCamera == null || playerInstance == null) return;
        
        // 添加摄像机控制器
        cameraController = yardCamera.GetComponent<YardCameraController>();
        if (cameraController == null)
        {
            cameraController = yardCamera.gameObject.AddComponent<YardCameraController>();
        }
        
        // 配置摄像机跟随
        cameraController.SetTarget(playerInstance.transform);
        cameraController.followSpeed = cameraFollowSpeed;
        cameraController.useSmoothDamping = true;
        cameraController.smoothTime = cameraSmoothTime;
        cameraController.lookAheadEnabled = true;
        cameraController.lookAheadDistance = 50f; // UI单位
        
        // 设置边界
        Bounds bounds = new Bounds(Vector3.zero, new Vector3(cameraBoundsSize.x, cameraBoundsSize.y, 0f));
        cameraController.SetBounds(bounds);
        
        Debug.Log("[YardMobileController] 摄像机跟随设置完成");
    }
    
    /// <summary>
    /// 设置装饰品交互
    /// </summary>
    private void SetupDecorInteractions()
    {
        // 查找现有的装饰品对象并添加交互组件
        GameObject[] allObjects = FindObjectsOfType<GameObject>();
        
        foreach (GameObject obj in allObjects)
        {
            if (IsDecorObject(obj))
            {
                AddInteractionToDecor(obj);
            }
        }
        
        Debug.Log("[YardMobileController] 装饰品交互设置完成");
    }
    
    /// <summary>
    /// 判断是否为装饰品对象
    /// </summary>
    private bool IsDecorObject(GameObject obj)
    {
        string objName = obj.name.ToLower();
        return objName.Contains("roof") || objName.Contains("wall") || 
               objName.Contains("well") || objName.Contains("altar") || 
               objName.Contains("gate") || objName.Contains("decor");
    }
    
    /// <summary>
    /// 为装饰品添加交互功能
    /// </summary>
    private void AddInteractionToDecor(GameObject decorObj)
    {
        // 检查是否已有交互组件
        if (decorObj.GetComponent<YardDecorInteractable>() != null)
        {
            return;
        }
        
        // 添加碰撞体
        Collider2D collider = decorObj.GetComponent<Collider2D>();
        if (collider == null)
        {
            collider = decorObj.AddComponent<BoxCollider2D>();
        }
        
        // 添加交互组件
        YardDecorInteractable interactable = decorObj.AddComponent<YardDecorInteractable>();
        interactable.interactionDistance = interactionDistance;
        interactable.blockMovement = true;
        interactable.enableHighlight = true;
        
        // 根据名称设置类型
        string objName = decorObj.name.ToLower();
        if (objName.Contains("roof"))
            interactable.SetDecorType(YardDecorType.Roof);
        else if (objName.Contains("wall"))
            interactable.SetDecorType(YardDecorType.Wall);
        else if (objName.Contains("well"))
            interactable.SetDecorType(YardDecorType.Well);
        else if (objName.Contains("altar"))
            interactable.SetDecorType(YardDecorType.Altar);
        else if (objName.Contains("gate"))
            interactable.SetDecorType(YardDecorType.Gate);
        else
            interactable.SetDecorType(YardDecorType.Wall);
    }
    
    /// <summary>
    /// 创建默认玩家精灵
    /// </summary>
    private Sprite CreateDefaultPlayerSprite()
    {
        Texture2D texture = new Texture2D(32, 32);
        Color[] colors = new Color[32 * 32];
        
        // 创建一个简单的圆形
        Vector2 center = new Vector2(16, 16);
        for (int x = 0; x < 32; x++)
        {
            for (int y = 0; y < 32; y++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                if (distance <= 14f)
                {
                    colors[y * 32 + x] = Color.white;
                }
                else
                {
                    colors[y * 32 + x] = Color.clear;
                }
            }
        }
        
        texture.SetPixels(colors);
        texture.Apply();
        
        return Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f));
    }
    
    /// <summary>
    /// 获取玩家位置
    /// </summary>
    public Vector3 GetPlayerPosition()
    {
        return playerInstance != null ? playerInstance.transform.position : Vector3.zero;
    }
    
    /// <summary>
    /// 设置玩家位置
    /// </summary>
    public void SetPlayerPosition(Vector3 position)
    {
        if (playerController != null)
        {
            playerController.SetPosition(position);
        }
    }
    
    /// <summary>
    /// 启用/禁用系统
    /// </summary>
    public void SetSystemEnabled(bool enabled)
    {
        if (touchController != null)
            touchController.gameObject.SetActive(enabled);
        
        if (playerController != null)
            playerController.SetControllerEnabled(enabled);
        
        if (cameraController != null)
            cameraController.enabled = enabled;
    }
    
    /// <summary>
    /// 设置移动灵敏度
    /// </summary>
    public void SetMovementSensitivity(float sensitivity)
    {
        movementSensitivity = sensitivity;
        if (touchController != null)
        {
            touchController.SetSensitivity(sensitivity);
        }
    }
    
    /// <summary>
    /// 设置触摸指示器显示
    /// </summary>
    public void SetTouchIndicatorEnabled(bool enabled)
    {
        showTouchIndicator = enabled;
        if (touchController != null)
        {
            touchController.SetTouchIndicatorEnabled(enabled);
        }
    }
    
    /// <summary>
    /// 检查系统是否已初始化
    /// </summary>
    public bool IsInitialized()
    {
        return isInitialized;
    }
}