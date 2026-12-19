using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using FzLib.Avalonia.Controls;
using Xunit;

namespace FzLib.Avalonia.Tests.Controls;

public class ProgressRingTests
{
    [AvaloniaFact]
    public void Constructor_ShouldUseExpectedDefaults()
    {
        ProgressRing ring = new ProgressRing();

        Assert.True(ring.IsActive);
        Assert.Equal(10, ring.EllipseDiameter);
        Assert.Equal(new Thickness(2), ring.EllipseOffset);
        Assert.Equal(10, ring.MaxSideLength);
    }

    [AvaloniaFact]
    public void IsActive_ShouldUpdatePseudoClasses()
    {
        ProgressRing ring = new ProgressRing();

        ring.IsActive = false;
        Assert.True(HasPseudoClass(ring, ":inactive"));
        Assert.False(HasPseudoClass(ring, ":active"));

        ring.IsActive = true;
        Assert.True(HasPseudoClass(ring, ":active"));
        Assert.False(HasPseudoClass(ring, ":inactive"));
    }

    [AvaloniaFact]
    public void UpdatingVisualState_ShouldApplySmallSizeState()
    {
        ProgressRing ring = new ProgressRing();

        ring.IsActive = false;

        Assert.True(HasPseudoClass(ring, ":small"));
        Assert.False(HasPseudoClass(ring, ":large"));
    }

    [AvaloniaFact]
    public void TemplateApplied_WithExplicitSize_ShouldCalculateGeometry()
    {
        ProgressRing ring = new ProgressRing { Width = 100, Height = 100 };

        Window window = UiTestHelper.Show(ring, 200, 200);
        try
        {
            UiTestHelper.Pump();

            Assert.Equal(100, ring.MaxSideLength);
            Assert.Equal(10, ring.EllipseDiameter);
            Assert.Equal(new Thickness(0, 40, 0, 0), ring.EllipseOffset);
            Assert.True(HasPseudoClass(ring, ":large"));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void TemplateApplied_WithSmallExplicitSize_ShouldAddOneToEllipseDiameter()
    {
        ProgressRing ring = new ProgressRing { Width = 30, Height = 30 };

        Window window = UiTestHelper.Show(ring, 200, 200);
        try
        {
            UiTestHelper.Pump();

            Assert.Equal(30, ring.MaxSideLength);
            Assert.Equal(4, ring.EllipseDiameter);
            Assert.Equal(new Thickness(0, 11, 0, 0), ring.EllipseOffset);
            Assert.True(HasPseudoClass(ring, ":small"));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void TemplateApplied_WithBoundarySize40_ShouldAddOneToEllipseDiameter()
    {
        ProgressRing ring = new ProgressRing { Width = 40, Height = 40 };

        Window window = UiTestHelper.Show(ring, 200, 200);
        try
        {
            UiTestHelper.Pump();

            Assert.Equal(40, ring.MaxSideLength);
            Assert.Equal(5, ring.EllipseDiameter);
            Assert.Equal(new Thickness(0, 15, 0, 0), ring.EllipseOffset);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void TemplateApplied_WithBoundarySize41_ShouldNotAddOneToEllipseDiameter()
    {
        ProgressRing ring = new ProgressRing { Width = 41, Height = 41 };

        Window window = UiTestHelper.Show(ring, 200, 200);
        try
        {
            UiTestHelper.Pump();

            Assert.Equal(41, ring.MaxSideLength);
            Assert.Equal(4.1, ring.EllipseDiameter, 6);
            Assert.Equal(new Thickness(0, 16.4, 0, 0), ring.EllipseOffset);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void TemplateApplied_WithoutExplicitSize_ShouldNotProduceNaNGeometry()
    {
        ProgressRing ring = new ProgressRing();

        Window window = UiTestHelper.Show(ring, 200, 200);
        try
        {
            UiTestHelper.Pump();

            Assert.False(double.IsNaN(ring.MaxSideLength));
            Assert.False(double.IsNaN(ring.EllipseDiameter));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ChangingSizeAfterTemplate_ShouldRecalculateGeometry()
    {
        ProgressRing ring = new ProgressRing { Width = 100, Height = 100 };

        Window window = UiTestHelper.Show(ring, 300, 300);
        try
        {
            UiTestHelper.Pump();
            Assert.Equal(100, ring.MaxSideLength);

            ring.Width = 200;
            ring.Height = 200;
            UiTestHelper.Pump();

            Assert.Equal(200, ring.MaxSideLength);
        }
        finally
        {
            window.Close();
        }
    }

    private static bool HasPseudoClass(global::Avalonia.StyledElement element, string pseudoClass)
    {
        return element.Classes.Contains(pseudoClass);
    }
}
