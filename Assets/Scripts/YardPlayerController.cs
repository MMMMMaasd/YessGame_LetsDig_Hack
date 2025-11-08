using UnityEngine;
using UnityEngine.UI;

public class YardPlayerController : MonoBehaviour
{
    [Header("移动设置")]
    public float moveSpeed = 5f; // 移动速度
    public float acceleration = 10f; // 加速度
    public float deceleration = 10f; // 减速度
    
    [Header("动画设置")]
    public Animator playerAnimator; // 玩家动画控制器
    public string walkAnimationName = "Walk"; // 走路动画名称
    public string idleAnimationName = "Idle"; // 待机动画名称
    public bool flipSpriteOnDirection = true; // 是否根据方向翻转精灵
    
    [Header("显示设置")]
    public bool useImageComponent = true; // 是否使用Image组件（UI）而不是SpriteRenderer
    
    [Header("输入设置")]
    public VirtualJoystick virtualJoystick; // 虚拟摇杆引用（旧版本兼容）
    public FullScreenTouchController fullScreenTouch; // 全屏触控控制器
    public bool useFullScreenTouch = true; // 是否使用全屏触控
    public bool useKeyboardInput = true; // 是否启用键盘输入（调试用）
    
    [Header("碰撞设置")]
    public LayerMask obstacleLayerMask = -1; // 障碍物图层
    public float collisionCheckDistance = 0.5f; // 碰撞检测距离
    
    // 私有变量
    private RectTransform rectTransform; // UI模式下使用
    private Rigidbody2D rb2D; // 物理模式下使用
    private Vector2 currentVelocity;
    private Vector2 inputVector;
    private bool isMoving = false;
    private SpriteRenderer spriteRenderer; // SpriteRenderer模式
    private Image imageComponent; // Image模式
    private bool facingRight = true;
    
    // 公共属性
    public Vector2 CurrentPosition => transform.position;
    public bool IsMoving => isMoving;
    public Vector2 MoveDirection => inputVector;
    
    private void Start()
    {
        // 获取组件
        rectTransform = GetComponent<RectTransform>();
        
        if (useImageComponent)
        {
            // UI模式：使用Image组件
            imageComponent = GetComponent<Image>();
            if (imageComponent == null)
            {
                Debug.LogWarning("[YardPlayerController] Image组件未找到，请添加Image组件");
            }
        }
        else
        {
            // 物理模式：使用SpriteRenderer和Rigidbody2D
            rb2D = GetComponent<Rigidbody2D>();
            if (rb2D == null)
            {
                rb2D = gameObject.AddComponent<Rigidbody2D>();
            }
            
            spriteRenderer = GetComponent<SpriteRenderer>();
            
            // 设置Rigidbody2D
            rb2D.gravityScale = 0f; // 2D顶视角不需要重力
            rb2D.freezeRotation = true; // 冻结旋转
            rb2D.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }
        
        // 如果使用全屏触控，尝试自动找到控制器
        if (useFullScreenTouch)
        {
            if (fullScreenTouch == null)
            {
                fullScreenTouch = FindObjectOfType<FullScreenTouchController>();
            }
        }
        else
        {
            // 如果没有指定虚拟摇杆，尝试自动找到
            if (virtualJoystick == null)
            {
                virtualJoystick = FindObjectOfType<VirtualJoystick>();
            }
        }
        
        // 如果没有指定动画控制器，尝试获取
        if (playerAnimator == null)
        {
            playerAnimator = GetComponent<Animator>();
        }
        
        Debug.Log("[YardPlayerController] 玩家控制器初始化完成");
    }
    
    private void Update()
    {
        // 获取输入
        GetInput();
        
        // 更新动画
        UpdateAnimation();
        
        // 更新精灵朝向
        UpdateSpriteDirection();
    }
    
    private void FixedUpdate()
    {
        // 移动处理
        HandleMovement();
    }
    
    /// <summary>
    /// 获取输入
    /// </summary>
    private void GetInput()
    {
        Vector2 newInputVector = Vector2.zero;
        
        // 全屏触控输入（优先）
        if (useFullScreenTouch && fullScreenTouch != null && fullScreenTouch.IsTouching)
        {
            newInputVector = fullScreenTouch.InputVector;
        }
        // 虚拟摇杆输入（备用）
        else if (virtualJoystick != null && virtualJoystick.IsPressed)
        {
            newInputVector = virtualJoystick.InputVector;
        }
        
        // 键盘输入（调试用）
        if (useKeyboardInput)
        {
            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");
            Vector2 keyboardInput = new Vector2(horizontal, vertical).normalized;
            
            // 如果有键盘输入，优先使用键盘
            if (keyboardInput.magnitude > 0.1f)
            {
                newInputVector = keyboardInput;
            }
        }
        
        inputVector = newInputVector;
        isMoving = inputVector.magnitude > 0.1f;
    }
    
