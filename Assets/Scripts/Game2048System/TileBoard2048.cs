using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ItemSystem;

namespace Game2048System
{
    /// <summary>
    /// 2048游戏主控制器
    /// </summary>
    public class TileBoard2048 : MonoBehaviour
    {
        [Header("Prefab和状态")]
        public Tile2048 tilePrefab;
        public TileState2048[] tileStates; // 2, 4, 8, 16...2048的状态
        
        [Header("UI引用")]
        public TextMeshProUGUI scoreText;
        public Button restartButton;
        public Button backButton;
        public GameResultPopup gameResultPopup; // 游戏结果弹窗
        
        [Header("设置")]
        public float moveDuration = 0.1f;
        public float mergeDuration = 0.15f;
        
        private TileGrid2048 grid;
        private List<Tile2048> tiles;
        private bool waiting; // 是否正在等待动画完成
        
        private int score = 0;
        private bool hasReached2048 = false; // 是否合成了2048
        
        // 奖励计数（记录本局游戏中合成的数字）
        private Dictionary<int, int> mergedCounts = new Dictionary<int, int>();
        
        private void Awake()
        {
            grid = GetComponentInChildren<TileGrid2048>();
            tiles = new List<Tile2048>(16);
            
            // 绑定按钮事件
            if (restartButton != null)
                restartButton.onClick.AddListener(RestartGame);
            
            if (backButton != null)
                backButton.onClick.AddListener(BackToMain);
        }
        
        private void Start()
        {
            // 确保Grid已经初始化
            if (grid != null)
            {
                grid.InitializeCoordinates();
            }
            
            // 设置GameResultPopup引用
            if (gameResultPopup != null)
            {
                gameResultPopup.SetTileBoard(this);
            }
            
            // 等一帧让GridLayoutGroup更新布局
            StartCoroutine(StartGameAfterLayout());
        }
        
        private IEnumerator StartGameAfterLayout()
        {
            // 等待一帧，让GridLayoutGroup更新Cell的位置
            yield return null;
            
            StartNewGame();
        }
        
        /// <summary>
        /// 开始新游戏
        /// </summary>
        public void StartNewGame()
        {
            Debug.Log("[Game2048] 开始新游戏");
            
            // 清空所有方块
            ClearBoard();
            
            // 重置分数
            score = 0;
            UpdateScore();
            
            // 重置奖励计数
            mergedCounts.Clear();
            
            // 重置2048达成标记
            hasReached2048 = false;
            
            // 隐藏结果弹窗
            if (gameResultPopup != null)
            {
                gameResultPopup.HidePopup();
            }
            
            // 创建初始方块
            CreateTile();
            CreateTile();
        }
        
        /// <summary>
        /// 清空棋盘
        /// </summary>
        private void ClearBoard()
        {
            foreach (var cell in grid.cells)
            {
                cell.tile = null;
            }
            
            foreach (var tile in tiles)
            {
                Destroy(tile.gameObject);
            }
            
            tiles.Clear();
        }
        
        /// <summary>
        /// 创建新方块
        /// </summary>
        private void CreateTile()
        {
            TileCell2048 emptyCell = grid.GetRandomEmptyCell();
            if (emptyCell == null)
            {
                Debug.LogWarning("[Game2048] 没有空格子可以生成新方块！");
                return;
            }
            
            Tile2048 tile = Instantiate(tilePrefab, grid.transform);
            tile.SetState(tileStates[0]); // 默认生成2
            tile.Spawn(emptyCell);
            tiles.Add(tile);
            
            Debug.Log($"[Game2048] 生成方块到坐标: {emptyCell.coordinates}, Cell位置: {emptyCell.transform.position}, Tile位置: {tile.transform.position}");
        }
        
