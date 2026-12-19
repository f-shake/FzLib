using System.Globalization;
using System.Reflection;
using System;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using FzLib.Avalonia.Converters;
using Xunit;
using Presets = FzLib.Avalonia.Converters.Converters;

namespace FzLib.Avalonia.Tests.Converters;

[Collection("AvaloniaConverters")]
public class PresetConvertersTests
{
    [Fact]
    public void All_Public_Static_Fields_Should_Be_Initialized()
    {
        var fields = typeof(Presets).GetFields(BindingFlags.Public | BindingFlags.Static);
        Assert.NotEmpty(fields);
        foreach (var field in fields)
        {
            Assert.True(field.GetValue(null) != null, $"字段 {field.Name} 不应为 null");
        }
    }

    [Fact]
    public void BoolLogic_Presets_Should_Have_Expected_Operators()
    {
        Assert.Equal(BoolLogicConverter.LogicalOperator.And, Presets.AndLogic.Operator);
        Assert.Equal(BoolLogicConverter.LogicalOperator.Or, Presets.OrLogic.Operator);
        Assert.Equal(BoolLogicConverter.LogicalOperator.Xor, Presets.XorLogic.Operator);
        Assert.Equal(BoolLogicConverter.LogicalOperator.Nor, Presets.NorLogic.Operator);
        Assert.Equal(BoolLogicConverter.LogicalOperator.Nand, Presets.NandLogic.Operator);
        Assert.Equal(BoolLogicConverter.LogicalOperator.Xnor, Presets.XnorLogic.Operator);
    }

