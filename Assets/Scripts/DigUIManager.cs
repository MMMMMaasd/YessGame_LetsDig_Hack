using UnityEngine;
using System.Collections.Generic;

public class DigUIManager : MonoBehaviour
{
    public Transform treasureProgressPanel; // 拖到Inspector
    public GameObject treasureSlotPrefab;   // 拖到Inspector

    private List<TreasureSlotUI> slots = new List<TreasureSlotUI>();

    public void RefreshTreasureProgress()
    {
        // 防御性处理：地块未生成或UI未准备好时直接返回
        if (treasureProgressPanel == null || treasureSlotPrefab == null)
            return;
        var land = DigManager.Instance != null ? DigManager.Instance.CurrentLand : null;
        if (land == null || land.Treasures == null)
        {
            // 清空旧格子
            foreach (Transform child in treasureProgressPanel)
                Destroy(child.gameObject);
            slots.Clear();
            return;
        }
        // 清空旧格子
        foreach (Transform child in treasureProgressPanel)
            Destroy(child.gameObject);
        slots.Clear();

        for (int i = 0; i < land.Treasures.Count; i++)
        {
            var treasure = land.Treasures[i];
            var go = Instantiate(treasureSlotPrefab, treasureProgressPanel);
            var slotUI = go.GetComponent<TreasureSlotUI>();
            slots.Add(slotUI);

            if (slotUI == null)
            {
                Debug.LogError("TreasureSlotUI 脚本未挂载在 TreasureSlot 预制体上！");
                continue;
            }

            // 是否已挖出
            bool isDug = false;
            try { isDug = treasure.IsDug; } catch { isDug = false; }
            slotUI.SetChecked(isDug);

            // 是否高亮（仙品及以上）（使用当前稀有度，考虑升阶）
            bool isEpicOrAbove = false;
            try { isEpicOrAbove = (int)treasure.GetCurrentRarity() >= (int)TreasureRarity.仙品; } catch { isEpicOrAbove = false; }
            slotUI.SetHighlight(isEpicOrAbove);

            // 普通状态
            if (!isDug && !isEpicOrAbove)
                slotUI.SetNormal();
        }
    }

    // 挖到宝物后调用
    public void OnTreasureDug(int index)
    {
        if (index >= 0 && index < slots.Count)
            slots[index].SetChecked(true);
    }
} 