using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace YardSystem
{
    /// <summary>
    /// ScrollView自动滚动器
    /// 鼠标靠近边缘时自动滚动，确保玩家可以建造到每个角落
    /// </summary>
    [RequireComponent(typeof(ScrollRect))]
    public class YardScrollViewAutoScroll : MonoBehaviour
    {
        [Header("自动滚动设置")]
        [SerializeField] private float edgeScrollZone = 100f;      // 边缘触发区域（像素）
        [SerializeField] private float scrollSpeed = 500f;          // 滚动速度
        [SerializeField] private bool enableAutoScroll = true;      // 是否启用自动滚动

        private ScrollRect scrollRect;
        private RectTransform viewportRect;
        private Canvas canvas;
        private Camera uiCamera;

        private void Start()
        {
            scrollRect = GetComponent<ScrollRect>();
            viewportRect = scrollRect.viewport;
            canvas = GetComponentInParent<Canvas>();
            uiCamera = canvas != null ? (canvas.worldCamera ?? Camera.main) : Camera.main;
        }

        private void Update()
        {
            if (!enableAutoScroll || YardGridBuildingSystem_UI.Instance == null) return;

            // 只在建造模式时自动滚动
            if (YardGridBuildingSystem_UI.Instance.GetSelectedBuildingType() == null) return;

            // 🎯 如果Ghost已预放置，禁用ScrollRect和AutoScroll
            var ghost = FindObjectOfType<YardSystem.YardBuildingGhost_V2>();
            if (ghost != null && ghost.IsPrePlaced())
            {
                // 🎯 禁用ScrollRect，防止拖动
                if (scrollRect != null && scrollRect.enabled)
                {
                    scrollRect.enabled = false;
                    Debug.Log("[AutoScroll] 🔒 预放置状态，禁用ScrollRect拖动");
                }
                return;  // 禁用AutoScroll
            }
            else
            {
                // 🎯 非预放置状态，确保ScrollRect禁用（建造模式中）
                if (scrollRect != null && scrollRect.enabled)
                {
                    scrollRect.enabled = false;
                }
            }

            AutoScrollToMouse();
        }

        /// <summary>
        /// 根据鼠标位置自动滚动ScrollView
        /// </summary>
        private void AutoScrollToMouse()
        {
            if (viewportRect == null) return;

            // 获取鼠标在Viewport中的本地坐标
            Vector2 localPoint;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                viewportRect,
                Input.mousePosition,
                uiCamera,
                out localPoint))
            {
                // 计算Viewport的边界
                Vector2 viewportSize = viewportRect.rect.size;
                Vector2 halfSize = viewportSize / 2f;

                // 检查鼠标是否在边缘区域
                Vector2 scrollDelta = Vector2.zero;

                // 🎯 右边缘
                if (localPoint.x > halfSize.x - edgeScrollZone)
                {
                    float edgeDistance = (localPoint.x - (halfSize.x - edgeScrollZone)) / edgeScrollZone;
                    scrollDelta.x = Mathf.Clamp01(edgeDistance);
                }
                // 🎯 左边缘
                else if (localPoint.x < -halfSize.x + edgeScrollZone)
                {
                    float edgeDistance = (-halfSize.x + edgeScrollZone - localPoint.x) / edgeScrollZone;
                    scrollDelta.x = -Mathf.Clamp01(edgeDistance);
                }

                // 🎯 上边缘
                if (localPoint.y > halfSize.y - edgeScrollZone)
                {
                    float edgeDistance = (localPoint.y - (halfSize.y - edgeScrollZone)) / edgeScrollZone;
                    scrollDelta.y = Mathf.Clamp01(edgeDistance);
                }
                // 🎯 下边缘
                else if (localPoint.y < -halfSize.y + edgeScrollZone)
                {
                    float edgeDistance = (-halfSize.y + edgeScrollZone - localPoint.y) / edgeScrollZone;
                    scrollDelta.y = -Mathf.Clamp01(edgeDistance);
                }

                // 应用滚动
                if (scrollDelta != Vector2.zero)
                {
                    Vector2 currentNormalizedPosition = scrollRect.normalizedPosition;
                    
                    // 水平滚动
                    if (scrollDelta.x != 0)
                    {
                        currentNormalizedPosition.x += scrollDelta.x * scrollSpeed * Time.deltaTime / viewportSize.x;
                        currentNormalizedPosition.x = Mathf.Clamp01(currentNormalizedPosition.x);
                    }

                    // 垂直滚动
                    if (scrollDelta.y != 0)
                    {
                        currentNormalizedPosition.y += scrollDelta.y * scrollSpeed * Time.deltaTime / viewportSize.y;
                        currentNormalizedPosition.y = Mathf.Clamp01(currentNormalizedPosition.y);
                    }

                    scrollRect.normalizedPosition = currentNormalizedPosition;
                }
            }
        }

        /// <summary>
        /// 启用/禁用自动滚动
        /// </summary>
        public void SetAutoScrollEnabled(bool enabled)
        {
            enableAutoScroll = enabled;
        }
    }
}

