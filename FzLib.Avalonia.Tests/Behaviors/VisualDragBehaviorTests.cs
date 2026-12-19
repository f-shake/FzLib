using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Xaml.Interactivity;
using FzLib.Avalonia.Behaviors;
using FzLib.Avalonia.Tests.Controls;
using Xunit;

namespace FzLib.Avalonia.Tests.Behaviors;

public class VisualDragBehaviorTests
{
    [AvaloniaFact]
    public void Attach_WithoutTarget_ShouldThrowInvalidOperationException()
    {
        Border host = new Border();
        VisualDragBehavior behavior = new VisualDragBehavior();

        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() =>
            Interaction.GetBehaviors(host).Add(behavior));

        Assert.Contains("Target", ex.Message);
    }

    [AvaloniaFact]
    public void Attach_WithTarget_ShouldCreateAndAssignATranslateTransform()
    {
        Border host = new Border();
        Border target = new Border();
        VisualDragBehavior behavior = new VisualDragBehavior { Target = target };

        Interaction.GetBehaviors(host).Add(behavior);

        TranslateTransform transform = Assert.IsType<TranslateTransform>(target.RenderTransform);
        Assert.Equal(0, transform.X);
        Assert.Equal(0, transform.Y);
    }

    [AvaloniaFact]
    public void Attach_WithExistingTranslateTransform_ShouldReuseIt()
    {
        Border host = new Border();
        Border target = new Border();
        TranslateTransform existing = new TranslateTransform(7, 9);
        target.RenderTransform = existing;
        VisualDragBehavior behavior = new VisualDragBehavior { Target = target };

        Interaction.GetBehaviors(host).Add(behavior);

        Assert.Same(existing, target.RenderTransform);
        Assert.Equal(7, existing.X);
        Assert.Equal(9, existing.Y);
    }

    [AvaloniaFact]
    public void Attach_WithNonTranslateTransform_ShouldReplaceIt()
    {
        Border host = new Border();
        Border target = new Border
        {
            RenderTransform = new ScaleTransform(2, 2)
        };
        VisualDragBehavior behavior = new VisualDragBehavior { Target = target };

        Interaction.GetBehaviors(host).Add(behavior);

        Assert.IsType<TranslateTransform>(target.RenderTransform);
    }

    [AvaloniaFact]
    public void Detach_ShouldAllowReattachingAndKeepTheTransform()
    {
        Border host = new Border();
        Border target = new Border();
        VisualDragBehavior first = new VisualDragBehavior { Target = target };
        BehaviorCollection behaviors = Interaction.GetBehaviors(host);
        behaviors.Add(first);
        TranslateTransform transform = Assert.IsType<TranslateTransform>(target.RenderTransform);

        behaviors.Remove(first);
        VisualDragBehavior second = new VisualDragBehavior { Target = target };
        behaviors.Add(second);

        Assert.Same(transform, target.RenderTransform);
    }

    [AvaloniaFact]
    public void Dragging_ShouldMoveTheTargetAndClampItInsideTheParent()
    {
        Canvas container = new Canvas
        {
            Width = 300,
            Height = 300,
            Background = Brushes.Transparent
        };
        Border target = new Border
        {
            Width = 100,
            Height = 100,
            Background = Brushes.Red
        };
        container.Children.Add(target);
        Interaction.GetBehaviors(target).Add(new VisualDragBehavior { Target = target });

        Window window = UiTestHelper.Show(container, 300, 300);
        try
        {
            UiTestHelper.Pump();
            TranslateTransform transform = Assert.IsType<TranslateTransform>(target.RenderTransform);

            window.MouseDown(new Point(10, 10), MouseButton.Left);
            window.MouseMove(new Point(60, 70));
            UiTestHelper.Pump();

            Assert.Equal(50, transform.X, 6);
            Assert.Equal(60, transform.Y, 6);

            window.MouseMove(new Point(500, 500));
            UiTestHelper.Pump();

            Assert.Equal(container.Bounds.Width - target.Bounds.Width, transform.X, 6);
            Assert.Equal(container.Bounds.Height - target.Bounds.Height, transform.Y, 6);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Dragging_WithPositiveInitialTransform_ShouldBeRelativeToIt()
    {
        Canvas container = new Canvas
        {
            Width = 300,
            Height = 300,
            Background = Brushes.Transparent
        };
        Border target = new Border
        {
            Width = 100,
            Height = 100,
            Background = Brushes.Red
        };
        container.Children.Add(target);
        TranslateTransform existing = new TranslateTransform(20, 30);
        target.RenderTransform = existing;
        Interaction.GetBehaviors(target).Add(new VisualDragBehavior { Target = target });

        Window window = UiTestHelper.Show(container, 300, 300);
        try
        {
            UiTestHelper.Pump();

            // 变换把目标移到了 (20,30)，从目标内部 (50,60) 处按下，再移动到 (80,90)。
            window.MouseDown(new Point(50, 60), MouseButton.Left);
            window.MouseMove(new Point(80, 90));
            UiTestHelper.Pump();

            Assert.Equal(50, existing.X, 6);
            Assert.Equal(60, existing.Y, 6);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ReleasingThePointer_ShouldEndTheDrag()
    {
        Canvas container = new Canvas
        {
            Width = 300,
            Height = 300,
            Background = Brushes.Transparent
        };
        Border target = new Border
        {
            Width = 100,
            Height = 100,
            Background = Brushes.Red
        };
        container.Children.Add(target);
        Interaction.GetBehaviors(target).Add(new VisualDragBehavior { Target = target });

        Window window = UiTestHelper.Show(container, 300, 300);
        try
        {
            UiTestHelper.Pump();
            TranslateTransform transform = Assert.IsType<TranslateTransform>(target.RenderTransform);

            window.MouseDown(new Point(10, 10), MouseButton.Left);
            window.MouseMove(new Point(60, 70));
            UiTestHelper.Pump();
            double x = transform.X;
            double y = transform.Y;

            window.MouseUp(new Point(60, 70), MouseButton.Left);
            window.MouseMove(new Point(150, 150));
            UiTestHelper.Pump();

            Assert.Equal(x, transform.X, 6);
            Assert.Equal(y, transform.Y, 6);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void DetachedBehavior_ShouldNotHandlePointerEvents()
    {
        Canvas container = new Canvas
        {
            Width = 300,
            Height = 300,
            Background = Brushes.Transparent
        };
        Border target = new Border
        {
            Width = 100,
            Height = 100,
            Background = Brushes.Red
        };
        container.Children.Add(target);
        VisualDragBehavior behavior = new VisualDragBehavior { Target = target };
        BehaviorCollection behaviors = Interaction.GetBehaviors(target);
        behaviors.Add(behavior);

        Window window = UiTestHelper.Show(container, 300, 300);
        try
        {
            UiTestHelper.Pump();
            TranslateTransform transform = Assert.IsType<TranslateTransform>(target.RenderTransform);
            behaviors.Remove(behavior);

            window.MouseDown(new Point(10, 10), MouseButton.Left);
            window.MouseMove(new Point(80, 90));
            UiTestHelper.Pump();

            Assert.Equal(0, transform.X);
            Assert.Equal(0, transform.Y);
        }
        finally
        {
            window.Close();
        }
    }
}
