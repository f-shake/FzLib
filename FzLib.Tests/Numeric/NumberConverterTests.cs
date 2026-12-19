using System;
using System.Globalization;
using System.Linq;
using FzLib.Numeric;
using Xunit;

namespace FzLib.Tests.Numeric
{
    public class NumberConverterTests
    {
        private sealed class InvariantCultureScope : IDisposable
        {
            private readonly CultureInfo previousCulture;

            public InvariantCultureScope()
            {
                previousCulture = CultureInfo.CurrentCulture;
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            }

            public void Dispose()
            {
                CultureInfo.CurrentCulture = previousCulture;
            }
        }

        // 下面的自定义单位/换算表是“算法正确使用方式”的样例：
        // units[0] 为基础单位，scales[i] 表示 units[i + 1] 相当于多少个 units[0]。
        private static readonly string[] MeterUnits = { "米", "十米", "百米", "千米", "万米" };
        private static readonly double[] MeterScales = { 10, 100, 1000, 10000 };

        private static readonly string[] AreaUnits = { "平方米", "公顷", "平方千米", "百万平方千米" };
        private static readonly double[] AreaScales = { 10000, 1_000_000, 1_000_000_000_000 };

        private static readonly string[] TimeUnits = { "秒", "分", "小时", "天", "周" };
        private static readonly long[] TimeScales = { 60, 3600, 86400, 604800 };

        [Theory]
        [InlineData(0L, "0 B")]
        [InlineData(1L, "1 B")]
        [InlineData(1023L, "1023 B")]
        [InlineData(1024L, "1.00 KB")]
        [InlineData(1536L, "1.50 KB")]
        [InlineData(1048576L, "1.00 MB")]
        [InlineData(1073741824L, "1.00 GB")]
        [InlineData(1099511627776L, "1.00 TB")]
        [InlineData(1125899906842624L, "1.00 PB")]
        [InlineData(1152921504606846976L, "1,024.00 PB")]
        public void ByteToFitString_DefaultUnits_FormatsExpected(long size, string expected)
        {
            using var _ = new InvariantCultureScope();

            Assert.Equal(expected, NumberConverter.ByteToFitString(size));
        }

        [Fact]
        public void ByteToFitString_CustomUnits_ScalesUntilLastUnit()
        {
            using var _ = new InvariantCultureScope();
            string[] units = { " B", " KiB", " MiB" };

            Assert.Equal("2.00 KiB", NumberConverter.ByteToFitString(2048, units));
            Assert.Equal("1.00 MiB", NumberConverter.ByteToFitString(1024 * 1024L, units));
            Assert.Equal("1,024.00 MiB", NumberConverter.ByteToFitString(1024L * 1024 * 1024, units));
        }

        [Fact]
        public void ByteToFitString_SingleUnit_DoesNotScaleOrAddDecimals()
        {
            Assert.Equal("2048 B", NumberConverter.ByteToFitString(2048, new[] { " B" }));
        }

        [Fact]
        public void ByteToFitString_InvalidArguments_ReturnEmptyString()
        {
            Assert.Equal("", NumberConverter.ByteToFitString(-1));
            Assert.Equal("", NumberConverter.ByteToFitString(-1024));
            Assert.Equal("", NumberConverter.ByteToFitString(1024, (string[])null));
            Assert.Equal("", NumberConverter.ByteToFitString(1024, Array.Empty<string>()));
            Assert.Equal("", NumberConverter.ByteToFitString(0, Array.Empty<string>()));
        }

        [Theory]
        [InlineData(0, "1 KB")]
        [InlineData(3, "1.000 KB")]
        public void ByteToFitString_DecimalDigits_ControlsFormatting(int decimalDigits, string expected)
        {
            using var _ = new InvariantCultureScope();

            Assert.Equal(expected, NumberConverter.ByteToFitString(1024, decimalDigits));
        }