    [Fact]
    public void BoolLogic_Presets_Normal_Paths_Should_Work()
    {
        Assert.True((bool)Presets.AndLogic.Convert(new object[] { true, true }, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.False((bool)Presets.AndLogic.Convert(new object[] { true, false }, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.True((bool)Presets.OrLogic.Convert(new object[] { false, true }, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.True((bool)Presets.XorLogic.Convert(new object[] { false, true }, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.False((bool)Presets.XnorLogic.Convert(new object[] { false, true }, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.True((bool)Presets.XnorLogic.Convert(new object[] { true, true }, typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void BoolOneZero_Should_Map_True_To_One_And_False_To_Zero()
    {
        Assert.Equal(1, Presets.BoolOneZero.TrueNumber);
        Assert.Equal(0, Presets.BoolOneZero.FalseNumber);
        Assert.Equal(1, Assert.IsType<int>(Presets.BoolOneZero.Convert(true, typeof(int), null, CultureInfo.InvariantCulture)));
        Assert.Equal(0, Assert.IsType<int>(Presets.BoolOneZero.Convert(false, typeof(int), null, CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void BoolZeroOne_Should_Keep_Current_True_One_False_Zero_Mapping()
    {
        Assert.Equal(1, Presets.BoolZeroOne.TrueNumber);
        Assert.Equal(0, Presets.BoolZeroOne.FalseNumber);
        Assert.Equal(1, Assert.IsType<int>(Presets.BoolZeroOne.Convert(true, typeof(int), null, CultureInfo.InvariantCulture)));
        Assert.Equal(0, Assert.IsType<int>(Presets.BoolZeroOne.Convert(false, typeof(int), null, CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void DateTime_Preset_Should_Be_An_IValueConverter()
    {
        var field = typeof(Presets).GetField(nameof(Presets.DateTime), BindingFlags.Public | BindingFlags.Static);
        Assert.NotNull(field);
        Assert.True(typeof(global::Avalonia.Data.Converters.IValueConverter).IsAssignableFrom(field.FieldType));
    }

    [Fact]
    public void DateTimeConverter_ShouldFormatAndParseWithConfiguredFormat()
    {
        var converter = new DateTimeConverter { Format = "yyyy-MM-dd HH:mm:ss" };
        DateTime value = new(2026, 12, 19, 17, 20, 0, DateTimeKind.Utc);

        string text = Assert.IsType<string>(
            converter.Convert(value, typeof(string), null, CultureInfo.InvariantCulture));

        Assert.Equal("2026-12-19 17:20:00", text);
        Assert.Equal(value, Assert.IsType<DateTime>(
            converter.ConvertBack(text, typeof(DateTime), null, CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void DateTimeConverter_WithDateTimeOffsetTarget_ShouldRoundTripWithOffset()
    {
        var converter = new DateTimeConverter { Format = "yyyy-MM-dd HH:mm:ss zzz" };
        var value = new DateTimeOffset(2026, 12, 19, 17, 20, 0, TimeSpan.FromHours(8));

        string text = Assert.IsType<string>(
            converter.Convert(value, typeof(string), null, CultureInfo.InvariantCulture));
        DateTimeOffset result = Assert.IsType<DateTimeOffset>(
            converter.ConvertBack(text, typeof(DateTimeOffset), null, CultureInfo.InvariantCulture));

        Assert.Equal(value, result);
        Assert.Equal(value.Offset, result.Offset);
    }

    [AvaloniaFact]
    public void Layout_Presets_Should_Be_Configured()
    {
        Assert.Equal(FontWeight.Bold, Presets.BoldFontWeight.TrueFontWeight);
        Assert.Equal(FontWeight.Light, Presets.LightFontWeight.TrueFontWeight);
        Assert.Equal(FontStyle.Italic, Presets.ItalicFontStyle.TrueFontStyle);
        Assert.Equal(1d, Presets.BoldOpacity.Convert(true, typeof(double), null, CultureInfo.InvariantCulture));
        Assert.Equal(0d, Presets.BoldOpacity.Convert(false, typeof(double), null, CultureInfo.InvariantCulture));
        Assert.Same(TextDecorations.Overline, Presets.OverlineTextDecoration.TrueTextDecoration);
        Assert.Same(TextDecorations.Underline, Presets.UnderlineTextDecoration.TrueTextDecoration);
        Assert.Equal(TextWrapping.Wrap, Presets.TextWrapping.TrueTextWrapping);
        Assert.Equal(HorizontalAlignment.Left,
            Presets.Alignment.Convert(1, typeof(global::Avalonia.Layout.HorizontalAlignment), null, CultureInfo.InvariantCulture));
        Assert.Equal(new global::Avalonia.Thickness(5), Presets.Thickness.Convert(5, typeof(global::Avalonia.Thickness), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Count_Presets_Should_Compare_With_Zero()
    {
        Assert.Equal(ComparisonOperator.GreaterThan, Presets.CountGreaterThanZero.Operator);
        Assert.Equal(0, Presets.CountGreaterThanZero.ComparisonValue);
        Assert.Equal(ComparisonOperator.Equal, Presets.CountIsZero.Operator);
        Assert.Equal(0, Presets.CountIsZero.ComparisonValue);

        Assert.True((bool)Presets.CountGreaterThanZero.Convert(new[] { 1 }, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.False((bool)Presets.CountGreaterThanZero.Convert(Array.Empty<int>(), typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.True((bool)Presets.CountIsZero.Convert(Array.Empty<int>(), typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.False((bool)Presets.CountIsZero.Convert(new[] { 1 }, typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Equality_Presets_Should_Work()
    {
        Assert.Null(Presets.EqualWithParameter.ComparisionValue);
        Assert.True((bool)Presets.EqualWithParameter.Convert("abc", typeof(bool), "ABC", CultureInfo.InvariantCulture));
        Assert.False((bool)Presets.EqualWithParameter.Convert("abc", typeof(bool), "abd", CultureInfo.InvariantCulture));

        Assert.True(Presets.NotEqualWithParameter.InverseResult);
        Assert.False((bool)Presets.NotEqualWithParameter.Convert("abc", typeof(bool), "ABC", CultureInfo.InvariantCulture));
        Assert.True((bool)Presets.NotEqualWithParameter.Convert("abc", typeof(bool), "abd", CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Null_Presets_Should_Check_Null()
    {
        Assert.False((bool)Presets.IsNotNull.Convert(null, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.True((bool)Presets.IsNotNull.Convert("x", typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.True((bool)Presets.IsNull.Convert(null, typeof(bool), null, CultureInfo.InvariantCulture));
        Assert.False((bool)Presets.IsNull.Convert("x", typeof(bool), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void DataSize_Presets_Should_Have_Expected_Units()
    {
        Assert.Equal(new[] { " B", " KB", " MB", " GB", " TB" }, Presets.ByteLength.Units);
        Assert.Equal(new[] { " B/s", " KB/s", " MB/s", " GB/s", " TB/s" }, Presets.ByteRate.Units);
        Assert.Equal(new[] { " b", " Kb", " Mb", " Gb", " Tb" }, Presets.BitLength.Units);
        Assert.Equal(new[] { " bps", " Kbps", " Mbps", " Gbps", " Tbps" }, Presets.BitRate.Units);
        Assert.Equal(new string[] { null, null, " Mbps" }, Presets.BitRateMbps.Units);
        Assert.Equal(new string[] { null, " Kbps" }, Presets.BitRateKbps.Units);
    }

    [Fact]
    public void DataSize_Presets_Should_Convert()
    {
        using var _ = new CultureScope("");
        Assert.Equal("1.00 KB", Presets.ByteLength.Convert(1024, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.Equal("1.00 KB/s", Presets.ByteRate.Convert(1024, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.Equal("1.00 Kb", Presets.BitLength.Convert(1024, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.Equal("1.00 Mbps", Presets.BitRateMbps.Convert(1048576, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.Equal("1.00 Kbps", Presets.BitRateKbps.Convert(1024, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Obsolete_DataSize_Presets_Should_Point_To_New_Presets()
    {
#pragma warning disable CS0618
        Assert.Same(Presets.ByteLength, Presets.FileLength);
        Assert.Same(Presets.ByteRate, Presets.TransferSpeed);
#pragma warning restore CS0618
    }

    [Fact]
    public void StringList_Preset_Should_Convert()
    {
        Assert.Equal("a, b", Presets.StringList.Convert(new[] { "a", "b" }, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void TimeSpan_Presets_Should_Convert()
    {
        Assert.Equal("01:02:03", Presets.TimeSpan.Convert(new TimeSpan(1, 2, 3), typeof(string), null, CultureInfo.InvariantCulture));
        Assert.Equal(1.5m, Assert.IsType<decimal>(
            Presets.TimeSpanNumber.Convert(TimeSpan.FromMinutes(90), typeof(decimal), "h", CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void Description_Preset_Should_Convert()
    {
        Assert.Equal("大于", Presets.Description.Convert(ComparisonOperator.GreaterThan, typeof(string), null, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Other_Presets_Should_Have_Expected_Types()
    {
        Assert.IsType<NumberToAlignmentConverter>(Presets.Alignment);
        Assert.IsType<NumberToThicknessConverter>(Presets.Thickness);
        Assert.IsType<TimeSpanConverter>(Presets.TimeSpan);
        Assert.IsType<TimeSpanNumberConverter>(Presets.TimeSpanNumber);
        Assert.IsType<StringListConverter>(Presets.StringList);
        Assert.IsType<BitmapAssetValueConverter>(Presets.BitmapAsset);
        Assert.IsType<BoolToIntegerConverter>(Presets.BoolOneZero);
        Assert.IsType<BoolToIntegerConverter>(Presets.BoolZeroOne);
    }
}
