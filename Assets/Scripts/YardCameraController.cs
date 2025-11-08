using UnityEngine;

public class YardCameraController : MonoBehaviour
{
    [Header("跟随设置")]
    public Transform target; // 跟随目标（玩家）
    public bool followX = true; // 是否跟随X轴
    public bool followY = true; // 是否跟随Y轴
    public float followSpeed = 5f; // 跟随速度
    public bool useSmoothDamping = true; // 是否使用平滑阻尼
    public float smoothTime = 0.3f; // 平滑时间
    
    [Header("偏移设置")]
    public Vector3 offset = new Vector3(0, 0, -10f); // 相对目标的偏移
    public bool lookAheadEnabled = true; // 是否启用前瞻
    public float lookAheadDistance = 2f; // 前瞻距离
    public float lookAheadSpeed = 2f; // 前瞻速度
    
    [Header("边界限制")]
    public bool useBounds = true; // 是否使用边界限制
    public Bounds cameraBounds = new Bounds(Vector3.zero, new Vector3(20f, 20f, 0f)); // 摄像机活动边界
    
    [Header("缩放设置")]
    public bool enableZoom = false; // 是否启用缩放
    public float minZoom = 3f; // 最小缩放
    public float maxZoom = 8f; // 最大缩放
    public float zoomSpeed = 2f; // 缩放速度
    public float defaultZoom = 5f; // 默认缩放
    
    [Header("震动设置")]
    public bool enableShake = true; // 是否启用震动
    public float shakeDuration = 0f; // 震动持续时间
    public float shakeIntensity = 0f; // 震动强度
    
    // 私有变量
    private Camera cam;
    private Vector3 velocity = Vector3.zero; // SmoothDamp用的速度变量
    private Vector3 lookAheadOffset = Vector3.zero; // 前瞻偏移
    private Vector3 shakeOffset = Vector3.zero; // 震动偏移
    private float shakeTimer = 0f; // 震动计时器
    private Vector3 lastTargetPosition; // 上一帧目标位置
    private YardPlayerController playerController; // 玩家控制器引用
    
    // 公共属性
    public Vector3 TargetPosition { get; private set; }
    public bool IsFollowing => target != null;
    
    private void Start()
    {
        // 获取摄像机组件
        cam = GetComponent<Camera>();
        if (cam == null)
        {
            Debug.LogError("[YardCameraController] 未找到Camera组件！");
            return;
        }
        
        // 如果没有指定目标，尝试找到玩家
        if (target == null)
        {
            var player = FindObjectOfType<YardPlayerController>();
            if (player != null)
            {
                target = player.transform;
                playerController = player;
            }
        }
        else
        {
            playerController = target.GetComponent<YardPlayerController>();
        }
        
        // 设置初始位置
        if (target != null)
        {
            lastTargetPosition = target.position;
            transform.position = target.position + offset;
        }
        
        // 设置默认缩放
        if (cam.orthographic && enableZoom)
        {
            cam.orthographicSize = defaultZoom;
        }
        
        Debug.Log("[YardCameraController] 摄像机跟随系统初始化完成");
    }
    
    private void LateUpdate()
    {
        if (target == null) return;
        
        // 更新前瞻偏移
        UpdateLookAhead();
        
        // 更新震动效果
        UpdateShake();
        
        // 计算目标位置
        CalculateTargetPosition();
        
        // 移动摄像机
        MoveCamera();
        
        // 处理缩放
        if (enableZoom)
        {
            HandleZoom();
        }
    }
    
    /// <summary>
    /// 更新前瞻偏移
    /// </summary>
    private void UpdateLookAhead()
    {
        if (!lookAheadEnabled || playerController == null) return;
        
        // 根据玩家移动方向计算前瞻
        Vector2 moveDirection = playerController.MoveDirection;
        Vector3 targetLookAhead = new Vector3(
            moveDirection.x * lookAheadDistance,
            moveDirection.y * lookAheadDistance,
            0f
        );
        
        // 平滑过渡到目标前瞻位置
        lookAheadOffset = Vector3.Lerp(lookAheadOffset, targetLookAhead, lookAheadSpeed * Time.deltaTime);
    }
    