        private void Update()
        {
            if (waiting)
            {
                return;
            }
            
            if (grid == null)
            {
                Debug.LogError("[Game2048] Grid is null!");
                return;
            }
            
            // 检测输入
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            {
                Debug.Log("[Game2048] 按下W键 - 向上移动");
                // 向上：在UI坐标系中y减小是向上，所以用Vector2Int.down = (0, -1)
                // 从上往下遍历（第0行开始），这样上边的格子先移动
                Move(new Vector2Int(0, -1), 0, 1, 0, 1);
            }
            else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
            {
                Debug.Log("[Game2048] 按下S键 - 向下移动");
                // 向下：在UI坐标系中y增大是向下，所以用Vector2Int.up = (0, 1)
                // 从下往上遍历（最后一行开始），这样下边的格子先移动
                Move(new Vector2Int(0, 1), 0, 1, grid.height - 1, -1);
            }
            else if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
            {
                Debug.Log("[Game2048] 按下A键 - 向左移动");
                // 向左：从左往右遍历（第0列开始），这样左边的格子先移动
                Move(Vector2Int.left, 0, 1, 0, 1);
            }
            else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                Debug.Log("[Game2048] 按下D键 - 向右移动");
                // 向右：从右往左遍历（最后一列开始），这样右边的格子先移动
                Move(Vector2Int.right, grid.width - 1, -1, 0, 1);
            }
        }
        
        /// <summary>
        /// 移动方块
        /// </summary>
        private void Move(Vector2Int direction, int startX, int incrementX, int startY, int incrementY)
        {
            Debug.Log($"[Game2048] Move开始 - 方向:{direction}, startX:{startX}, incX:{incrementX}, startY:{startY}, incY:{incrementY}, width:{grid.width}, height:{grid.height}");
            
            bool changed = false;
            
            // 重置所有方块的locked状态
            for (int i = 0; i < tiles.Count; i++)
            {
                tiles[i].locked = false;
            }
            
            // 遍历所有格子，按照移动方向的顺序
            int loopCount = 0;
            for (int x = startX; x >= 0 && x < grid.width; x += incrementX)
            {
                for (int y = startY; y >= 0 && y < grid.height; y += incrementY)
                {
                    loopCount++;
                    if (loopCount > 100)
                    {
                        Debug.LogError($"[Game2048] 循环次数过多！x:{x}, y:{y}");
                        return;
                    }
                    
                    TileCell2048 cell = grid.GetCell(x, y);
                    
                    if (cell != null && cell.occupied)
                    {
                        changed |= MoveTile(cell.tile, direction);
                    }
                }
            }
            
            Debug.Log($"[Game2048] Move完成 - 循环了{loopCount}次, changed:{changed}");
            
            if (changed)
            {
                StartCoroutine(WaitForChanges());
            }
            else
            {
                // 如果没有任何方块移动，检查游戏是否结束
                Debug.Log("[Game2048] 没有方块移动，检查游戏是否结束");
                if (CheckForGameOver())
                {
                    GameOver();
                }
            }
        }
        
        /// <summary>
        /// 移动单个方块
        /// </summary>
        private bool MoveTile(Tile2048 tile, Vector2Int direction)
        {
            TileCell2048 newCell = null;
            TileCell2048 adjacent = grid.GetAdjacentCell(tile.cell, direction);
            
            while (adjacent != null)
            {
                if (adjacent.occupied)
                {
                    // 如果相邻格子有方块，检查是否可以合并
                    if (CanMerge(tile, adjacent.tile))
                    {
                        Merge(tile, adjacent.tile);
                        return true;
                    }
                    
                    break;
                }
                
                newCell = adjacent;
                adjacent = grid.GetAdjacentCell(adjacent, direction);
            }
            
            if (newCell != null)
            {
                tile.MoveTo(newCell);
                return true;
            }
            
            return false;
        }
        
        /// <summary>
        /// 检查是否可以合并
        /// </summary>
        private bool CanMerge(Tile2048 a, Tile2048 b)
        {
            return a.number == b.number && !b.locked;
        }
        
