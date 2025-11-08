namespace BattleSystem
{
    /// <summary>
    /// 宝物战斗类型
    /// 定义不同宝物的战斗定位和属性倍率特性
    /// </summary>
    public enum BattleType
    {
        /// <summary>平衡型：无明显短板，全面发展</summary>
        Balanced,
        
        /// <summary>攻击型：高攻击，低防御，适合快速战斗</summary>
        Attack,
        
        /// <summary>防御型：高防御，高血量，适合持久战</summary>
        Defense,
        
        /// <summary>敏捷型：高速度，低血量，适合先手控场</summary>
        Agile,
        
        /// <summary>辅助型：辅助能力强，战斗属性一般</summary>
        Support
    }
    
    /// <summary>
    /// 战斗类型扩展方法
    /// </summary>
    public static class BattleTypeExtensions
    {
        /// <summary>
        /// 从字符串解析战斗类型
        /// </summary>
        public static BattleType ParseBattleType(string typeString)
        {
            switch (typeString)
            {
                case "Attack": return BattleType.Attack;
                case "Defense": return BattleType.Defense;
                case "Agile": return BattleType.Agile;
                case "Support": return BattleType.Support;
                case "Balanced": return BattleType.Balanced;
                default: return BattleType.Balanced;
            }
        }
        
        /// <summary>
        /// 获取战斗类型的中文名称
        /// </summary>
        public static string GetDisplayName(this BattleType type)
        {
            switch (type)
            {
                case BattleType.Attack: return "攻击型";
                case BattleType.Defense: return "防御型";
                case BattleType.Agile: return "敏捷型";
                case BattleType.Support: return "辅助型";
                case BattleType.Balanced: return "平衡型";
                default: return "未知";
            }
        }
        
        /// <summary>
        /// 获取战斗类型的描述
        /// </summary>
        public static string GetDescription(this BattleType type)
        {
            switch (type)
            {
                case BattleType.Attack: return "高攻击力，低防御力，适合快速结束战斗";
                case BattleType.Defense: return "高防御力，高血量，适合持久战";
                case BattleType.Agile: return "高速度，先手优势，适合控场";
                case BattleType.Support: return "辅助能力强，适合团队配合";
                case BattleType.Balanced: return "全面发展，无明显短板";
                default: return "";
            }
        }
    }
}