    /// <summary>
    /// 更新震动效果
    /// </summary>
    private void UpdateShake()
    {
        if (!enableShake || shakeTimer <= 0f) 
        {
            shakeOffset = Vector3.zero;
            return;
        }
        
        // 减少震动时间
        shakeTimer -= Time.deltaTime;
        
        // 生成随机震动偏移
        shakeOffset = new Vector3(
            Random.Range(-1f, 1f) * shakeIntensity,
            Random.Range(-1f, 1f) * shakeIntensity,
            0f
        );
        
        // 震动强度随时间衰减
        float fadeRatio = shakeTimer / shakeDuration;
        shakeOffset *= fadeRatio;
    }
    
    /// <summary>
    /// 计算目标位置
    /// </summary>
    private void CalculateTargetPosition()
    {
        Vector3 basePosition = target.position + offset;
        
        // 添加前瞻偏移
        basePosition += lookAheadOffset;
        
        // 添加震动偏移
        basePosition += shakeOffset;
        
        // 应用轴向跟随设置
        Vector3 currentPos = transform.position;
        TargetPosition = new Vector3(
            followX ? basePosition.x : currentPos.x,
            followY ? basePosition.y : currentPos.y,
            basePosition.z
        );
        
        // 应用边界限制
        if (useBounds)
        {
            TargetPosition = new Vector3(
                Mathf.Clamp(TargetPosition.x, cameraBounds.min.x, cameraBounds.max.x),
                Mathf.Clamp(TargetPosition.y, cameraBounds.min.y, cameraBounds.max.y),
                TargetPosition.z
            );
        }
    }
    
    /// <summary>
    /// 移动摄像机
    /// </summary>
    private void MoveCamera()
    {
        if (useSmoothDamping)
        {
            // 使用平滑阻尼
            transform.position = Vector3.SmoothDamp(
                transform.position, 
                TargetPosition, 
                ref velocity, 
                smoothTime
            );
        }
        else
        {
            // 使用线性插值
            transform.position = Vector3.Lerp(
                transform.position, 
                TargetPosition, 
                followSpeed * Time.deltaTime
            );
        }
    }
    
    /// <summary>
    /// 处理缩放
    /// </summary>
    private void HandleZoom()
    {
        if (!cam.orthographic) return;
        
        // 可以在这里添加基于输入的缩放逻辑
        // 例如：双指缩放、滚轮缩放等
        
        // 限制缩放范围
        cam.orthographicSize = Mathf.Clamp(cam.orthographicSize, minZoom, maxZoom);
    }
    
    /// <summary>
    /// 设置跟随目标
    /// </summary>
    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        if (target != null)
        {
            playerController = target.GetComponent<YardPlayerController>();
            lastTargetPosition = target.position;
        }
    }
    
    /// <summary>
    /// 设置摄像机偏移
    /// </summary>
    public void SetOffset(Vector3 newOffset)
    {
        offset = newOffset;
    }
    
    /// <summary>
    /// 立即移动到目标位置（无动画）
    /// </summary>
    public void SnapToTarget()
    {
        if (target == null) return;
        
        CalculateTargetPosition();
        transform.position = TargetPosition;
        velocity = Vector3.zero;
    }
    
    /// <summary>
    /// 开始震动效果
    /// </summary>
    public void StartShake(float duration, float intensity)
    {
        if (!enableShake) return;
        
        shakeDuration = duration;
        shakeTimer = duration;
        shakeIntensity = intensity;
    }
    
    /// <summary>
    /// 停止震动效果
    /// </summary>
    public void StopShake()
    {
        shakeTimer = 0f;
        shakeOffset = Vector3.zero;
    }
    
    /// <summary>
    /// 设置缩放级别
    /// </summary>
    public void SetZoom(float zoom)
    {
        if (!enableZoom || !cam.orthographic) return;
        
        cam.orthographicSize = Mathf.Clamp(zoom, minZoom, maxZoom);
    }
    
    /// <summary>
    /// 设置边界
    /// </summary>
    public void SetBounds(Bounds bounds)
    {
        cameraBounds = bounds;
    }
    
    private void OnDrawGizmosSelected()
    {
        // 绘制摄像机边界
        if (useBounds)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(cameraBounds.center, cameraBounds.size);
        }
        
        // 绘制跟随线
        if (target != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position, target.position + offset);
        }
        
        // 绘制前瞻偏移
        if (lookAheadEnabled && lookAheadOffset.magnitude > 0.1f)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawRay(transform.position, lookAheadOffset);
        }
    }
}
