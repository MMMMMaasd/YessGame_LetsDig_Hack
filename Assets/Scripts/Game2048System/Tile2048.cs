using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game2048System
{
    /// <summary>
    /// 2048方块
    /// </summary>
    public class Tile2048 : MonoBehaviour
    {
        public TileState2048 state { get; private set; }
        public TileCell2048 cell { get; private set; }
        public int number { get; private set; }
        public bool locked { get; set; } // 本回合是否已合并过（防止连续合并）
        
        private Image background;
        private TextMeshProUGUI text;      // 数字模式
        private Image contentImage;        // 图片模式
        
        private void Awake()
        {
            background = GetComponent<Image>();
            
            // 获取Text子对象（数字模式）
            text = GetComponentInChildren<TextMeshProUGUI>();
            
            // 获取ContentImage子对象（图片模式）
            // 查找名为"ContentImage"的子对象
            Transform contentImageTransform = transform.Find("ContentImage");
            if (contentImageTransform != null)
            {
                contentImage = contentImageTransform.GetComponent<Image>();
            }
            
            // 确保Tile不被Layout Group影响
            UnityEngine.UI.LayoutElement layoutElement = GetComponent<UnityEngine.UI.LayoutElement>();
            if (layoutElement == null)
            {
                layoutElement = gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            }
            layoutElement.ignoreLayout = true;
        }
        
        /// <summary>
        /// 设置方块状态
        /// </summary>
        public void SetState(TileState2048 state)
        {
            this.state = state;
            this.number = state.number;
            
            // 根据useImage决定显示模式
            if (state.useImage && state.tileSprite != null)
            {
                // 图片模式
                if (contentImage != null)
                {
                    contentImage.sprite = state.tileSprite;
                    contentImage.gameObject.SetActive(true);
                }
                
                // 隐藏文字
                if (text != null)
                {
                    text.gameObject.SetActive(false);
                }
                
                // 背景可以设置为透明或保持颜色
                if (background != null)
                {
                    background.color = state.backgroundColor;
                }
            }
            else
            {
                // 数字模式（默认）
                if (text != null)
                {
                    text.color = state.textColor;
                    text.text = number.ToString();
                    text.gameObject.SetActive(true);
                }
                
                // 隐藏图片
                if (contentImage != null)
                {
                    contentImage.gameObject.SetActive(false);
                }
                
                // 设置背景颜色
                if (background != null)
                {
                    background.color = state.backgroundColor;
                }
            }
        }
        
        /// <summary>
        /// 生成方块到指定格子
        /// </summary>
        public void Spawn(TileCell2048 cell)
        {
            if (cell == null)
            {
                Debug.LogError("[Tile2048] Spawn - cell为null！");
                return;
            }
            
            if (this.cell != null)
            {
                this.cell.tile = null;
            }
            
            this.cell = cell;
            this.cell.tile = this;
            
            // 直接使用transform.position（和原始2048实现一样）
            transform.position = cell.transform.position;
            
            Debug.Log($"[Tile2048] Spawn完成 - 坐标:{cell.coordinates}, Cell.occupied:{cell.occupied}, Cell.tile:{cell.tile?.GetInstanceID()}");
        }
        
        /// <summary>
        /// 移动方块到指定格子
        /// </summary>
        public void MoveTo(TileCell2048 cell)
        {
            if (this.cell != null)
            {
                this.cell.tile = null;
            }
            
            this.cell = cell;
            this.cell.tile = this;
            
            // 直接使用transform.position（和原始2048实现一样）
            transform.position = cell.transform.position;
        }
        
        /// <summary>
        /// 合并到另一个方块
        /// </summary>
        public void Merge(TileCell2048 cell)
        {
            if (this.cell != null)
            {
                this.cell.tile = null;
            }
            
            this.cell = null;
            cell.tile.locked = true;
            
            // TODO: 这里可以添加合并动画
            Destroy(gameObject);
        }
    }
}