        [Theory]
        [InlineData(5, "5.00米")]
        [InlineData(50, "5.00十米")]
        [InlineData(500, "5.00百米")]
        [InlineData(5000, "5.00千米")]
        [InlineData(50000, "5.00万米")]
        public void MeterToFitString_CustomUnits_ConvertsToExpectedUnit(double value, string expected)
        {
            using var _ = new InvariantCultureScope();

            Assert.Equal(expected, NumberConverter.MeterToFitString(value, MeterUnits, MeterScales));
        }

        [Fact]
        public void MeterToFitString_Zero_ReturnsMiddleUnit()
        {
            using var _ = new InvariantCultureScope();

            Assert.Equal("0.00百米", NumberConverter.MeterToFitString(0, MeterUnits, MeterScales));
        }

        [Theory]
        [InlineData(5.123, 0, "5米")]
        [InlineData(5.123, 3, "5.123米")]
        public void MeterToFitString_DecimalDigits_ControlsFormatting(double value, int decimalDigits, string expected)
        {
            using var _ = new InvariantCultureScope();

            Assert.Equal(expected, NumberConverter.MeterToFitString(value, MeterUnits, MeterScales, decimalDigits));
        }

        [Fact]
        public void MeterToFitString_InvalidArguments_ThrowArgumentException()
        {
            var negative = Assert.Throws<ArgumentException>(
                () => NumberConverter.MeterToFitString(-1, MeterUnits, MeterScales));
            Assert.Equal("参数无效", negative.Message);

            Assert.Throws<ArgumentException>(() => NumberConverter.MeterToFitString(1, null, MeterScales));
            Assert.Throws<ArgumentException>(() => NumberConverter.MeterToFitString(1, MeterUnits, null));
            Assert.Throws<ArgumentException>(
                () => NumberConverter.MeterToFitString(1, MeterUnits, MeterScales.Take(3).ToArray()));
            Assert.Throws<ArgumentException>(
                () => NumberConverter.MeterToFitString(1, MeterUnits.Take(4).ToArray(), MeterScales));
        }

        [Fact]
        public void MeterToFitString_NonFiniteValue_ThrowsArgumentException()
        {
            var nan = Assert.Throws<ArgumentException>(
                () => NumberConverter.MeterToFitString(double.NaN, MeterUnits, MeterScales));
            Assert.Equal("数值无效", nan.Message);

            var positiveInfinity = Assert.Throws<ArgumentException>(
                () => NumberConverter.MeterToFitString(double.PositiveInfinity, MeterUnits, MeterScales));
            Assert.Equal("数值无效", positiveInfinity.Message);

            var negativeInfinity = Assert.Throws<ArgumentException>(
                () => NumberConverter.MeterToFitString(double.NegativeInfinity, MeterUnits, MeterScales));
            Assert.Equal("参数无效", negativeInfinity.Message);
        }

        [Theory]
        [InlineData(100, "100.00平方米")]
        [InlineData(20000, "2.00公顷")]
        [InlineData(3000000, "3.00平方千米")]
        [InlineData(2000000000000, "2.00百万平方千米")]
        public void SquareMeterToFitString_CustomUnits_ConvertsToExpectedUnit(double area, string expected)
        {
            using var _ = new InvariantCultureScope();

            Assert.Equal(expected, NumberConverter.SquareMeterToFitString(area, AreaUnits, AreaScales));
        }

        [Fact]
        public void SquareMeterToFitString_Zero_ReturnsMiddleUnit()
        {
            using var _ = new InvariantCultureScope();

            Assert.Equal("0.00平方千米", NumberConverter.SquareMeterToFitString(0, AreaUnits, AreaScales));
        }

        [Fact]
        public void SquareMeterToFitString_InvalidArguments_ThrowArgumentException()
        {
            Assert.Throws<ArgumentException>(
                () => NumberConverter.SquareMeterToFitString(-0.1, AreaUnits, AreaScales));
            Assert.Throws<ArgumentException>(
                () => NumberConverter.SquareMeterToFitString(double.NaN, AreaUnits, AreaScales));
            Assert.Throws<ArgumentException>(
                () => NumberConverter.SquareMeterToFitString(1, null, AreaScales));
            Assert.Throws<ArgumentException>(
                () => NumberConverter.SquareMeterToFitString(1, AreaUnits, null));
        }

