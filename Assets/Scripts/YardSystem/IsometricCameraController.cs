using UnityEngine;

namespace YardSystem
{
    /// <summary>
    /// Isometric相机控制器
    /// 拖拽移动相机，边缘自动滚动
    /// </summary>
    public class IsometricCameraController : MonoBehaviour
    {
        [Header("拖拽设置")]
        [SerializeField] private float dragSpeed = 0.01f;
        [SerializeField] private bool enableDrag = true;

        [Header("边缘滚动")]
        [SerializeField] private float edgeScrollZone = 50f;  // 像素
        [SerializeField] private float scrollSpeed = 5f;
        [SerializeField] private bool enableEdgeScroll = true;

        [Header("相机边界")]
        [SerializeField] private Vector2 minBounds = new Vector2(-10, -10);
        [SerializeField] private Vector2 maxBounds = new Vector2(15, 11);

        private Camera cam;
        private Vector3 lastMousePosition;
        private bool isDragging = false;
        private bool isInputBlocked = false;  // 🆕 是否阻止输入（用于UI打开时）
        
        public static IsometricCameraController Instance { get; private set; }
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            cam = GetComponent<Camera>();
            if (cam == null)
            {
                cam = Camera.main;
            }
        }

        private void Update()
        {
            // 🆕 如果输入被阻止（UI打开时），直接返回
            if (isInputBlocked)
            {
                return;
            }
            
            // 🎯 检查是否在建造模式
            bool inBuildMode = YardGridBuildingSystem_Tilemap.Instance != null && 
                              YardGridBuildingSystem_Tilemap.Instance.GetSelectedBuildingType() != null;

            // 🎯 检查是否预放置
            var ghost = FindObjectOfType<YardBuildingGhost_Tilemap>();
            bool isPrePlaced = ghost != null && ghost.IsPrePlaced();

            if (isPrePlaced)
            {
                // 预放置时：完全禁用相机移动
                return;
            }

            if (inBuildMode)
            {
                // 建造模式：只允许边缘滚动，禁用拖拽
                if (enableEdgeScroll)
                {
                    EdgeScroll();
                }
            }
            else
            {
                // 正常模式：允许拖拽
                if (enableDrag)
                {
                    DragCamera();
                }
            }
        }
        
        /// <summary>
        /// 设置是否阻止输入（用于UI打开时）
        /// </summary>
        public void SetInputBlocked(bool blocked)
        {
            isInputBlocked = blocked;
            if (blocked)
            {
                isDragging = false;  // 阻止时立即停止拖拽
            }
        }

        /// <summary>
        /// 拖拽相机
        /// </summary>
        private void DragCamera()
        {
            // Touch输入
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);

                if (touch.phase == TouchPhase.Began)
                {
                    isDragging = true;
                    lastMousePosition = touch.position;
                }
                else if (touch.phase == TouchPhase.Moved && isDragging)
                {
                    Vector3 delta = touch.position - (Vector2)lastMousePosition;
                    MoveCameraByDelta(-delta * dragSpeed);
                    lastMousePosition = touch.position;
                }
                else if (touch.phase == TouchPhase.Ended)
                {
                    isDragging = false;
                }
            }
            // Mouse输入
            else
            {
                if (Input.GetMouseButtonDown(0))
                {
                    isDragging = true;
                    lastMousePosition = Input.mousePosition;
                }
                else if (Input.GetMouseButton(0) && isDragging)
                {
                    Vector3 delta = Input.mousePosition - lastMousePosition;
                    MoveCameraByDelta(-delta * dragSpeed);
                    lastMousePosition = Input.mousePosition;
                }
                else if (Input.GetMouseButtonUp(0))
                {
                    isDragging = false;
                }
            }
        }

        /// <summary>
        /// 边缘滚动
        /// </summary>
        private void EdgeScroll()
        {
            Vector3 inputPos = Input.touchCount > 0 ? (Vector3)Input.GetTouch(0).position : Input.mousePosition;

            Vector2 scrollDelta = Vector2.zero;

            // 右边缘
            if (inputPos.x > Screen.width - edgeScrollZone)
            {
                scrollDelta.x = (inputPos.x - (Screen.width - edgeScrollZone)) / edgeScrollZone;
            }
            // 左边缘
            else if (inputPos.x < edgeScrollZone)
            {
                scrollDelta.x = -(edgeScrollZone - inputPos.x) / edgeScrollZone;
            }

            // 上边缘
            if (inputPos.y > Screen.height - edgeScrollZone)
            {
                scrollDelta.y = (inputPos.y - (Screen.height - edgeScrollZone)) / edgeScrollZone;
            }
            // 下边缘
            else if (inputPos.y < edgeScrollZone)
            {
                scrollDelta.y = -(edgeScrollZone - inputPos.y) / edgeScrollZone;
            }

            if (scrollDelta != Vector2.zero)
            {
                MoveCameraByDelta(scrollDelta * scrollSpeed * Time.deltaTime);
            }
        }

        /// <summary>
        /// 移动相机并限制边界
        /// </summary>
        private void MoveCameraByDelta(Vector2 delta)
        {
            Vector3 newPos = cam.transform.position + new Vector3(delta.x, delta.y, 0);

            // 限制在边界内
            newPos.x = Mathf.Clamp(newPos.x, minBounds.x, maxBounds.x);
            newPos.y = Mathf.Clamp(newPos.y, minBounds.y, maxBounds.y);

            cam.transform.position = newPos;
        }
    }
}