        /// <summary>
        /// 合并两个方块
        /// </summary>
        private void Merge(Tile2048 a, Tile2048 b)
        {
            tiles.Remove(a);
            a.Merge(b.cell);
            
            int mergedNumber = b.number * 2;
            int index = Mathf.Clamp(IndexOf(b.state) + 1, 0, tileStates.Length - 1);
            TileState2048 newState = tileStates[index];
            
            b.SetState(newState);
            
            // 增加分数
            score += mergedNumber;
            UpdateScore();
            
            // 记录合成
            if (!mergedCounts.ContainsKey(mergedNumber))
            {
                mergedCounts[mergedNumber] = 0;
            }
            mergedCounts[mergedNumber]++;
            
            Debug.Log($"[Game2048] 合成 {mergedNumber}！本局共合成 {mergedCounts[mergedNumber]} 个");
            
            // 检查是否达到奖励条件
            CheckRewards(mergedNumber);
            
            // 检查是否合成了2048
            if (mergedNumber == 2048 && !hasReached2048)
            {
                hasReached2048 = true;
                Debug.Log("[Game2048] 🎉 成功合成2048！游戏成功！");
                
                // 延迟显示成功弹窗，让玩家看到2048方块
                StartCoroutine(ShowSuccessPopupDelayed());
            }
        }
        
        /// <summary>
        /// 延迟显示成功弹窗
        /// </summary>
        private IEnumerator ShowSuccessPopupDelayed()
        {
            // 等待0.5秒，让玩家看到2048方块
            yield return new WaitForSeconds(0.5f);
            
            // 显示成功弹窗
            if (gameResultPopup != null)
            {
                string rewardSummary = GenerateRewardSummary();
                gameResultPopup.ShowGameSuccess(score, rewardSummary);
            }
        }
        
        /// <summary>
        /// 获取状态索引
        /// </summary>
        private int IndexOf(TileState2048 state)
        {
            for (int i = 0; i < tileStates.Length; i++)
            {
                if (state == tileStates[i])
                {
                    return i;
                }
            }
            return -1;
        }
        
        /// <summary>
        /// 等待变化完成
        /// </summary>
        private IEnumerator WaitForChanges()
        {
            waiting = true;
            
            yield return new WaitForSeconds(moveDuration);
            
            // 检查是否还有空格子
            TileCell2048 randomCell = grid.GetRandomEmptyCell();
            if (randomCell != null)
            {
                // 生成新方块
                CreateTile();
                
                // 检查游戏是否结束
                if (CheckForGameOver())
                {
                    GameOver();
                }
            }
            else
            {
                // 没有空格子了，检查是否还能移动
                if (CheckForGameOver())
                {
                    GameOver();
                }
            }
            
            waiting = false;
        }
        
        /// <summary>
        /// 检查游戏是否结束
        /// </summary>
        private bool CheckForGameOver()
        {
            // 如果还有空格子，游戏没结束
            if (grid.GetRandomEmptyCell() != null)
            {
                return false;
            }
            
            // 检查是否还有可以合并的方块
            for (int y = 0; y < grid.height; y++)
            {
                for (int x = 0; x < grid.width; x++)
                {
                    TileCell2048 cell = grid.GetCell(x, y);
                    
                    if (cell.tile != null)
                    {
                        // 检查上下左右是否有相同数字
                        TileCell2048 up = grid.GetAdjacentCell(cell, Vector2Int.up);
                        TileCell2048 down = grid.GetAdjacentCell(cell, Vector2Int.down);
                        TileCell2048 left = grid.GetAdjacentCell(cell, Vector2Int.left);
                        TileCell2048 right = grid.GetAdjacentCell(cell, Vector2Int.right);
                        
                        if ((up != null && up.tile != null && up.tile.number == cell.tile.number) ||
                            (down != null && down.tile != null && down.tile.number == cell.tile.number) ||
                            (left != null && left.tile != null && left.tile.number == cell.tile.number) ||
                            (right != null && right.tile != null && right.tile.number == cell.tile.number))
                        {
                            return false;
                        }
                    }
                }
            }
            
            return true; // 游戏结束
        }
        
        /// <summary>
        /// 游戏结束
        /// </summary>
        private void GameOver()
        {
            Debug.Log("[Game2048] 游戏结束！");
            
            // 总结本局游戏（奖励已在合成时发放）
            SummarizeRewards();
            
            // 显示游戏结束弹窗
            if (gameResultPopup != null)
            {
                string rewardSummary = GenerateRewardSummary();
                gameResultPopup.ShowGameOver(score, rewardSummary);
            }
        }
        
        /// <summary>
        /// 更新分数显示
        /// </summary>
        private void UpdateScore()
        {
            if (scoreText != null)
            {
                scoreText.text = $"分数: {score}";
            }
        }
        
