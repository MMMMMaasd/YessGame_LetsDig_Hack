using UnityEngine;

namespace TreasureSystem
{
    /// <summary>
    /// 宝物详情场景数据传递
    /// </summary>
    public static class TreasureDetailSceneData
    {
        private static object _treasureData;
        private static bool _isOwned;
        
        /// <summary>
        /// 设置宝物数据
        /// </summary>
        public static void SetTreasureData(object treasureData, bool isOwned)
        {
            _treasureData = treasureData;
            _isOwned = isOwned;
            
            Debug.Log($"[TreasureDetailSceneData] 设置宝物数据: {(isOwned ? "已拥有" : "未拥有")}");
        }
        
        /// <summary>
        /// 获取宝物数据
        /// </summary>
        public static object GetTreasureData()
        {
            return _treasureData;
        }
        
        /// <summary>
        /// 获取拥有状态
        /// </summary>
        public static bool IsOwned()
        {
            return _isOwned;
        }
        
        /// <summary>
        /// 清除数据
        /// </summary>
        public static void ClearData()
        {
            _treasureData = null;
            _isOwned = false;
        }
    }
}
