using UnityEngine;
using UnityEngine.SceneManagement;

namespace GuildSystem
{
    /// <summary>
    /// 公会入口管理器
    /// 负责判断玩家是否已加入公会，并导航到对应界面
    /// </summary>
    public class GuildEntryManager : MonoBehaviour
    {
        /// <summary>
        /// 从主界面点击公会按钮时调用
        /// </summary>
        public static async void EnterGuildSystem()
        {
            Debug.Log("[GuildEntry] 进入公会系统...");
            
            // 确保GuildManager已初始化
            if (GuildManager.Instance == null)
            {
                // 创建GuildManager
                GameObject gmObj = new GameObject("GuildManager");
                gmObj.AddComponent<GuildManager>();
                DontDestroyOnLoad(gmObj);
                
                // 等待初始化
                await System.Threading.Tasks.Task.Delay(100);
            }
            
            // 刷新公会信息
            await GuildManager.Instance.RefreshMyGuildInfo();
            
            // 判断是否已加入公会
            if (GuildManager.Instance.HasJoinedGuild())
            {
                Debug.Log("[GuildEntry] 玩家已加入公会，进入公会大厅");
                SceneManager.LoadScene("公会界面_已加入");
            }
            else
            {
                Debug.Log("[GuildEntry] 玩家未加入公会，进入公会列表");
                SceneManager.LoadScene("公会界面_未加入");
            }
        }
        
        /// <summary>
        /// 直接进入公会列表（用于按钮OnClick）
        /// </summary>
        public void OnGuildButtonClicked()
        {
            EnterGuildSystem();
        }
    }
}

