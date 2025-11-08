using UnityEngine;
using UnityEngine.EventSystems;

namespace AdventureSystem
{
    /// <summary>
    /// 奖励图标的Tooltip组件
    /// </summary>
    public class RewardTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("奖励信息")]
        public string rewardName;
        public string range;
        
        public void OnPointerEnter(PointerEventData eventData)
        {
            // 显示Tooltip信息（可以在这里实现UI显示）
            Debug.Log($"[RewardTooltip] 鼠标悬停: {rewardName} 数量: {range}");
        }
        
        public void OnPointerExit(PointerEventData eventData)
        {
            // 隐藏Tooltip信息
        }
    }
}
