using System;
using System.ComponentModel;
using System.Linq;
using FzLib.Avalonia.Controls;
using Xunit;

namespace FzLib.Avalonia.Tests.Controls;

public class ItemsControlLayoutTests
{
    [Fact]
    public void Enum_ShouldContainAllSupportedLayouts()
    {
        Assert.Equal(
            new[]
            {
                ItemsControlLayout.VerticalStack,
                ItemsControlLayout.HorizontalStack,
                ItemsControlLayout.VerticalWrap,
                ItemsControlLayout.HorizontalWrap,
                ItemsControlLayout.UniformGrid
            },
            Enum.GetValues<ItemsControlLayout>());
    }

    [Theory]
    [InlineData(ItemsControlLayout.VerticalStack, "垂直堆叠")]
    [InlineData(ItemsControlLayout.HorizontalStack, "水平堆叠")]
    [InlineData(ItemsControlLayout.VerticalWrap, "垂直换行")]
    [InlineData(ItemsControlLayout.HorizontalWrap, "水平换行")]
    [InlineData(ItemsControlLayout.UniformGrid, "均匀网格")]
    public void EnumMember_ShouldHaveTheExpectedDescription(ItemsControlLayout layout, string expectedDescription)
    {
        DescriptionAttribute attribute = typeof(ItemsControlLayout)
            .GetField(layout.ToString())
            .GetCustomAttributes(typeof(DescriptionAttribute), false)
            .OfType<DescriptionAttribute>()
            .Single();

        Assert.Equal(expectedDescription, attribute.Description);
    }
}
