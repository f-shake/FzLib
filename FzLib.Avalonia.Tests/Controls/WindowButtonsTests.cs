using Avalonia;
using Avalonia.Headless.XUnit;
using FzLib.Avalonia.Controls;
using Xunit;

namespace FzLib.Avalonia.Tests.Controls;

public class WindowButtonsTests
{
    [AvaloniaFact]
    public void Constructor_ShouldUseExpectedDefaults()
    {
        WindowButtons buttons = new WindowButtons();

        Assert.Equal(0, buttons.CornerRadiusWidth);
        Assert.False(buttons.IsWindowMaximized);
        Assert.False(buttons.IsWindowNormal);
        Assert.Equal(default, buttons.RightTopCornerRadius);
    }

    [AvaloniaFact]
    public void CornerRadiusWidth_ShouldUpdateRightTopCornerRadius()
    {
        WindowButtons buttons = new WindowButtons();

        buttons.CornerRadiusWidth = 4.5;

        Assert.Equal(4.5, buttons.CornerRadiusWidth);
        Assert.Equal(new CornerRadius(0, 4.5, 0, 0), buttons.RightTopCornerRadius);
    }

    [AvaloniaFact]
    public void CornerRadiusWidth_ShouldUpdateRightTopCornerRadiusAgain()
    {
        WindowButtons buttons = new WindowButtons { CornerRadiusWidth = 2 };

        buttons.CornerRadiusWidth = 8;

        Assert.Equal(new CornerRadius(0, 8, 0, 0), buttons.RightTopCornerRadius);
    }

    [AvaloniaFact]
    public void WindowStateProperties_ShouldBeSettable()
    {
        WindowButtons buttons = new WindowButtons();

        buttons.IsWindowMaximized = true;
        buttons.IsWindowNormal = false;
        Assert.True(buttons.IsWindowMaximized);
        Assert.False(buttons.IsWindowNormal);

        buttons.IsWindowMaximized = false;
        buttons.IsWindowNormal = true;
        Assert.False(buttons.IsWindowMaximized);
        Assert.True(buttons.IsWindowNormal);
    }
}