        [Theory]
        [InlineData(0L, "0秒")]
        [InlineData(1L, "1秒")]
        [InlineData(59L, "59秒")]
        [InlineData(60L, "1分")]
        [InlineData(90L, "1分30秒")]
        [InlineData(3600L, "1小时")]
        [InlineData(3661L, "1小时1分1秒")]
        [InlineData(86400L, "1天")]
        [InlineData(90061L, "1天1小时1分1秒")]
        [InlineData(604800L, "1周")]
        [InlineData(694861L, "1周1天1小时1分1秒")]
        public void SecondToFitString_CumulativeScales_Converts(long seconds, string expected)
        {
            Assert.Equal(expected, NumberConverter.SecondToFitString(seconds, TimeUnits, TimeScales));
        }

        [Fact]
        public void SecondToFitString_DecimalDigits_IsIgnored()
        {
            Assert.Equal("1分30秒", NumberConverter.SecondToFitString(90, TimeUnits, TimeScales, 3));
            Assert.Equal("6秒", NumberConverter.SecondToFitString(6, 3));
        }

        [Fact]
        public void SecondToFitString_Negative_ThrowsArgumentException()
        {
            var custom = Assert.Throws<ArgumentException>(
                () => NumberConverter.SecondToFitString(-1, TimeUnits, TimeScales));
            Assert.Equal("参数无效", custom.Message);

            var byDefault = Assert.Throws<ArgumentException>(() => NumberConverter.SecondToFitString(-1));
            Assert.Equal("参数无效", byDefault.Message);
        }

        [Fact]
        public void SecondToFitString_InvalidArguments_ThrowArgumentException()
        {
            Assert.Throws<ArgumentException>(() => NumberConverter.SecondToFitString(1, null, TimeScales));
            Assert.Throws<ArgumentException>(() => NumberConverter.SecondToFitString(1, TimeUnits, null));
            Assert.Throws<ArgumentException>(
                () => NumberConverter.SecondToFitString(1, TimeUnits, TimeScales.Take(3).ToArray()));
            Assert.Throws<ArgumentException>(
                () => NumberConverter.SecondToFitString(1, TimeUnits.Take(4).ToArray(), TimeScales));
        }

        [Theory]
        [InlineData(0L, "0秒")]
        [InlineData(1L, "1秒")]
        [InlineData(5L, "5秒")]
        [InlineData(6L, "6秒")]
        public void SecondToFitString_DefaultOverload_SecondsBelowSeven_AreCorrect(long seconds, string expected)
        {
            Assert.Equal(expected, NumberConverter.SecondToFitString(seconds));
        }

        [Theory]
        [InlineData(7L, "7秒")]
        [InlineData(59L, "59秒")]
        [InlineData(90L, "1分30秒")]
        [InlineData(3600L, "1小时")]
        [InlineData(86400L, "1天")]
        [InlineData(604800L, "1周")]
        public void SecondToFitString_DefaultOverload_ShouldConvert(long seconds, string expected)
        {
            Assert.Equal(expected, NumberConverter.SecondToFitString(seconds));
        }

        [Fact]
        public void MeterToFitString_DefaultOverload_ShouldFormat()
        {
            using var _ = new InvariantCultureScope();

            Assert.Equal("2.00米", NumberConverter.MeterToFitString(2));
            Assert.Equal("50.00厘米", NumberConverter.MeterToFitString(0.5));
        }

        [Fact]
        public void SquareMeterToFitString_DefaultOverload_ShouldFormat()
        {
            using var _ = new InvariantCultureScope();

            Assert.Equal("1.50公顷", NumberConverter.SquareMeterToFitString(15000));
            Assert.Equal("100.00平方厘米", NumberConverter.SquareMeterToFitString(0.01));
        }
    }
}
