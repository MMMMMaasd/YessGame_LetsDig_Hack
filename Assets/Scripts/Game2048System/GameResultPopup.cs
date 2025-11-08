using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

namespace Game2048System
{
    /// <summary>
    /// 墓局游戏结果弹窗（游戏结束/游戏成功）
    /// </summary>
    public class GameResultPopup : MonoBehaviour
    {
        [Header("UI组件")]
        [SerializeField] private GameObject popupPanel;           // 弹窗面板
        [SerializeField] private TextMeshProUGUI titleText;        // 标题文字（游戏结束/游戏成功）
        [SerializeField] private TextMeshProUGUI scoreText;        // 分数文字
        [SerializeField] private TextMeshProUGUI rewardSummaryText; // 奖励总结文字
        [SerializeField] private Button restartButton;             // 重新开始按钮
        [SerializeField] private Button backToMainButton;          // 返回主界面按钮
        
        private TileBoard2048 tileBoard;
        
        private void Awake()
        {
            // 初始时隐藏弹窗
            if (popupPanel != null)
            {
                popupPanel.SetActive(false);
            }
            
            // 绑定按钮事件
            if (restartButton != null)
            {
                restartButton.onClick.AddListener(OnRestartClick);
            }
            
            if (backToMainButton != null)
            {
                backToMainButton.onClick.AddListener(OnBackToMainClick);
            }
        }
        
        /// <summary>
        /// 设置TileBoard引用
        /// </summary>
        public void SetTileBoard(TileBoard2048 board)
        {
            tileBoard = board;
        }
        
        /// <summary>
        /// 显示游戏结束弹窗
        /// </summary>
        public void ShowGameOver(int finalScore, string rewardSummary)
        {
            if (popupPanel == null) return;
            
            Debug.Log("[GameResultPopup] 显示游戏结束弹窗");
            
            // 设置标题
            if (titleText != null)
            {
                titleText.text = "游戏结束";
                titleText.color = new Color(1f, 0.3f, 0.3f); // 红色
            }
            
            // 设置分数
            if (scoreText != null)
            {
                scoreText.text = $"最终分数：{finalScore}";
            }
            
            // 设置奖励总结
            if (rewardSummaryText != null)
            {
                rewardSummaryText.text = rewardSummary;
            }
            
            // 显示弹窗
            popupPanel.SetActive(true);
        }
        
        /// <summary>
        /// 显示游戏成功弹窗
        /// </summary>
        public void ShowGameSuccess(int finalScore, string rewardSummary)
        {
            if (popupPanel == null) return;
            
            Debug.Log("[GameResultPopup] 显示游戏成功弹窗");
            
            // 设置标题
            if (titleText != null)
            {
                titleText.text = "游戏成功！";
                titleText.color = new Color(1f, 0.84f, 0f); // 金色
            }
            
            // 设置分数
            if (scoreText != null)
            {
                scoreText.text = $"最终分数：{finalScore}";
            }
            
            // 设置奖励总结
            if (rewardSummaryText != null)
            {
                rewardSummaryText.text = rewardSummary;
            }
            
            // 显示弹窗
            popupPanel.SetActive(true);
        }
        
        /// <summary>
        /// 隐藏弹窗
        /// </summary>
        public void HidePopup()
        {
            if (popupPanel != null)
            {
                popupPanel.SetActive(false);
            }
        }
        
        /// <summary>
        /// 重新开始按钮点击
        /// </summary>
        private void OnRestartClick()
        {
            Debug.Log("[GameResultPopup] 点击重新开始");
            
            HidePopup();
            
            // 调用TileBoard的重新开始方法
            if (tileBoard != null)
            {
                tileBoard.RestartGame();
            }
        }
        
        /// <summary>
        /// 返回主界面按钮点击
        /// </summary>
        private void OnBackToMainClick()
        {
            Debug.Log("[GameResultPopup] 返回主界面");
            
            // 返回主界面
            SceneManager.LoadScene("主界面");
        }
        
        private void OnDestroy()
        {
            // 解绑按钮事件
            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(OnRestartClick);
            }
            
            if (backToMainButton != null)
            {
                backToMainButton.onClick.RemoveListener(OnBackToMainClick);
            }
        }
    }
}