        /// <summary>
        /// 检查并发放奖励（表驱动）
        /// </summary>
        private void CheckRewards(int mergedNumber)
        {
            // 从配置表获取奖励
            var rewardConfig = ConfigSystem.ConfigManager.Instance?.GetGame2048RewardConfig(mergedNumber);
            if (rewardConfig == null)
            {
                Debug.LogWarning($"[Game2048] ⚠️ 未找到合成数字 {mergedNumber} 的奖励配置");
                return;
            }
            
            // 获取物品名称
            var itemConfig = ConfigSystem.ConfigManager.Instance?.GetItemConfig(rewardConfig.ItemID);
            string itemName = itemConfig != null ? itemConfig.DisplayName : $"物品{rewardConfig.ItemID}";
            
            // 发放奖励
            GrantReward(rewardConfig.ItemID, rewardConfig.Quantity, itemName);
        }
        
        /// <summary>
        /// 发放奖励
        /// </summary>
        private void GrantReward(int itemID, int quantity, string itemName)
        {
            if (ItemManager.Instance != null)
            {
                ItemManager.Instance.AddItem(itemID, quantity);
                Debug.Log($"[Game2048] 🎁 合成获得奖励：{itemName} x{quantity}");
                
                // 立即保存玩家数据
                if (DigManager.Instance != null)
                {
                    DigManager.Instance.SavePlayerData();
                    Debug.Log($"[Game2048] ✅ 奖励已保存到PlayerData");
                }
                else
                {
                    Debug.LogWarning($"[Game2048] ⚠️ DigManager不存在，无法保存数据");
                }
                
                // TODO: 显示奖励弹窗
            }
            else
            {
                Debug.LogError($"[Game2048] ❌ ItemManager不存在，无法发放奖励");
            }
        }
        
        /// <summary>
        /// 总结奖励（游戏结束时）
        /// 注意：奖励已在合成时立即发放，这里只是总结
        /// </summary>
        private void SummarizeRewards()
        {
            Debug.Log($"[Game2048] ========== 本局游戏总结 ==========");
            Debug.Log($"[Game2048] 最终分数：{score}");
            
            foreach (var kvp in mergedCounts)
            {
                int number = kvp.Key;
                int count = kvp.Value;
                Debug.Log($"[Game2048] 合成 {number}：{count} 次");
            }
            
            Debug.Log($"[Game2048] ================================");
        }
        
        /// <summary>
        /// 生成奖励总结文本
        /// </summary>
        private string GenerateRewardSummary()
        {
            if (mergedCounts.Count == 0)
            {
                return "本局未获得任何奖励";
            }
            
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("本局获得奖励：");
            sb.AppendLine();
            
            // 按合成数字排序显示
            var sortedMerges = new System.Collections.Generic.List<int>(mergedCounts.Keys);
            sortedMerges.Sort();
            
            foreach (var mergedNumber in sortedMerges)
            {
                int count = mergedCounts[mergedNumber];
                
                // 获取奖励配置
                var rewardConfig = ConfigSystem.ConfigManager.Instance?.GetGame2048RewardConfig(mergedNumber);
                if (rewardConfig != null)
                {
                    // 获取物品名称
                    var itemConfig = ConfigSystem.ConfigManager.Instance?.GetItemConfig(rewardConfig.ItemID);
                    string itemName = itemConfig != null ? itemConfig.DisplayName : $"物品{rewardConfig.ItemID}";
                    
                    int totalQuantity = rewardConfig.Quantity * count;
                    sb.AppendLine($"合成{mergedNumber} x{count} → {itemName} x{totalQuantity}");
                }
            }
            
            return sb.ToString();
        }
        
        /// <summary>
        /// 重新开始游戏
        /// </summary>
        public void RestartGame()
        {
            StartNewGame();
        }
        
        /// <summary>
        /// 返回主界面
        /// </summary>
        public void BackToMain()
        {
            // 总结本局游戏（奖励已在合成时发放）
            SummarizeRewards();
            
            // 返回主界面
            UnityEngine.SceneManagement.SceneManager.LoadScene("主界面");
        }
    }
}

