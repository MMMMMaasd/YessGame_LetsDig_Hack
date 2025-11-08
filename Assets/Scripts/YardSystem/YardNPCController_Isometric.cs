using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace YardSystem
{
    /// <summary>
    /// Isometric视图NPC控制器
    /// NPC在院子中随机行走，避开建筑物
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class YardNPCController_Isometric : MonoBehaviour
    {
        [Header("移动设置")]
        [SerializeField] private float speed = 1.2f;  // 移动速度（世界单位/秒）⬇️ 降低速度
        [SerializeField] private float changeDirectionInterval = 4f;  // 改变方向的间隔（秒）⬆️ 增加稳定性
        [SerializeField] private float randomIntervalRange = 3f;  // 随机时间范围 ⬆️ 更长的随机间隔

        [Header("参观设置")]
        [SerializeField] private float visitDuration = 30f;  // 参观时长（秒）
        
        [Header("贡台拜祭设置")]
        [SerializeField] private float worshipDetectionRadius = 3f;  // 检测贡台的距离
        [SerializeField] private float worshipDuration = 8f;  // 拜祭持续时间（秒）⬆️ 增加到8秒
        [SerializeField] private float worshipCooldown = 15f;  // 拜祭冷却时间（防止频繁拜祭）
        [SerializeField] private float worshipProbability = 0.7f;  // 拜祭概率（0-1，0.7=70%概率）

        [Header("网格设置")]
        [SerializeField] private Grid grid;  // Isometric Grid
        [SerializeField] private Vector2Int minGridBounds = new Vector2Int(1, 1);  // 最小边界
        [SerializeField] private Vector2Int maxGridBounds = new Vector2Int(24, 20);  // 最大边界

        // 组件引用
        private Rigidbody2D rb;
        private Animator animator;
        private SpriteRenderer spriteRenderer;

        // 状态
        public enum NPCState
        {
            Walking,      // 正常行走
            Blocked,      // 被阻挡
            Worshipping,  // 拜祭贡台中
            Leaving       // 离开中
        }

        private NPCState currentState = NPCState.Walking;
        
        // 拜祭相关
        private bool hasWorshipped = false;  // 是否已经拜祭过
        private float worshipTimer = 0f;  // 拜祭计时器
        private float lastWorshipTime = -999f;  // 上次拜祭的时间
        private bool decidedToWorship = false;  // 是否决定拜祭（基于概率）

        // 移动相关
        private Vector2 moveDirection;
        private Vector2 previousDirection;
        private float changeDirectionTimer;
        private float nextChangeInterval;

        // 碰撞检测
        private bool isBlocked = false;
        private float blockedTimer = 0f;
        private float blockedDuration = 2.5f;  // 被阻挡时等待时间（观察建筑）
        private Vector2 blockedPushDirection;  // 被推离的方向
        private const float pushBackTime = 0.3f;  // 后退时间
        private const float observeTimeMin = 5f;  // 最短观察时间 ⬆️ 增加到5秒
        private const float observeTimeMax = 10f;  // 最长观察时间 ⬆️ 增加到10秒

        // 卡住检测
        private Vector3 lastPosition;
        private float stuckTimer = 0f;
        private const float stuckCheckInterval = 2f;  // 每2秒检查一次
        private const float stuckThreshold = 0.5f;  // 移动距离小于0.5认为卡住
        private int consecutiveStuckCount = 0;
        private const int maxStuckCount = 3;  // 连续卡住3次强制处理

        // 参观计时
        private float visitTimer = 0f;
        private bool isLeaving = false;
        private Vector3 spawnPoint;  // 记录进入点，用于离开

        // Y轴排序
        private const int baseSortingOrder = 1000;

        // Pathway智能导航（不穿墙，智能检测是否被完全封闭）
        private int pathwayBlockedAttempts = 0;  // 在pathway上连续碰撞尝试次数
        private const int maxPathwayBlockedAttempts = 5;  // 连续5次尝试后，判定pathway被完全封闭

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            animator = GetComponent<Animator>();
            spriteRenderer = GetComponent<SpriteRenderer>();

            // 🎯 Rigidbody2D设置（Isometric不需要重力）
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            // 🎯 找到Grid
            if (grid == null)
            {
                grid = FindObjectOfType<Grid>();
            }

            // 🎯 设置Sprite排序
            spriteRenderer.sortingLayerName = "Default";
        }

        private void Start()
        {
            spawnPoint = transform.position;
            lastPosition = transform.position;  // 初始化上次位置
            ChooseRandomDirection();
            nextChangeInterval = changeDirectionInterval + Random.Range(-randomIntervalRange, randomIntervalRange);
            
            // 🎯 随机决定是否拜祭贡台
            decidedToWorship = Random.value < worshipProbability;

            Debug.Log($"[NPCController] 🚶 NPC生成: 位置={transform.position}, 参观时长={visitDuration}秒, 会拜祭={decidedToWorship}");
        }

        private void Update()
        {
            // 🎯 更新Y轴排序（Isometric关键）
            UpdateSorting();

            // 🎯 卡住检测
            CheckStuck();

            // 🎯 参观计时
            visitTimer += Time.deltaTime;
            if (visitTimer >= visitDuration && !isLeaving)
            {
                StartLeaving();
            }

            // 🎯 检测是否靠近贡台（只在Walking状态且未拜祭过时检测）
            if (currentState == NPCState.Walking && decidedToWorship && !hasWorshipped)
            {
                CheckShowcaseProximity();
            }

            // 🎯 状态机
            switch (currentState)
            {
                case NPCState.Walking:
                    UpdateWalking();
                    break;
                case NPCState.Blocked:
                    UpdateBlocked();
                    break;
                case NPCState.Worshipping:
                    UpdateWorshipping();
                    break;
                case NPCState.Leaving:
                    UpdateLeaving();
                    break;
            }

            // 🎯 更新动画
            UpdateAnimation();
        }

        private void FixedUpdate()
        {
            // 🎯 Blocked和Worshipping状态的移动由各自的Update函数控制
            if (currentState == NPCState.Blocked || currentState == NPCState.Worshipping)
            {
                return;  // 这些状态会自己控制velocity
            }
            
            if (currentState == NPCState.Walking || currentState == NPCState.Leaving)
            {
                // 🎯 Isometric移动：直接使用世界坐标移动
                rb.velocity = moveDirection.normalized * speed;
            }
            else
            {
                rb.velocity = Vector2.zero;
            }
        }


        /// <summary>
        /// 正常行走状态
        /// </summary>
        private void UpdateWalking()
        {
            changeDirectionTimer += Time.deltaTime;

            if (changeDirectionTimer >= nextChangeInterval)
            {
                ChooseRandomDirection();
                changeDirectionTimer = 0f;
                nextChangeInterval = changeDirectionInterval + Random.Range(-randomIntervalRange, randomIntervalRange);
            }

            // 🎯 检查是否超出边界
            CheckBounds();
        }

        /// <summary>
        /// 被阻挡状态（访客观察建筑）
        /// </summary>
        private void UpdateBlocked()
        {
            blockedTimer += Time.deltaTime;

            // 🎯 阶段1：轻微后退（0.3秒）
            if (blockedTimer < pushBackTime)
            {
                // 🎯 根据推离时间决定推离力度
                float pushForce;
                if (blockedDuration <= 0.25f)
                {
                    // 极短时间推离（0.2-0.25秒），用于pathway两侧碰撞
                    pushForce = 1.5f;  // 中等推离力
                }
                else if (blockedDuration <= pushBackTime)
                {
                    // 短时间推离（~0.3秒）
                    pushForce = 2.0f;
                }
                else
                {
                    // 正常观察建筑
                    pushForce = 0.3f;
                }
                
                rb.velocity = blockedPushDirection * speed * pushForce;
            }
            // 🎯 阶段2：停下观察（1.5-3.5秒）
            else
            {
                rb.velocity = Vector2.zero;  // 完全停止，观察建筑
                
                // 🎯 只在刚开始观察时打印一次日志（只有观察时间 > 0 才打印）
                if (blockedTimer >= pushBackTime && blockedTimer < pushBackTime + 0.1f && blockedDuration > pushBackTime + 0.1f)
                {
                    Debug.Log($"[NPCController] 👀 NPC停下观察建筑，停留{blockedDuration - pushBackTime:F1}秒");
                }
            }

            // 🎯 观察完毕，继续行走
            if (blockedTimer >= blockedDuration)
            {
                // 🎯 选择新方向（避开之前的方向）
                ChooseRandomDirection(avoidPrevious: true);
                currentState = NPCState.Walking;
                blockedTimer = 0f;
                isBlocked = false;

                // Debug.Log($"[NPCController] ✅ 推离/观察完毕，继续行走，新方向={moveDirection}");
            }
        }

        /// <summary>
        /// 离开状态
        /// </summary>
        private void UpdateLeaving()
        {
            // 🎯 智能离开：优先使用pathway
            if (IsOnPathway())
            {
                // 在pathway上，沿着pathway走向spawn点
                moveDirection = TryGetPathwayDirectionToExit();
            }
            else
            {
                // 不在pathway上，检查是否应该走向pathway入口
                Vector2 pathwayEntryDirection = TryGetDirectionToPathwayEntry();
                if (pathwayEntryDirection != Vector2.zero)
                {
                    // 走向pathway入口
                    moveDirection = pathwayEntryDirection;
                }
                else
                {
                    // 直接朝spawn点移动
                    Vector2 directionToSpawn = ((Vector2)spawnPoint - (Vector2)transform.position).normalized;
                    moveDirection = directionToSpawn;
                }
            }

            // 🎯 到达spawn点，销毁NPC
            float distanceToSpawn = Vector2.Distance(transform.position, spawnPoint);
            if (distanceToSpawn < 0.5f)
            {
                // Debug.Log($"[NPCController] 👋 NPC离开: 参观了{visitTimer:F1}秒");
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// 获取朝向pathway入口的方向（智能寻路）
        /// </summary>
        private Vector2 TryGetDirectionToPathwayEntry()
        {
            if (YardNPCPathway.Instance == null || grid == null)
            {
                return Vector2.zero;
            }

            // 获取pathway的spawn点（入口/出口）
            Vector3 pathwayEntry = YardNPCPathway.Instance.GetSpawnWorldPosition(grid);
            Vector3 toEntry = pathwayEntry - transform.position;

            // 如果距离很近了，就不需要特意走向它
            if (toEntry.magnitude < 2f)
            {
                return Vector2.zero;
            }

            // 返回朝向pathway入口的方向
            return toEntry.normalized;
        }

        /// <summary>
        /// 获取离开时的pathway方向（朝向spawn点）
        /// </summary>
        private Vector2 TryGetPathwayDirectionToExit()
        {
            if (YardNPCPathway.Instance == null || grid == null)
            {
                Vector2 directionToSpawn = ((Vector2)spawnPoint - (Vector2)transform.position).normalized;
                return directionToSpawn;
            }

            // 🎯 获取当前所在格子
            Vector3Int currentGridPos = grid.WorldToCell(transform.position);
            Vector2Int currentCell = new Vector2Int(currentGridPos.x, currentGridPos.y);

            // 🎯 L形路径的转角点（pathway从 (1,1) -> (8,1) -> (8,8)）
            int cornerX = 8;  // 转角点X坐标

            // 🎯 判断当前在L形的哪个部分（离开时反向）
            if (currentCell.x >= cornerX)
            {
                // 🎯 在垂直段或转角点：isometric向下（屏幕上看是右下）
                return new Vector2(1, -0.5f).normalized;  // Isometric右下
            }
            else
            {
                // 🎯 在水平段：isometric向左（屏幕上看是左下）
                return new Vector2(-1, -0.5f).normalized;  // Isometric左下
            }
        }

        /// <summary>
        /// 选择随机方向（Isometric的4个方向）
        /// </summary>
        private void ChooseRandomDirection(bool avoidPrevious = false)
        {
            // 🎯 智能寻路：优先检查是否在pathway上
            Vector2 pathwayDirection = TryGetPathwayDirection();
            if (pathwayDirection != Vector2.zero)
            {
                // 🎯 在pathway上，直接沿着pathway走向showcase
                previousDirection = moveDirection;
                moveDirection = pathwayDirection;
                
                // 🎯 成功沿pathway前进，重置阻挡计数
                if (pathwayBlockedAttempts > 0)
                {
                    Debug.Log($"[NPCController] ✅ 通道畅通，重置阻挡计数: {pathwayBlockedAttempts} -> 0");
                    pathwayBlockedAttempts = 0;
                }
                
                // 🎯 减少日志频率
                if (Time.frameCount % 60 == 0)  // 每60帧打印一次
                {
                    Vector3Int currentGridPos = grid.WorldToCell(transform.position);
                    Vector2Int currentCell = new Vector2Int(currentGridPos.x, currentGridPos.y);
                    Debug.Log($"[NPCController] 🛤️ 沿着通道前进: {moveDirection}, 当前位置: ({currentCell.x}, {currentCell.y})");
                }
                return;
            }

            // 🎯 不在pathway上，使用随机方向（原有逻辑）
            Vector2[] directions = new Vector2[]
            {
                new Vector2(1, 0.5f),   // 右上
                new Vector2(-1, -0.5f), // 左下
                new Vector2(1, -0.5f),  // 右下
                new Vector2(-1, 0.5f)   // 左上
            };

            Vector2 newDirection;
            int attempts = 0;
            do
            {
                newDirection = directions[Random.Range(0, directions.Length)];
                attempts++;
            }
            while (avoidPrevious && Vector2.Dot(newDirection, previousDirection) > 0.5f && attempts < 10);

            previousDirection = moveDirection;
            moveDirection = newDirection;

            // 🎯 减少日志频率
            if (Time.frameCount % 120 == 0 || avoidPrevious)
            {
                Debug.Log($"[NPCController] 🎲 选择新方向: {moveDirection}");
            }
        }

        /// <summary>
        /// 尝试获取pathway方向（智能寻路）
        /// </summary>
        private Vector2 TryGetPathwayDirection()
        {
            // 🎯 检查YardNPCPathway是否存在
            if (YardNPCPathway.Instance == null || grid == null)
            {
                return Vector2.zero;
            }

            // 🎯 获取当前所在格子
            Vector3Int currentGridPos = grid.WorldToCell(transform.position);
            Vector2Int currentCell = new Vector2Int(currentGridPos.x, currentGridPos.y);

            // 🎯 检查是否在pathway上
            if (!YardNPCPathway.Instance.IsInPathway(currentCell))
            {
                return Vector2.zero;  // 不在pathway上
            }

            // 🎯 L形路径的转角点（pathway从 (1,1) -> (8,1) -> (8,8)）
            int cornerX = 8;  // 转角点X坐标
            int cornerY = 2;  // 转角区域Y坐标（Y=1或2都算转角区域）
            
            // 🎯 判断当前在L形的哪个部分
            if (currentCell.x < cornerX - 1)
            {
                // 🎯 明确在水平段：isometric向右（屏幕上看是右上）
                return new Vector2(1, 0.5f).normalized;  // Isometric右上
            }
            else if (currentCell.x >= cornerX && currentCell.y >= cornerY)
            {
                // 🎯 明确在垂直段：isometric向上（屏幕上看是左上）
                return new Vector2(-1, 0.5f).normalized;  // Isometric左上
            }
            else
            {
                // 🎯 在转角区域（x=7或8，y=1或2）：根据位置智能判断
                // 如果更接近水平段，继续向右；如果已经在转角，向上
                if (currentCell.y <= 1)
                {
                    return new Vector2(1, 0.5f).normalized;  // Isometric右上
                }
                else
                {
                    return new Vector2(-1, 0.5f).normalized;  // Isometric左上
                }
            }
        }

        /// <summary>
        /// 检查是否卡住
        /// </summary>
        private void CheckStuck()
        {
            // 🎯 观察状态时不检查卡住（NPC本应静止）
            if (currentState == NPCState.Blocked)
            {
                return;
            }
            
            stuckTimer += Time.deltaTime;

            if (stuckTimer >= stuckCheckInterval)
            {
                // 🎯 检查移动距离
                float distanceMoved = Vector3.Distance(transform.position, lastPosition);
                
                if (distanceMoved < stuckThreshold)
                {
                    // 🎯 移动太少，认为卡住
                    consecutiveStuckCount++;
                    
                    Debug.LogWarning($"[NPCController] ⚠️ NPC可能卡住! 移动距离:{distanceMoved:F2}, 连续次数:{consecutiveStuckCount}");
                    
                    if (consecutiveStuckCount >= maxStuckCount)
                    {
                        // 🎯 连续卡住多次，强制处理
                        HandleStuck();
                        consecutiveStuckCount = 0;
                    }
                    else
                    {
                        // 🎯 强制改变方向
                        ChooseRandomDirection(avoidPrevious: true);
                    }
                }
                else
                {
                    // 🎯 移动正常，重置计数
                    consecutiveStuckCount = 0;
                }
                
                lastPosition = transform.position;
                stuckTimer = 0f;
            }
        }

        /// <summary>
        /// 处理严重卡住的情况
        /// </summary>
        private void HandleStuck()
        {
            Debug.LogWarning($"[NPCController] 🆘 NPC严重卡住! 强制传送到安全位置");
            
            if (grid == null) return;

            // 🎯 计算院子中心
            Vector3Int centerGrid = new Vector3Int(
                (minGridBounds.x + maxGridBounds.x) / 2,
                (minGridBounds.y + maxGridBounds.y) / 2,
                0
            );
            
            // 🎯 传送到中心附近的随机位置
            Vector3Int randomOffset = new Vector3Int(
                Random.Range(-3, 4),
                Random.Range(-3, 4),
                0
            );
            
            Vector3Int targetGrid = centerGrid + randomOffset;
            Vector3 targetWorld = grid.GetCellCenterWorld(targetGrid);
            targetWorld.z = 0;
            
            transform.position = targetWorld;
            
            // 🎯 选择新方向
            ChooseRandomDirection(avoidPrevious: false);
            
            // 🎯 重置状态
            currentState = NPCState.Walking;
            isBlocked = false;
            
            Debug.Log($"[NPCController] 📍 传送到Grid({targetGrid.x},{targetGrid.y}), World{targetWorld}");
        }

        /// <summary>
        /// 检查边界，防止NPC走出院子
        /// </summary>
        private void CheckBounds()
        {
            if (grid == null) return;

            Vector3Int currentGridPos = grid.WorldToCell(transform.position);

            // 🎯 检查是否超出边界
            bool outOfBounds = currentGridPos.x < minGridBounds.x || currentGridPos.x > maxGridBounds.x ||
                               currentGridPos.y < minGridBounds.y || currentGridPos.y > maxGridBounds.y;

            if (outOfBounds)
            {
                // 🎯 不只是反转，而是选择一个远离边界的新方向
                Vector2 centerDirection = Vector2.zero;
                
                // 计算院子中心
                Vector2 centerGrid = new Vector2(
                    (minGridBounds.x + maxGridBounds.x) / 2f,
                    (minGridBounds.y + maxGridBounds.y) / 2f
                );
                
                // 计算朝向中心的方向
                Vector2 currentGrid2D = new Vector2(currentGridPos.x, currentGridPos.y);
                centerDirection = (centerGrid - currentGrid2D).normalized;
                
                // 转换为Isometric方向（选择最接近的4个方向之一）
                Vector2[] directions = new Vector2[]
                {
                    new Vector2(1, 0.5f),   // 右上
                    new Vector2(-1, -0.5f), // 左下
                    new Vector2(1, -0.5f),  // 右下
                    new Vector2(-1, 0.5f)   // 左上
                };
                
                // 找到最接近中心方向的Isometric方向
                float maxDot = -999f;
                Vector2 bestDirection = directions[0];
                foreach (var dir in directions)
                {
                    float dot = Vector2.Dot(dir.normalized, centerDirection);
                    if (dot > maxDot)
                    {
                        maxDot = dot;
                        bestDirection = dir;
                    }
                }
                
                moveDirection = bestDirection;
                
                // 🎯 减少日志频率，只在第一次超出边界时打印
                if (Time.frameCount % 60 == 0)
                {
                    // Debug.Log($"[NPCController] 🚧 超出边界! Grid({currentGridPos.x},{currentGridPos.y}), 朝中心({centerGrid.x:F0},{centerGrid.y:F0})移动");
                }
            }
        }

        /// <summary>
        /// 更新Y轴排序（Isometric深度）
        /// </summary>
        private void UpdateSorting()
        {
            // 🎯 Y越小，sortingOrder越大，显示在前面
            spriteRenderer.sortingOrder = baseSortingOrder - Mathf.RoundToInt(transform.position.y * 100);
        }

        /// <summary>
        /// 更新动画（8个布尔参数）
        /// </summary>
        private void UpdateAnimation()
        {
            if (animator == null) return;

            float moveX = moveDirection.x;
            float moveY = moveDirection.y;
            
            // 🎯 判断是否在移动（Walking或Leaving状态）
            bool isMoving = (currentState == NPCState.Walking || currentState == NPCState.Leaving) 
                            && moveDirection.magnitude > 0.1f;

            if (isMoving)
            {
                // 🎯 移动中：设置 lefting/righting/uping/downing
                SetMovingAnimation(moveX, moveY);
            }
            else
            {
                // 🎯 静止：设置 left/right/up/down（保持面向）
                // 包括 Blocked 和 Worshipping 状态
                SetIdleAnimation(moveX, moveY);
            }
        }

        /// <summary>
        /// 设置移动动画（lefting, righting, uping, downing）
        /// </summary>
        private void SetMovingAnimation(float moveX, float moveY)
        {
            // 🎯 清除所有静止动画
            animator.SetBool("left", false);
            animator.SetBool("right", false);
            animator.SetBool("up", false);
            animator.SetBool("down", false);

            // 🎯 清除所有移动动画
            animator.SetBool("lefting", false);
            animator.SetBool("righting", false);
            animator.SetBool("uping", false);
            animator.SetBool("downing", false);

            // 🎯 Isometric方向 → 4方向映射（根据符号判断）
            // Isometric的4个方向：
            // (1, 0.5) 右上 → 视觉上向上 → uping
            // (-1, -0.5) 左下 → 视觉上向下 → downing
            // (1, -0.5) 右下 → 视觉上向右 → righting
            // (-1, 0.5) 左上 → 视觉上向左 → lefting
            
            if (moveX > 0 && moveY > 0)
            {
                // 右上 → 向上
                animator.SetBool("uping", true);
            }
            else if (moveX < 0 && moveY < 0)
            {
                // 左下 → 向下
                animator.SetBool("downing", true);
            }
            else if (moveX > 0 && moveY < 0)
            {
                // 右下 → 向右
                animator.SetBool("righting", true);
            }
            else if (moveX < 0 && moveY > 0)
            {
                // 左上 → 向左
                animator.SetBool("lefting", true);
            }
            else
            {
                // 兜底：根据绝对值大小判断
                if (Mathf.Abs(moveX) > Mathf.Abs(moveY))
                {
                    animator.SetBool(moveX > 0 ? "righting" : "lefting", true);
                }
                else
                {
                    animator.SetBool(moveY > 0 ? "uping" : "downing", true);
                }
            }
        }

        /// <summary>
        /// 设置静止动画（left, right, up, down）
        /// </summary>
        private void SetIdleAnimation(float moveX, float moveY)
        {
            // 🎯 清除所有移动动画
            animator.SetBool("lefting", false);
            animator.SetBool("righting", false);
            animator.SetBool("uping", false);
            animator.SetBool("downing", false);

            // 🎯 清除所有静止动画
            animator.SetBool("left", false);
            animator.SetBool("right", false);
            animator.SetBool("up", false);
            animator.SetBool("down", false);

            // 🎯 如果moveDirection为0（初始状态），默认面向下
            if (moveX == 0 && moveY == 0)
            {
                animator.SetBool("down", true);
                return;
            }

            // 🎯 根据最后的移动方向设置面向（与SetMovingAnimation一致）
            if (moveX > 0 && moveY > 0)
            {
                // 右上 → 面向上
                animator.SetBool("up", true);
            }
            else if (moveX < 0 && moveY < 0)
            {
                // 左下 → 面向下
                animator.SetBool("down", true);
            }
            else if (moveX > 0 && moveY < 0)
            {
                // 右下 → 面向右
                animator.SetBool("right", true);
            }
            else if (moveX < 0 && moveY > 0)
            {
                // 左上 → 面向左
                animator.SetBool("left", true);
            }
            else
            {
                // 兜底：根据绝对值大小判断
                if (Mathf.Abs(moveX) > Mathf.Abs(moveY))
                {
                    animator.SetBool(moveX > 0 ? "right" : "left", true);
                }
                else
                {
                    animator.SetBool(moveY > 0 ? "up" : "down", true);
                }
            }
        }

        /// <summary>
        /// 开始离开
        /// </summary>
        private void StartLeaving()
        {
            isLeaving = true;
            currentState = NPCState.Leaving;
            Debug.Log($"[NPCController] 🚪 NPC开始离开，返回spawn点: {spawnPoint}");
        }

        /// <summary>
        /// 碰撞检测（智能处理pathway上的碰撞）
        /// </summary>
        private void OnCollisionEnter2D(Collision2D collision)
        {
            // 🎯 碰到建筑物或其他障碍
            if (collision.gameObject.CompareTag("Building") || collision.gameObject.layer == LayerMask.NameToLayer("Building"))
            {
                if (currentState == NPCState.Walking)
                {
                    // 🎯 智能碰撞处理：检查是否在pathway上
                    if (IsOnPathway())
                    {
                        // 🎯 关键：检查碰撞的建筑是否在pathway内部
                        bool buildingInPathway = IsBuildingInPathway(collision.gameObject);
                        
                        if (buildingInPathway)
                        {
                            // 🎯 建筑在pathway内部，说明pathway被封闭了
                            pathwayBlockedAttempts++;
                            Debug.Log($"[NPCController] ⚠️ 通道内部被建筑阻挡: {collision.gameObject.name}，尝试次数: {pathwayBlockedAttempts}/{maxPathwayBlockedAttempts}");
                            
                            if (pathwayBlockedAttempts >= maxPathwayBlockedAttempts)
                            {
                                // 🎯 pathway被完全封闭，直接瞬移到showcase中心
                                TeleportToShowcaseCenter();
                                pathwayBlockedAttempts = 0;  // 重置计数
                                return;
                            }
                            else
                            {
                                // 🎯 在pathway上，即使内部有建筑，也只做短暂推离，不观察
                                currentState = NPCState.Blocked;
                                isBlocked = true;
                                blockedTimer = 0f;
                                blockedDuration = 0.2f;  // 只推离0.2秒，不观察
                                
                                // 计算推离方向
                                if (collision.contactCount > 0)
                                {
                                    blockedPushDirection = collision.contacts[0].normal;
                                }
                                else
                                {
                                    blockedPushDirection = -moveDirection.normalized;
                                }
                                
                                Debug.Log($"[NPCController] 🔄 在通道上碰到内部建筑，短暂推离后尝试绕行");
                                return;
                            }
                        }
                        else
                        {
                            // 🎯 建筑在pathway两侧，短暂推离即可，保持流畅
                            Debug.Log($"[NPCController] 🔄 碰到通道两侧的建筑: {collision.gameObject.name}，轻微推离");
                            
                            // 🎯 进入短暂的Blocked状态，快速推离（0.2秒）
                            currentState = NPCState.Blocked;
                            isBlocked = true;
                            blockedTimer = 0f;
                            blockedDuration = 0.2f;  // 很短的推离时间
                            
                            // 🎯 计算推离方向
                            if (collision.contactCount > 0)
                            {
                                blockedPushDirection = collision.contacts[0].normal;
                            }
                            else
                            {
                                blockedPushDirection = -moveDirection.normalized;
                            }
                            
                            return;
                        }
                    }
                    
                    // 🎯 不在pathway上，正常处理碰撞（观察建筑）
                    currentState = NPCState.Blocked;
                    isBlocked = true;
                    blockedTimer = 0f;

                    // 🎯 随机观察时间（每次碰撞都不一样）
                    blockedDuration = Random.Range(observeTimeMin, observeTimeMax) + pushBackTime;

                    // 🎯 计算推离方向（与当前移动方向相反）
                    blockedPushDirection = -moveDirection.normalized;
                    
                    // 🎯 如果有碰撞接触点，使用接触法线
                    if (collision.contactCount > 0)
                    {
                        Vector2 contactNormal = collision.contacts[0].normal;
                        blockedPushDirection = contactNormal;  // 使用碰撞法线作为推离方向
                    }

                    Debug.Log($"[NPCController] 🛑 NPC碰到建筑: {collision.gameObject.name}, 将观察{blockedDuration - pushBackTime:F1}秒");
                }
                else if (currentState == NPCState.Leaving)
                {
                    // 🎯 离开状态下的碰撞处理
                    if (IsOnPathway())
                    {
                        bool buildingInPathway = IsBuildingInPathway(collision.gameObject);
                        
                        if (!buildingInPathway)
                        {
                            // 🎯 碰到两侧建筑，调整方向继续沿pathway离开
                            Debug.Log($"[NPCController] 🚪 离开时碰到两侧建筑: {collision.gameObject.name}，调整方向");
                            
                            // 稍微推离碰撞点
                            if (collision.contactCount > 0)
                            {
                                Vector2 pushAway = collision.contacts[0].normal * 0.3f;
                                transform.position = (Vector2)transform.position + pushAway;
                            }
                            
                            // 强制使用pathway离开方向
                            Vector2 exitDirection = TryGetPathwayDirectionToExit();
                            if (exitDirection != Vector2.zero)
                            {
                                moveDirection = exitDirection;
                            }
                        }
                        else
                        {
                            // 🎯 pathway内部有建筑，尝试绕行或瞬移
                            pathwayBlockedAttempts++;
                            if (pathwayBlockedAttempts >= maxPathwayBlockedAttempts)
                            {
                                // 直接瞬移到spawn点
                                transform.position = spawnPoint;
                                Debug.Log($"[NPCController] 🚀 离开时pathway被封闭，瞬移到spawn点");
                                pathwayBlockedAttempts = 0;
                            }
                        }
                    }
                }
                else
                {
                    // 🎯 其他状态（Blocked等），重置计数
                    if (IsOnPathway() && pathwayBlockedAttempts > 0)
                    {
                        pathwayBlockedAttempts = 0;
                    }
                }
            }
        }

        /// <summary>
        /// 检查NPC是否在pathway上
        /// </summary>
        private bool IsOnPathway()
        {
            if (YardNPCPathway.Instance == null || grid == null)
            {
                return false;
            }

            Vector3Int currentGridPos = grid.WorldToCell(transform.position);
            Vector2Int currentCell = new Vector2Int(currentGridPos.x, currentGridPos.y);
            
            return YardNPCPathway.Instance.IsInPathway(currentCell);
        }

        /// <summary>
        /// 检查建筑是否在pathway内部（而不是两侧）
        /// </summary>
        private bool IsBuildingInPathway(GameObject building)
        {
            if (YardNPCPathway.Instance == null || grid == null || building == null)
            {
                return false;  // 无法判断，假定不在pathway内部
            }

            // 🎯 获取建筑的Grid坐标
            Vector3Int buildingGridPos = grid.WorldToCell(building.transform.position);
            Vector2Int buildingCell = new Vector2Int(buildingGridPos.x, buildingGridPos.y);

            // 🎯 检查建筑是否在pathway内部
            bool inPathway = YardNPCPathway.Instance.IsInPathway(buildingCell);

            if (inPathway)
            {
                Debug.Log($"[NPCController] 🚧 建筑 {building.name} 在pathway内部: {buildingCell}");
            }
            else
            {
                Debug.Log($"[NPCController] 🏮 建筑 {building.name} 在pathway外部（两侧）: {buildingCell}");
            }

            return inPathway;
        }

        /// <summary>
        /// 瞬移到Showcase中心（当pathway被完全封闭时）
        /// </summary>
        private void TeleportToShowcaseCenter()
        {
            if (grid == null)
            {
                Debug.LogWarning("[NPCController] ⚠️ 无法瞬移：Grid未找到");
                return;
            }

            // 🎯 Showcase中心坐标（9x9 showcase的中心）
            Vector2Int showcaseCenter = new Vector2Int(12, 12);
            Vector3 centerWorldPos = grid.GetCellCenterWorld(new Vector3Int(showcaseCenter.x, showcaseCenter.y, 0));

            // 🎯 在中心附近随机偏移一点，避免多个NPC重叠
            Vector3 randomOffset = new Vector3(
                Random.Range(-0.5f, 0.5f),
                Random.Range(-0.25f, 0.25f),
                0f
            );

            transform.position = centerWorldPos + randomOffset;
            
            // 🎯 重置状态
            currentState = NPCState.Walking;
            ChooseRandomDirection(avoidPrevious: false);

            Debug.Log($"[NPCController] 🚀 通道被完全封闭，瞬移到展台中心: {transform.position}");
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            // 🎯 持续碰撞检测（保留用于未来扩展）
        }

        /// <summary>
        /// 手动设置参观时长
        /// </summary>
        public void SetVisitDuration(float duration)
        {
            visitDuration = duration;
        }

        /// <summary>
        /// 手动设置Grid边界
        /// </summary>
        public void SetGridBounds(Vector2Int min, Vector2Int max)
        {
            minGridBounds = min;
            maxGridBounds = max;
        }

        /// <summary>
        /// 检测是否靠近贡台（YardShowcaseCenter）
        /// </summary>
        private void CheckShowcaseProximity()
        {
            // 🎯 检查冷却时间
            if (Time.time - lastWorshipTime < worshipCooldown)
            {
                return;
            }

            // 🎯 查找贡台
            if (YardShowcaseCenter.Instance == null)
            {
                return;
            }

            // 🎯 计算距离
            Vector3 showcasePos = YardShowcaseCenter.Instance.transform.position;
            float distance = Vector2.Distance(transform.position, showcasePos);

            // 🎯 如果靠近贡台，开始拜祭
            if (distance <= worshipDetectionRadius)
            {
                StartWorshipping(showcasePos);
            }
        }

        /// <summary>
        /// 开始拜祭贡台
        /// </summary>
        private void StartWorshipping(Vector3 showcasePos)
        {
            currentState = NPCState.Worshipping;
            hasWorshipped = true;
            worshipTimer = 0f;
            lastWorshipTime = Time.time;
            rb.velocity = Vector2.zero;

            // 🎯 面向贡台
            Vector2 directionToShowcase = (showcasePos - transform.position).normalized;
            moveDirection = directionToShowcase;

            Debug.Log($"[NPCController] 🙏 NPC开始拜祭贡台，持续{worshipDuration}秒");
        }

        /// <summary>
        /// 拜祭贡台状态
        /// </summary>
        private void UpdateWorshipping()
        {
            worshipTimer += Time.deltaTime;

            // 🎯 保持停止
            rb.velocity = Vector2.zero;

            // 🎯 拜祭完毕，继续行走
            if (worshipTimer >= worshipDuration)
            {
                currentState = NPCState.Walking;
                ChooseRandomDirection();  // 选择新方向继续游览
                Debug.Log($"[NPCController] ✅ 拜祭完毕，继续游览");
            }
        }

        private void OnDrawGizmos()
        {
            // 🎯 Debug：绘制当前方向
            if (Application.isPlaying)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawLine(transform.position, transform.position + (Vector3)(moveDirection.normalized * 0.5f));
                
                // 🎯 Debug：绘制拜祭检测范围
                if (decidedToWorship && !hasWorshipped && YardShowcaseCenter.Instance != null)
                {
                    Gizmos.color = Color.cyan;
                    Gizmos.DrawWireSphere(YardShowcaseCenter.Instance.transform.position, worshipDetectionRadius);
                }
            }
        }

        // ========================================
        // 🎯 状态保存和恢复（用于场景切换）
        // ========================================

        /// <summary>
        /// 获取当前移动方向
        /// </summary>
        public Vector2 GetMoveDirection()
        {
            return moveDirection;
        }

        /// <summary>
        /// 获取剩余访问时间
        /// </summary>
        public float GetRemainingVisitTime()
        {
            return visitDuration - visitTimer;
        }

        /// <summary>
        /// 获取当前状态（字符串格式）
        /// </summary>
        public string GetCurrentState()
        {
            return currentState.ToString();
        }

        /// <summary>
        /// 获取是否已拜祭
        /// </summary>
        public bool GetHasWorshipped()
        {
            return hasWorshipped;
        }

        /// <summary>
        /// 获取拜祭计时器
        /// </summary>
        public float GetWorshipTimer()
        {
            return worshipTimer;
        }

        /// <summary>
        /// 恢复NPC状态（场景切换回来时）
        /// </summary>
        public void RestoreState(
            Vector2 direction,
            float remainingVisitTime,
            string state,
            bool worshipped,
            float worshipTime)
        {
            // 恢复移动方向
            moveDirection = direction;
            previousDirection = direction;

            // 恢复访问时间
            if (remainingVisitTime > 0)
            {
                visitTimer = visitDuration - remainingVisitTime;
            }

            // 恢复拜祭状态
            hasWorshipped = worshipped;
            worshipTimer = worshipTime;

            // 恢复状态枚举
            switch (state)
            {
                case "Walking":
                    currentState = NPCState.Walking;
                    break;
                case "Blocked":
                    currentState = NPCState.Blocked;
                    break;
                case "Worshipping":
                    currentState = NPCState.Worshipping;
                    break;
                case "Leaving":
                    currentState = NPCState.Leaving;
                    isLeaving = true;
                    break;
                default:
                    currentState = NPCState.Walking;
                    break;
            }

            // 重置定时器
            changeDirectionTimer = 0f;
            nextChangeInterval = Random.Range(changeDirectionInterval - randomIntervalRange, 
                                             changeDirectionInterval + randomIntervalRange);

            Debug.Log($"[NPCController] 🔄 状态已恢复: 方向={direction}, 剩余时间={remainingVisitTime:F1}秒, 状态={state}");
        }
    }
}

