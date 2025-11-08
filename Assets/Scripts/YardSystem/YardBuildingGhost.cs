using UnityEngine;

namespace YardSystem
{
    /// <summary>
    /// 院子建筑预览/幽灵效果
    /// 在放置建筑时显示半透明预览
    /// </summary>
    public class YardBuildingGhost : MonoBehaviour
    {
        private Transform visual;
        private SpriteRenderer[] spriteRenderers;

        [Header("预览设置")]
        [SerializeField] private Color validColor = new Color(1f, 1f, 1f, 0.5f);
        [SerializeField] private Color invalidColor = new Color(1f, 0.3f, 0.3f, 0.5f);

        private void Start()
        {
            RefreshVisual();

            if (YardGridBuildingSystem.Instance != null)
            {
                YardGridBuildingSystem.Instance.OnSelectedChanged += Instance_OnSelectedChanged;
            }
        }

        private void OnDestroy()
        {
            if (YardGridBuildingSystem.Instance != null)
            {
                YardGridBuildingSystem.Instance.OnSelectedChanged -= Instance_OnSelectedChanged;
            }
        }

        private void Instance_OnSelectedChanged(object sender, System.EventArgs e)
        {
            RefreshVisual();
        }

        private void LateUpdate()
        {
            if (YardGridBuildingSystem.Instance == null) return;

            Vector3 targetPosition = YardGridBuildingSystem.Instance.GetMouseWorldSnappedPosition();
            transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * 15f);

            Quaternion targetRotation = YardGridBuildingSystem.Instance.GetPlacedObjectRotation();
            transform.rotation = Quaternion.Lerp(transform.rotation, targetRotation, Time.deltaTime * 15f);

            // 根据是否可以建造更改颜色
            bool canBuild = YardGridBuildingSystem.Instance.CanBuildAtMousePosition();
            SetGhostColor(canBuild ? validColor : invalidColor);
        }

        private void RefreshVisual()
        {
            if (visual != null)
            {
                Destroy(visual.gameObject);
                visual = null;
            }

            if (YardGridBuildingSystem.Instance == null) return;

            YardBuildingTypeSO buildingType = YardGridBuildingSystem.Instance.GetSelectedBuildingType();

            if (buildingType != null && buildingType.visualPrefab != null)
            {
                visual = Instantiate(buildingType.visualPrefab, Vector3.zero, Quaternion.identity);
                visual.parent = transform;
                visual.localPosition = Vector3.zero;
                visual.localEulerAngles = Vector3.zero;

                // 缓存所有SpriteRenderer用于颜色控制
                spriteRenderers = visual.GetComponentsInChildren<SpriteRenderer>();
                SetGhostColor(validColor);
            }
        }

        private void SetGhostColor(Color color)
        {
            if (spriteRenderers == null) return;

            foreach (var sr in spriteRenderers)
            {
                if (sr != null)
                {
                    sr.color = color;
                }
            }
        }
    }
}

