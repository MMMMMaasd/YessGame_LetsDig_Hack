using UnityEngine;

public static class NetWorthFormatter
{
    /// <summary>
    /// 格式化身价显示
    /// 负数显示为"欠债X万"格式
    /// 正数超过1万显示为"X万"格式
    /// </summary>
    /// <param name="netWorth">身价值</param>
    /// <returns>格式化后的字符串</returns>
    public static string FormatNetWorth(long netWorth) // 🔧 改为long支持大数值
    {
        if (netWorth < 0)
        {
            // 负数显示为"欠债X万"格式
            long absValue = System.Math.Abs(netWorth);
            if (absValue >= 10000)
            {
                float wanValue = absValue / 10000f;
                return $"-{wanValue}万";
            }
            else
            {
                return $"-{absValue}";
            }
        }
        else
        {
            // 正数超过1万显示为"X万"格式
            if (netWorth >= 10000)
            {
                float wanValue = netWorth / 10000f;
                return $"{wanValue}万";
            }
            else
            {
                return netWorth.ToString();
            }
        }
    }
    
    /// <summary>
    /// 格式化身价显示（int重载版本，兼容旧代码）
    /// </summary>
    public static string FormatNetWorth(int netWorth)
    {
        return FormatNetWorth((long)netWorth);
    }
    
    /// <summary>
    /// 格式化身价显示（带前缀）
    /// </summary>
    /// <param name="netWorth">身价值</param>
    /// <param name="prefix">前缀，默认为"身价："</param>
    /// <returns>格式化后的字符串</returns>
    public static string FormatNetWorthWithPrefix(long netWorth, string prefix = "") // 🔧 改为long支持大数值
    {
        return prefix + FormatNetWorth(netWorth);
    }
    
    /// <summary>
    /// 格式化身价显示（带前缀，int重载版本）
    /// </summary>
    public static string FormatNetWorthWithPrefix(int netWorth, string prefix = "")
    {
        return FormatNetWorthWithPrefix((long)netWorth, prefix);
    }
    
    /// <summary>
    /// 格式化价值显示（用于物品价值）
    /// </summary>
    /// <param name="value">价值</param>
    /// <param name="prefix">前缀，默认为"价值："</param>
    /// <returns>格式化后的字符串</returns>
    public static string FormatValue(long value, string prefix = "价值：") // 🔧 改为long支持大数值
    {
        if (value >= 10000)
        {
            float wanValue = value / 10000f;
            return $"{prefix}{wanValue}万";
        }
        else
        {
            return $"{prefix}{value}";
        }
    }
    
    /// <summary>
    /// 格式化价值显示（int重载版本，兼容旧代码）
    /// </summary>
    public static string FormatValue(int value, string prefix = "价值：")
    {
        return FormatValue((long)value, prefix);
    }
} 