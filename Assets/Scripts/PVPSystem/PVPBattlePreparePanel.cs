using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

namespace PVPSystem
{
    /// <summary>
    /// PVP战斗准备面板
    /// 显示玩家和对手的出战宝物、战斗按钮
    /// </summary>
    public class PVPBattlePreparePanel : MonoBehaviour
    {
        [Header("对手信息")]
        [SerializeField] private TextMeshProUGUI opponentNameText;
        [SerializeField] private TextMeshProUGUI opponentRatingText;
        [SerializeField] private TextMeshProUGUI opponentPowerText;
        
        [Header("玩家宝物槽位（左边）")]
        [SerializeField] private PVPTreasureSlot playerSlot1;
        [SerializeField] private PVPTreasureSlot playerSlot2;
        [SerializeField] private PVPTreasureSlot playerSlot3;
        
        [Header("对手宝物槽位（右边）")]
        [SerializeField] private PVPTreasureSlot opponentSlot1;
        [SerializeField] private PVPTreasureSlot opponentSlot2;
        [SerializeField] private PVPTreasureSlot opponentSlot3;
        
        [Header("按钮")]
        [SerializeField] private Button battleButton;
        [SerializeField] private Button cancelButton;
        
        [Header("挑战列表面板")]
        [SerializeField] private PVPChallengeListPanel challengeListPanel;
        
        private PVPPlayerData currentOpponent;
        
        private void Start()
        {
            // 绑定按钮事件
            if (battleButton != null)
            {
                battleButton.onClick.AddListener(OnBattleButtonClicked);
            }
            
            if (cancelButton != null)
            {
                cancelButton.onClick.AddListener(OnCancelButtonClicked);
            }
        }
        
        /// <summary>
        /// 设置战斗
        /// </summary>
        public void SetupBattle(PVPPlayerData opponent)
        {
            currentOpponent = opponent;
            
            // 显示对手信息
            if (opponentNameText != null)
            {
                opponentNameText.text = opponent.PlayerName;
            }
            
            if (opponentRatingText != null)
            {
                opponentRatingText.text = $"积分：{opponent.PVPRating}";
            }
            
            if (opponentPowerText != null)
            {
                opponentPowerText.text = $"战力：{opponent.CombatPower}";
            }
            
            // 显示玩家的出战宝物（使用上次战斗阵容）
            DisplayPlayerFormation();
            
            // 显示对手的守擂宝物
            DisplayOpponentFormation();
        }
        
        /// <summary>
        /// 显示玩家出战阵容
        /// </summary>
        private void DisplayPlayerFormation()
        {
            if (DigManager.Instance == null || DigManager.Instance.Player == null)
            {
                return;
            }
            
            PlayerData player = DigManager.Instance.Player;
            var formation = player.LastBattleFormation;  // 使用上次战斗阵容
            
            // 清空槽位
            ClearSlot(playerSlot1);
            ClearSlot(playerSlot2);
            ClearSlot(playerSlot3);
            
            // 填充槽位
            if (formation.Count > 0 && !string.IsNullOrEmpty(formation[0]))
            {
                SetSlot(playerSlot1, formation[0]);
            }
            
            if (formation.Count > 1 && !string.IsNullOrEmpty(formation[1]))
            {
                SetSlot(playerSlot2, formation[1]);
            }
            
            if (formation.Count > 2 && !string.IsNullOrEmpty(formation[2]))
            {
                SetSlot(playerSlot3, formation[2]);
            }
        }
        
