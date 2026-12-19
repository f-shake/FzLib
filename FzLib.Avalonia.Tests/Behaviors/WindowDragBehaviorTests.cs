using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Xaml.Interactivity;
using FzLib.Avalonia.Behaviors;
using FzLib.Avalonia.Tests.Controls;
using Xunit;

namespace FzLib.Avalonia.Tests.Behaviors;

public class WindowDragBehaviorTests
{
    [AvaloniaFact]
    public void DoubleTapToMaximize_ShouldBeDisabledAndSettableByDefault()
    {
        WindowDragBehavior behavior = new WindowDragBehavior();
        Assert.False(behavior.DoubleTapToMaximize);

        behavior.DoubleTapToMaximize = true;
        Assert.True(behavior.DoubleTapToMaximize);
    }

    [AvaloniaFact]
    public void AttachAndDetach_WithDetachedElement_ShouldNotThrow()
    {
        Border host = new Border();
        WindowDragBehavior behavior = new WindowDragBehavior();
        BehaviorCollection behaviors = Interaction.GetBehaviors(host);

        behaviors.Add(behavior);
        behaviors.Remove(behavior);

        Assert.Empty(behaviors);
    }

    [AvaloniaFact]
    public void AttachAndDetach_WithElementInsideWindow_ShouldNotThrow()
    {
        Border host = new Border();
        Window window = UiTestHelper.Show(host);
        try
        {
            WindowDragBehavior behavior = new WindowDragBehavior();
            BehaviorCollection behaviors = Interaction.GetBehaviors(host);
            behaviors.Add(behavior);
            UiTestHelper.Pump();

            behaviors.Remove(behavior);
            Assert.Empty(behaviors);
        }
        finally
        {
            window.Close();
        }
    }
}
