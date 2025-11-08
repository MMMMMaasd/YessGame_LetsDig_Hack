using UnityEngine;
using UnityEngine.UI;

public class TreasureSlotUI : MonoBehaviour
{
    public Image border;
    public GameObject checkmark;

    // 设置高亮（黄色外框）
    public void SetHighlight(bool on)
    {
        if (border != null)
            border.color = on ? new Color(1f, 0.85f, 0.2f, 1f) : Color.white; // 金黄色/白色
    }

    // 设置打勾
    public void SetChecked(bool on)
    {
        if (checkmark != null)
            checkmark.SetActive(on);
    }

    // 普通状态
    public void SetNormal()
    {
        SetHighlight(false);
        SetChecked(false);
    }
} 