        /// <summary>
        /// 显示对手守擂阵容
        /// </summary>
        private void DisplayOpponentFormation()
        {
            if (currentOpponent == null)
            {
                return;
            }
            
            var formation = currentOpponent.DefenseFormation;
            
            // 清空槽位
            ClearSlot(opponentSlot1);
            ClearSlot(opponentSlot2);
            ClearSlot(opponentSlot3);
            
            // 填充槽位（对手的守擂阵容）
            // 如果对手是Mock玩家，生成随机宝物显示
            if (currentOpponent.PlayerID.StartsWith("MOCK_"))
            {
                // Mock玩家的守擂阵容（简单显示）
                SetMockSlot(opponentSlot1, "宝物1");
                SetMockSlot(opponentSlot2, "宝物2");
                SetMockSlot(opponentSlot3, "宝物3");
            }
            else
            {
                // 真实玩家的守擂阵容
                if (formation.Count > 0 && !string.IsNullOrEmpty(formation[0]))
                {
                    SetSlot(opponentSlot1, formation[0]);
                }
                
                if (formation.Count > 1 && !string.IsNullOrEmpty(formation[1]))
                {
                    SetSlot(opponentSlot2, formation[1]);
                }
                
                if (formation.Count > 2 && !string.IsNullOrEmpty(formation[2]))
                {
                    SetSlot(opponentSlot3, formation[2]);
                }
            }
        }
        
        /// <summary>
        /// 设置槽位（真实宝物）
        /// </summary>
        private void SetSlot(PVPTreasureSlot slot, string treasureID)
        {
            if (slot == null || string.IsNullOrEmpty(treasureID))
            {
                return;
            }
            
            // 获取宝物数据
            var treasure = DigManager.Instance.Player.Inventory.Find(t => t.TreasureID == treasureID);
            if (treasure != null)
            {
                slot.SetTreasure(treasure.Template.treasureName, treasure.Level, treasure.Star);
            }
        }
        
        /// <summary>
        /// 设置Mock槽位
        /// </summary>
        private void SetMockSlot(PVPTreasureSlot slot, string mockName)
        {
            if (slot == null)
            {
                return;
            }
            
            slot.SetTreasure(mockName, Random.Range(1, 50), Random.Range(1, 6));
        }
        
        /// <summary>
        /// 清空槽位
        /// </summary>
        private void ClearSlot(PVPTreasureSlot slot)
        {
            if (slot != null)
            {
                slot.Clear();
            }
        }
        
        /// <summary>
        /// 战斗按钮点击
        /// </summary>
        private void OnBattleButtonClicked()
        {
            if (currentOpponent == null)
            {
                Debug.LogError("[PVPBattlePrepare] ❌ 对手数据为空");
                return;
            }
            
            // 消耗挑战契
            bool canChallenge = PVPRankingManager_V2.Instance.Challenge(currentOpponent.PlayerID);
            if (!canChallenge)
            {
                Debug.LogWarning("[PVPBattlePrepare] ⚠️ 无法发起挑战");
                return;
            }
            
            // 保存对手数据到战斗连接器
            if (PVPBattleConnector.Instance != null)
            {
                PVPBattleConnector.Instance.StartPVPChallenge(currentOpponent);
            }
            
            Debug.Log($"[PVPBattlePrepare] ⚔️ 进入战斗: {currentOpponent.PlayerName}");
            
            // 进入战斗场景
            SceneManager.LoadScene("战斗界面");
        }
        
        /// <summary>
        /// 取消按钮点击
        /// </summary>
        private void OnCancelButtonClicked()
        {
            gameObject.SetActive(false);
            
            // 返回挑战列表
            if (challengeListPanel != null)
            {
                challengeListPanel.gameObject.SetActive(true);
                challengeListPanel.RefreshUI();
            }
        }
    }
    
    /// <summary>
    /// 宝物槽位组件
    /// </summary>
    [System.Serializable]
    public class PVPTreasureSlot
    {
        public GameObject slotObject;
        public Image iconImage;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI levelText;
        public TextMeshProUGUI starsText;
        
        public void SetTreasure(string name, int level, int stars)
        {
            if (slotObject != null)
            {
                slotObject.SetActive(true);
            }
            
            if (nameText != null)
            {
                nameText.text = name;
            }
            
            if (levelText != null)
            {
                levelText.text = $"Lv.{level}";
            }
            
            if (starsText != null)
            {
                starsText.text = $"★×{stars}";
            }
            
            // TODO: 设置宝物图标
            // if (iconImage != null)
            // {
            //     iconImage.sprite = GetTreasureIcon(treasureID);
            // }
        }
        
        public void Clear()
        {
            if (slotObject != null)
            {
                slotObject.SetActive(false);
            }
        }
    }
}

