using System;

namespace FzLib.Numeric
{
    public static class NumberConverter
    {
        public static string ByteToFitString(long size, int decimalDigits = 2)
        {
            string[] defaultUnits = { " B", " KB", " MB", " GB", " TB", " PB" };
            return ByteToFitString(size, defaultUnits, decimalDigits);
        }

        public static string ByteToFitString(long size, string[] units, int decimalDigits = 2)
        {
            if (size < 0 || units == null || units.Length == 0)
            {
                return "";
            }

            double dSize = size;
            int unitIndex = 0;

            while (dSize >= 1024 && unitIndex < units.Length - 1)
            {
                dSize /= 1024;
                unitIndex++;
            }

            string format = unitIndex == 0 ? "0" : $"N{decimalDigits}";
            return dSize.ToString(format) + units[unitIndex];
        }

        public static string MeterToFitString(double lengthInMeter, int decimalDigits = 2)
        {
            string[] defaultUnits = { "毫米", "厘米", "米", "千米" };
            double[] scales = { 10, 1000, 1000000 };
            // 默认单位表以毫米为基准，API 的入参是米，先换算为毫米再按统一规则选单位。
            return ScaleToFitString(lengthInMeter * 1000, defaultUnits, scales, decimalDigits);
        }

        public static string MeterToFitString(double lengthInMeter, string[] units, double[] scales, int decimalDigits = 2)
        {
            return ScaleToFitString(lengthInMeter, units, scales, decimalDigits);
        }

        public static string SecondToFitString(long seconds, int decimalDigits = 0)
        {
            string[] defaultUnits = { "秒", "分", "小时", "天", "周" };
            long[] scales = { 60, 3600, 86400, 604800 };
            return TimeToFitString(seconds, defaultUnits, scales, decimalDigits);
        }

        public static string SecondToFitString(long seconds, string[] units, long[] scales, int decimalDigits = 0)
        {
            return TimeToFitString(seconds, units, scales, decimalDigits);
        }

        public static string SquareMeterToFitString(double area, int decimalDigits = 2)
        {
            string[] defaultUnits = { "平方毫米", "平方厘米", "平方米", "公顷", "平方千米" };
            double[] scales = { 100, 1000000, 10000000000, 1000000000000 };
            // 默认单位表以平方毫米为基准，API 的入参是平方米，先换算为平方毫米。
            return ScaleToFitString(area * 1000000, defaultUnits, scales, decimalDigits);
        }

        public static string SquareMeterToFitString(double area, string[] units, double[] scales, int decimalDigits = 2)
        {
            return ScaleToFitString(area, units, scales, decimalDigits);
        }

        private static string ScaleToFitString(double value, string[] units, double[] scales, int decimalDigits)
        {
            if (value < 0 || units == null || scales == null || units.Length != scales.Length + 1)
            {
                throw new ArgumentException("参数无效");
            }

            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new ArgumentException("数值无效");
            }

            if (value == 0)
            {
                return 0.ToString("N" + decimalDigits) + units[units.Length / 2]; // 默认返回中间单位
            }

            for (int i = 0; i < scales.Length; i++)
            {
                if (value < scales[i])
                {
                    value *= i == 0 ? 1 : 1 / scales[i - 1];
                    return value.ToString("N" + decimalDigits) + units[i];
                }
            }

            value /= scales[scales.Length - 1];
            return value.ToString("N" + decimalDigits) + units[units.Length - 1];
        }

        private static string TimeToFitString(long seconds, string[] units, long[] scales, int decimalDigits)
        {
            if (seconds < 0 || units == null || scales == null || units.Length != scales.Length + 1)
            {
                throw new ArgumentException("参数无效");
            }

            string result = "";
            if (seconds < 0)
            {
                result += "-";
                seconds = -seconds;
            }

            for (int i = scales.Length - 1; i >= 0; i--)
            {
                if (seconds >= scales[i])
                {
                    long value = seconds / scales[i];
                    result += value.ToString() + units[i + 1];
                    seconds %= scales[i];
                }
            }

            if (seconds > 0 || result == "")
            {
                result += seconds.ToString() + units[0];
            }

            return result;
        }
    }
}