    /// <summary>
    /// 处理移动
    /// </summary>
    private void HandleMovement()
    {
        if (isMoving)
        {
            // 检查碰撞
            Vector2 targetVelocity = inputVector * moveSpeed;
            if (!CheckCollision(targetVelocity * Time.fixedDeltaTime))
            {
                // 平滑加速
                currentVelocity = Vector2.MoveTowards(currentVelocity, targetVelocity, acceleration * Time.fixedDeltaTime);
            }
            else
            {
                // 碰撞时停止
                currentVelocity = Vector2.MoveTowards(currentVelocity, Vector2.zero, deceleration * Time.fixedDeltaTime);
            }
        }
        else
        {
            // 平滑减速
            currentVelocity = Vector2.MoveTowards(currentVelocity, Vector2.zero, deceleration * Time.fixedDeltaTime);
        }
        
        // 应用移动
        if (useImageComponent && rectTransform != null)
        {
            // UI模式：直接移动RectTransform
            Vector2 newPosition = (Vector2)rectTransform.anchoredPosition + currentVelocity * Time.fixedDeltaTime;
            rectTransform.anchoredPosition = newPosition;
        }
        else if (rb2D != null)
        {
            // 物理模式：使用Rigidbody2D
            rb2D.velocity = currentVelocity;
        }
        else
        {
            // 备用：直接移动Transform
            transform.Translate(currentVelocity * Time.fixedDeltaTime);
        }
    }
    
    /// <summary>
    /// 检查碰撞
    /// </summary>
    private bool CheckCollision(Vector2 moveVector)
    {
        // 使用射线检测前方是否有障碍物
        RaycastHit2D hit = Physics2D.Raycast(
            transform.position, 
            moveVector.normalized, 
            collisionCheckDistance, 
            obstacleLayerMask
        );
        
        if (hit.collider != null)
        {
            Debug.Log($"[YardPlayerController] 检测到碰撞: {hit.collider.name}");
            return true;
        }
        
        return false;
    }
    
    /// <summary>
    /// 更新动画
    /// </summary>
    private void UpdateAnimation()
    {
        if (playerAnimator == null) return;
        
        if (isMoving)
        {
            // 播放走路动画
            if (!string.IsNullOrEmpty(walkAnimationName))
            {
                playerAnimator.Play(walkAnimationName);
            }
            
            // 设置动画参数（如果有的话）
            playerAnimator.SetBool("IsWalking", true);
            playerAnimator.SetFloat("Speed", currentVelocity.magnitude);
        }
        else
        {
            // 播放待机动画
            if (!string.IsNullOrEmpty(idleAnimationName))
            {
                playerAnimator.Play(idleAnimationName);
            }
            
            // 设置动画参数
            playerAnimator.SetBool("IsWalking", false);
            playerAnimator.SetFloat("Speed", 0f);
        }
    }
    
    /// <summary>
    /// 更新精灵朝向
    /// </summary>
    private void UpdateSpriteDirection()
    {
        if (!flipSpriteOnDirection || !isMoving) return;
        
        // 根据移动方向翻转精灵
        if (inputVector.x > 0.1f && !facingRight)
        {
            facingRight = true;
            SetSpriteFlip(false);
        }
        else if (inputVector.x < -0.1f && facingRight)
        {
            facingRight = false;
            SetSpriteFlip(true);
        }
    }
    
    /// <summary>
    /// 设置精灵翻转
    /// </summary>
    private void SetSpriteFlip(bool flip)
    {
        if (useImageComponent && rectTransform != null)
        {
            // UI模式：通过缩放翻转
            Vector3 scale = rectTransform.localScale;
            scale.x = flip ? -Mathf.Abs(scale.x) : Mathf.Abs(scale.x);
            rectTransform.localScale = scale;
        }
        else if (spriteRenderer != null)
        {
            // 物理模式：使用SpriteRenderer的flipX
            spriteRenderer.flipX = flip;
        }
    }
    
    /// <summary>
    /// 设置玩家位置
    /// </summary>
    public void SetPosition(Vector3 newPosition)
    {
        if (useImageComponent && rectTransform != null)
        {
            // UI模式：设置RectTransform位置
            rectTransform.anchoredPosition = newPosition;
        }
        else
        {
            // 物理模式：设置Transform位置
            transform.position = newPosition;
            if (rb2D != null)
            {
                rb2D.position = newPosition;
            }
        }
    }
    
    /// <summary>
    /// 停止移动
    /// </summary>
    public void StopMovement()
    {
        inputVector = Vector2.zero;
        currentVelocity = Vector2.zero;
        if (rb2D != null)
        {
            rb2D.velocity = Vector2.zero;
        }
        isMoving = false;
    }
    
    /// <summary>
    /// 启用/禁用控制器
    /// </summary>
    public void SetControllerEnabled(bool enabled)
    {
        this.enabled = enabled;
        if (!enabled)
        {
            StopMovement();
        }
    }
    
    /// <summary>
    /// 设置移动速度
    /// </summary>
    public void SetMoveSpeed(float speed)
    {
        moveSpeed = speed;
    }
    
    private void OnDrawGizmosSelected()
    {
        // 绘制碰撞检测范围
        if (isMoving)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawRay(transform.position, inputVector.normalized * collisionCheckDistance);
        }
        
        // 绘制当前速度
        Gizmos.color = Color.blue;
        Gizmos.DrawRay(transform.position, currentVelocity * 0.5f);
    }
}
