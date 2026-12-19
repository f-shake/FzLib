using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using FzLib.Avalonia.Controls;
using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia.Xaml.Interactivity;
using FzLib.Avalonia.Behaviors;

namespace FzLib.Avalonia.Dialogs
{
    public class WindowDialogContainer : Window, IDialogHostContainer<Window>
    {
        public WindowDialogContainer()
        {
            if (OperatingSystem.IsWindows() && !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
            {
                // Windows 10及更早版本中，BorderOnly会在透明窗口外再画一圈原生WS_BORDER，与模板的圆角边框和阴影叠成双层；因此移除原生装饰，Windows 11仍使用系统装饰。
                WindowDecorations = WindowDecorations.None;
            }
        }

        protected override Type StyleKeyOverride => typeof(WindowDialogContainer);

        public Task ShowDialog(Window window, DialogHost dialogHost)
        {
            Content = dialogHost;
            return ShowDialog(window);
        }

        public Task ShowDialog(DialogHost dialogHost)
        {
            Content = dialogHost;
            TaskCompletionSource tcs = new TaskCompletionSource();
            Closed += WindowClosed;
            Show();
            return tcs.Task;

            void WindowClosed(object sender, EventArgs e)
            {
                Closed -= WindowClosed;
                tcs.SetResult();
            }
        }

        public Task<T> ShowDialog<T>(Window window, DialogHost dialogHost)
        {
            Content = dialogHost;
            return ShowDialog<T>(window);
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);

            //Windows11的窗口自带边框和阴影，不需要手动添加
            var bg = e.NameScope.Find<Border>("PART_Background");
            var bd = e.NameScope.Find<Border>("PART_Border");
            if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)) //Windows11
            {
                bg.Margin = new Thickness();
                bd.IsVisible = false;
            }
            else if (OperatingSystem.IsWindows() && bg.Effect is DropShadowEffect shadow)
            {
                // Windows 10及更早版本没有系统阴影，模板阴影是唯一的一层；默认不透明度太重，调轻以接近Windows 11。
                shadow.Opacity = 0.4;
            }
        }

        protected override void OnLoaded(RoutedEventArgs e)
        {
            base.OnLoaded(e);
            if (Content is not DialogHost dw)
            {
                throw new Exception($"{nameof(WindowDialogContainer)}的{nameof(Content)}必须为{nameof(DialogHost)}");
            }

            var thumb = this.FindThumb();
            if (thumb is null)
            {
                return;
            }

            var behavior = new WindowDragBehavior();

            Interaction.GetBehaviors(thumb).Add(behavior);
        }
    }
}
