using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AddressableAssets;
using TMPro;

namespace GuildSystem
{
    /// <summary>
    /// 荣誉详情弹窗 - 显示荣誉的详细信息和解锁条件
    /// </summary>
    public class HonorDetailPopout : MonoBehaviour
    {
        [Header("UI组件")]
        [SerializeField] private Image honorIcon;                    // 荣誉图标
        [SerializeField] private TMP_Text honorNameText;             // 荣誉名称
        [SerializeField] private TMP_Text descriptionText;           // 荣誉描述
        [SerializeField] private TMP_Text conditionText;             // 解锁条件
        [SerializeField] private TMP_Text honorPointsText;           // 荣誉点数
        [SerializeField] private TMP_Text categoryText;              // 荣誉类别
        [SerializeField] private Button unlockButton;                // 解锁按钮
        [SerializeField] private Button closeButton;                 // 关闭按钮
        
        private GuildHonorConfig currentHonor;
        
        private void Awake()
        {
            closeButton?.onClick.AddListener(ClosePopout);
            unlockButton?.onClick.AddListener(OnUnlockButtonClick);
        }
        
        /// <summary>
        /// 显示荣誉详情
        /// </summary>
        public void ShowHonorDetail(GuildHonorConfig honor)
        {
            currentHonor = honor;
            
            // 设置名称
            if (honorNameText != null)
            {
                honorNameText.text = honor.HonorName;
            }
            
            // 设置描述
            if (descriptionText != null)
            {
                descriptionText.text = honor.Description;
            }
            
            // 设置条件
            if (conditionText != null)
            {
                conditionText.text = GetConditionText(honor);
            }
            
            // 设置荣誉点数
            if (honorPointsText != null)
            {
                honorPointsText.text = $"+{honor.HonorPoints} 荣誉点";
            }
            
            // 设置类别
            if (categoryText != null)
            {
                categoryText.text = honor.Category;
            }
            
            // 刷新状态（会加载对应的图标）
            RefreshUnlockState();
        }
        
        /// <summary>
        /// 刷新解锁状态（包括加载对应图标）
        /// </summary>
        private void RefreshUnlockState()
        {
            if (currentHonor == null) return;
            
            var guild = GuildManager.Instance.GetMyGuild();
            if (guild == null) return;
            
            var myMember = GuildManager.Instance.GetMyMemberInfo();
            bool isLeader = myMember != null && myMember.role == GuildRole.Leader;
            bool isUnlocked = guild.unlockedHonors != null && guild.unlockedHonors.Contains(currentHonor.ID);
            bool canUnlock = GuildHonorManager.Instance.CheckHonorCondition(guild, currentHonor.ID);
            
            // 根据解锁状态加载对应的图标
            string iconPath = isUnlocked ? currentHonor.UnlockedIconPath : currentHonor.LockedIconPath;
            if (honorIcon != null && !string.IsNullOrEmpty(iconPath))
            {
                StartCoroutine(LoadHonorIcon(iconPath));
            }
            
            // 设置解锁按钮
            if (unlockButton != null)
            {
                if (isUnlocked)
                {
                    // 已解锁
                    unlockButton.gameObject.SetActive(false);
                }
                else if (canUnlock && isLeader)
                {
                    // 可以解锁且是盟主
                    unlockButton.gameObject.SetActive(true);
                    unlockButton.interactable = true;
                    var buttonText = unlockButton.GetComponentInChildren<TMP_Text>();
                    if (buttonText != null)
                    {
                        buttonText.text = "解锁";
                    }
                }
                else if (canUnlock && !isLeader)
                {
                    // 满足条件但不是盟主
                    unlockButton.gameObject.SetActive(true);
                    unlockButton.interactable = false;
                    var buttonText = unlockButton.GetComponentInChildren<TMP_Text>();
                    if (buttonText != null)
                    {
                        buttonText.text = "仅盟主可解锁";
                    }
                }
                else
                {
                    // 条件未满足
                    unlockButton.gameObject.SetActive(true);
                    unlockButton.interactable = false;
                    var buttonText = unlockButton.GetComponentInChildren<TMP_Text>();
                    if (buttonText != null)
                    {
                        buttonText.text = "条件未达成";
                    }
                }
            }
        }
        
        /// <summary>
        /// 点击解锁按钮
        /// </summary>
        private async void OnUnlockButtonClick()
        {
            if (currentHonor == null) return;
            
            var guild = GuildManager.Instance.GetMyGuild();
            if (guild == null) return;
            
            var result = await GuildHonorManager.Instance.UnlockHonor(guild.guildID, currentHonor.ID);
            
            if (result.success)
            {
                Debug.Log($"[HonorDetailPopout] ✅ {result.message}");
                
                // 刷新状态
                RefreshUnlockState();
                
                // 通知场景UI刷新
                var sceneUI = FindObjectOfType<GuildHonorSceneUI>();
                if (sceneUI != null)
                {
                    sceneUI.OnHonorUnlocked();
                }
            }
            else
            {
                Debug.LogWarning($"[HonorDetailPopout] ⚠️ {result.message}");
            }
        }
        
        /// <summary>
        /// 获取条件文本
        /// </summary>
        private string GetConditionText(GuildHonorConfig honor)
        {
            var guild = GuildManager.Instance.GetMyGuild();
            string conditionDesc = "";
            
            switch (honor.ConditionType)
            {
                case "GuildLevel":
                    conditionDesc = $"公会等级达到 {honor.ConditionValue}";
                    if (guild != null)
                    {
                        conditionDesc += $"\n当前: {guild.level}";
                    }
                    break;
                case "MemberCount":
                    conditionDesc = $"成员数量达到 {honor.ConditionValue}人";
                    if (guild != null)
                    {
                        conditionDesc += $"\n当前: {guild.memberCount}人";
                    }
                    break;
                case "MineLevel":
                    conditionDesc = $"挖掘等级达到 {honor.ConditionValue}";
                    if (guild != null)
                    {
                        conditionDesc += $"\n当前: {guild.mineLevel}";
                    }
                    break;
                case "GuildExp":
                    conditionDesc = $"公会经验达到 {honor.ConditionValue}";
                    if (guild != null)
                    {
                        conditionDesc += $"\n当前: {guild.exp}";
                    }
                    break;
                case "MineExp":
                    conditionDesc = $"挖掘经验达到 {honor.ConditionValue}";
                    if (guild != null)
                    {
                        conditionDesc += $"\n当前: {guild.mineExp}";
                    }
                    break;
                case "TotalPower":
                    conditionDesc = $"总战力达到 {honor.ConditionValue}";
                    if (guild != null)
                    {
                        conditionDesc += $"\n当前: {guild.totalPower}";
                    }
                    break;
                case "TotalActivity":
                    conditionDesc = $"累计活跃度达到 {honor.ConditionValue}";
                    conditionDesc += "\n(暂未实现)";
                    break;
                default:
                    conditionDesc = "未知条件";
                    break;
            }
            
            return conditionDesc;
        }
        
        /// <summary>
        /// 加载荣誉图标
        /// </summary>
        private IEnumerator LoadHonorIcon(string iconPath)
        {
            var handle = Addressables.LoadAssetAsync<Sprite>(iconPath);
            yield return handle;
            
            if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
            {
                if (honorIcon != null)
                {
                    honorIcon.sprite = handle.Result;
                }
            }
            else
            {
                Debug.LogWarning($"[HonorDetailPopout] 加载荣誉图标失败: {iconPath}");
            }
        }
        
        /// <summary>
        /// 关闭弹窗
        /// </summary>
        private void ClosePopout()
        {
            gameObject.SetActive(false);
        }
    }
}
