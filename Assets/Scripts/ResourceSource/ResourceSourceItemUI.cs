using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 资源获取途径列表项UI（新版）
/// </summary>
public class ResourceSourceItemUI : MonoBehaviour
{
    [Header("UI组件")]
    [SerializeField] private Button button;
    [SerializeField] private TextMeshProUGUI sourceNameText;        // 左边：途径名称
    [SerializeField] private TextMeshProUGUI materialOwnedText;     // 右边：材料拥有量（可选）

    private System.Action onClickCallback;

    /// <summary>
    /// 初始化列表项
    /// </summary>
    /// <param name="source">资源来源配置</param>
    /// <param name="materialOwned">材料拥有量（如果需要材料）</param>
    /// <param name="onClick">点击回调</param>
    public void Initialize(ResourceSourceConfig source, int materialOwned, System.Action onClick)
    {
        if (source == null)
        {
            Debug.LogError("[ResourceSourceItemUI] source为空");
            return;
        }

        // 设置途径名称
        if (sourceNameText != null)
        {
            sourceNameText.text = source.SourceName;
        }

        // 设置材料拥有量（仅当需要材料时显示）
        if (materialOwnedText != null)
        {
            if (source.RequiresMaterial && source.MaterialItemID > 0)
            {
                materialOwnedText.gameObject.SetActive(true);
                materialOwnedText.text = $"拥有：{materialOwned}";
            }
            else
            {
                materialOwnedText.gameObject.SetActive(false);
            }
        }

        // 设置按钮点击事件
        onClickCallback = onClick;
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(OnClick);
        }

        Debug.Log($"[ResourceSourceItemUI] 初始化途径项: {source.SourceName}");
    }

    private void OnClick()
    {
        onClickCallback?.Invoke();
    }
}
