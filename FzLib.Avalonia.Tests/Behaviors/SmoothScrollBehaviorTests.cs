using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using FzLib.Avalonia.Behaviors;
using Xunit;

namespace FzLib.Avalonia.Tests.Behaviors;

public class SmoothScrollBehaviorTests
{
    [AvaloniaFact]
    public void IsEnabled_ShouldDefaultToFalseAndRoundTrip()
    {
        ScrollViewer scrollViewer = new ScrollViewer();

        Assert.False(SmoothScrollBehavior.GetIsEnabled(scrollViewer));

        SmoothScrollBehavior.SetIsEnabled(scrollViewer, true);
        Assert.True(SmoothScrollBehavior.GetIsEnabled(scrollViewer));

        SmoothScrollBehavior.SetIsEnabled(scrollViewer, false);
        Assert.False(SmoothScrollBehavior.GetIsEnabled(scrollViewer));
    }

    [AvaloniaFact]
    public void IsEnabled_CanBeSetOnScrollViewerWithoutThrowing()
    {
        ScrollViewer scrollViewer = new ScrollViewer();

        SmoothScrollBehavior.SetIsEnabled(scrollViewer, true);
        SmoothScrollBehavior.SetIsEnabled(scrollViewer, false);
    }

    [AvaloniaFact]
    public void IsEnabled_CanBeSetOnARegularControlWithoutAChildScrollViewer()
    {
        Border control = new Border();

        SmoothScrollBehavior.SetIsEnabled(control, true);
        SmoothScrollBehavior.SetIsEnabled(control, false);
    }

    [AvaloniaFact]
    public void TuningParameters_ShouldBeSettableAndKeepTheirExpectedDefaults()
    {
        double oldStep = SmoothScrollBehavior.ScrollStep;
        double oldFriction = SmoothScrollBehavior.Friction;
        double oldMinVel = SmoothScrollBehavior.MinVel;
        try
        {
            Assert.Equal(8, SmoothScrollBehavior.ScrollStep);
            Assert.Equal(0.015, SmoothScrollBehavior.Friction);
            Assert.Equal(0.02, SmoothScrollBehavior.MinVel);

            SmoothScrollBehavior.ScrollStep = 12.5;
            SmoothScrollBehavior.Friction = 0.1;
            SmoothScrollBehavior.MinVel = 0.5;

            Assert.Equal(12.5, SmoothScrollBehavior.ScrollStep);
            Assert.Equal(0.1, SmoothScrollBehavior.Friction);
            Assert.Equal(0.5, SmoothScrollBehavior.MinVel);
        }
        finally
        {
            SmoothScrollBehavior.ScrollStep = oldStep;
            SmoothScrollBehavior.Friction = oldFriction;
            SmoothScrollBehavior.MinVel = oldMinVel;
        }
    }
}
