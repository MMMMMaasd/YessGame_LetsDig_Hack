using UnityEngine;

namespace ItemSystem
{
    /// <summary>
    /// 数字格式化工具 - 将大数字转换为易读的中文格式
    /// </summary>
    public static class NumberFormatter
    {
        /// <summary>
        /// 格式化数字为中文显示
        /// 例如：30000000 → "3000万"
        /// </summary>
        public static string FormatNumber(long number)
        {
            if (number < 0)
                return "-" + FormatNumber(-number);

            if (number < 1000)
                return number.ToString();

            if (number < 10000) // 1千-9999
                return $"{number / 1000f:F1}千".Replace(".0", "");

            if (number < 100000000) // 1万-9999万
            {
                long wan = number / 10000;
                if (wan < 1000)
                    return $"{wan}万";
                else
                    return $"{wan / 1000f:F1}千万".Replace(".0", "");
            }

            if (number < 1000000000000) // 1亿-9999亿
            {
                long yi = number / 100000000;
                if (yi < 1000)
                    return $"{yi}亿";
                else
                    return $"{yi / 1000f:F1}千亿".Replace(".0", "");
            }

            // 万亿以上
            long wanyi = number / 1000000000000;
            return $"{wanyi}万亿";
        }

        /// <summary>
        /// 格式化数字（int版本）
        /// </summary>
        public static string FormatNumber(int number)
        {
            return FormatNumber((long)number);
        }

        /// <summary>
        /// 格式化数字（float版本）
        /// </summary>
        public static string FormatNumber(float number)
        {
            return FormatNumber((long)number);
        }
    }
}
