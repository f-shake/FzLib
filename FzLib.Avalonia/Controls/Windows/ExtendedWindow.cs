using Avalonia.Controls;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Avalonia.Controls.Chrome;
using Avalonia.LogicalTree;
using Avalonia.Threading;

namespace FzLib.Avalonia.Controls;

public abstract class ExtendedWindow : Window
{
    public static readonly StyledProperty<bool> CustomTitleBarProperty =
        AvaloniaProperty.Register<ExtendedWindow, bool>(
            nameof(CustomTitleBar));

    public static readonly StyledProperty<CornerRadius> DefaultCornerRadiusProperty =
        AvaloniaProperty.Register<ExtendedWindow, CornerRadius>(nameof(DefaultCornerRadius), new CornerRadius(4));

    /// <summary>
    /// DefaultShadowWidth StyledProperty definition
    /// </summary>
    public static readonly StyledProperty<double> DefaultShadowWidthProperty =
        AvaloniaProperty.Register<ExtendedWindow, double>(nameof(DefaultShadowWidth), 4);

    public new static readonly DirectProperty<ExtendedWindow, Bitmap> IconProperty =
                AvaloniaProperty.RegisterDirect<ExtendedWindow, Bitmap>(
            nameof(Icon),
            o => o.Icon,
            (o, v) => o.Icon = v);

    public static readonly DirectProperty<ExtendedWindow, bool> IsResizeGripVisibleProperty =
        AvaloniaProperty.RegisterDirect<ExtendedWindow, bool>(nameof(IsResizeGripVisible),
            o => o.IsResizeGripVisible);

    public static readonly DirectProperty<ExtendedWindow, double> ResizeCornerGripThicknessProperty =
        AvaloniaProperty.RegisterDirect<ExtendedWindow, double>(nameof(ResizeCornerGripThickness),
            o => o.ResizeCornerGripThickness);

    public static readonly DirectProperty<ExtendedWindow, double> ResizeGripThicknessProperty =
        AvaloniaProperty.RegisterDirect<ExtendedWindow, double>(nameof(ResizeGripThickness),
            o => o.ResizeGripThickness);

    public static readonly StyledProperty<BoxShadows> ShadowProperty =
                    AvaloniaProperty.Register<ExtendedWindow, BoxShadows>(nameof(Shadow), BoxShadows.Parse("0 0 4 0 #88000000"));

    public static readonly DirectProperty<ExtendedWindow, Thickness> ShadowThicknessProperty =
        AvaloniaProperty.RegisterDirect<ExtendedWindow, Thickness>(nameof(ShadowThickness),
            o => o.ShadowThickness);

    public static readonly DirectProperty<ExtendedWindow, double> ShadowWidthProperty =
        AvaloniaProperty.RegisterDirect<ExtendedWindow, double>(nameof(ShadowWidth),
            o => o.ShadowWidth);
    public static readonly StyledProperty<object> TitleBarFooterProperty =
        AvaloniaProperty.Register<ExtendedWindow, object>(
            nameof(TitleBarFooter));

    // DWMNCRP_DISABLED为1，DWMNCRP_ENABLED为2。
    private const int DwmNcRenderingDisabled = 1;

    private const int DwmNcRenderingPolicy = 2;

    private const int DwmwaUseImmersiveDarkMode = 20;

    // Windows 10 1809/1903使用旧编号，2004起改为20。
    private const int DwmwaUseImmersiveDarkModeFallback = 19;

    private const uint WmNcHitTest = 0x0084;

    //private Border bdBorder;
    //private Border bdContainer;
    //private Border bdShadow;
    private Bitmap icon;

    private bool isResizeGripVisible;

    private double resizeCornerGripThickness = 16;

    private double resizeGripThickness = 10;

    private Thickness shadowThickness = new Thickness(4);

    private double shadowWidth = 4;

    private Win32Properties.CustomWndProcHookCallback wndProcHookCallback;

    public ExtendedWindow()
    {
        ActualThemeVariantChanged += OnActualThemeVariantChanged;
        if (OperatingSystem.IsWindows() && !OperatingSystem.IsWindowsVersionAtLeast(10))
        {
            // Windows 7/8的DWM仍会绘制Aero边框，移除原生装饰，改由模板绘制圆角边框。
            WindowDecorations = WindowDecorations.None;
        }
    }

    public bool CustomTitleBar
    {
        get => GetValue(CustomTitleBarProperty);
        set => SetValue(CustomTitleBarProperty, value);
    }

    public CornerRadius DefaultCornerRadius
    {
        get => this.GetValue(DefaultCornerRadiusProperty);
        set => SetValue(DefaultCornerRadiusProperty, value);
    }

    /// <summary>
    /// Gets or sets the DefaultShadowWidth property. This StyledProperty 
    /// indicates ....
    /// </summary>
    public double DefaultShadowWidth
    {
        get => this.GetValue(DefaultShadowWidthProperty);
        set => SetValue(DefaultShadowWidthProperty, value);
    }

    public new Bitmap Icon
    {
        get => icon;
        set
        {
            SetAndRaise(IconProperty, ref icon, value);
            base.Icon = value == null ? null : new WindowIcon(value);
        }
    }

    public bool IsClosed { get; private set; }

    /// <summary>
    /// 获取可见边框内的透明缩放热区是否启用。
    /// </summary>
    public bool IsResizeGripVisible
    {
        get => isResizeGripVisible;
        private set => SetAndRaise(IsResizeGripVisibleProperty, ref isResizeGripVisible, value);
    }

    /// <summary>
    /// 获取每个角的斜向缩放热区的边长（DIP）。
    /// </summary>
    public double ResizeCornerGripThickness
    {
        get => resizeCornerGripThickness;
        private set => SetAndRaise(ResizeCornerGripThicknessProperty, ref resizeCornerGripThickness, value);
    }

    /// <summary>
    /// 获取透明缩放热区的厚度（DIP），包含阴影留白，使其与原生缩放区连续。
    /// </summary>
    public double ResizeGripThickness
    {
        get => resizeGripThickness;
        private set => SetAndRaise(ResizeGripThicknessProperty, ref resizeGripThickness, value);
    }
    public BoxShadows Shadow
    {
        get => this.GetValue(ShadowProperty);
        set => SetValue(ShadowProperty, value);
    }

    public Thickness ShadowThickness
    {
        get => shadowThickness;
        private set => SetAndRaise(ShadowThicknessProperty, ref shadowThickness, value);
    }

    /// <summary>
    /// Gets or sets the ShadowWidth property. This DirectProperty 
    /// indicates ....
    /// </summary>
    public double ShadowWidth
    {
        get => shadowWidth;
        private set => SetAndRaise(ShadowWidthProperty, ref shadowWidth, value);
    }

    public object TitleBarFooter
    {
        get => GetValue(TitleBarFooterProperty);
        set => SetValue(TitleBarFooterProperty, value);
    }

    protected override Type StyleKeyOverride => UseCustomStyle() ? typeof(ExtendedWindow) : typeof(Window);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        if (WindowDecorations == WindowDecorations.None
            && e.NameScope.Find<Panel>("PART_CustomTitleBar") is { } customTitleBar)
        {
            // 去掉原生装饰后，需要显式标记标题栏，使其空白区可拖动，同时保留按钮交互。
            customTitleBar.Background = Brushes.Transparent;
            WindowDecorationProperties.SetElementRole(customTitleBar, WindowDecorationsElementRole.TitleBar);
        }
        UpdateMargins();
    }

    protected override void OnClosed(EventArgs e)
    {
        ActualThemeVariantChanged -= OnActualThemeVariantChanged;
        if (wndProcHookCallback != null)
        {
            Win32Properties.RemoveWndProcHookCallback(this, wndProcHookCallback);
            wndProcHookCallback = null;
        }
        base.OnClosed(e);
        IsClosed = true;
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        UpdateNativeFrameTheme();
        DisableLegacyWindowsDwmFrame();
        if (UseCustomChrome() && wndProcHookCallback == null)
        {
            wndProcHookCallback = OnLegacyWindowsWndProcHook;
            Win32Properties.AddWndProcHookCallback(this, wndProcHookCallback);
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == WindowStateProperty)
        {
            Debug.WriteLine($"WindowState:{change.NewValue}");

            UpdateMargins();
        }

        if (change.Property == CanResizeProperty)
        {
            UpdateMargins();
        }

        if (change.Property == OffScreenMarginProperty)
        {
            Debug.WriteLine($"OffScreenMarginProperty:{OffScreenMargin}");
            UpdateMargins();
        }

        if (change.Property == WindowDecorationMarginProperty)
        {
            Debug.WriteLine($"WindowDecorationMarginProperty:{WindowDecorationMargin}");
        }

        if (change.Property == WindowStateProperty ||
            change.Property == WindowDecorationsProperty ||
            change.Property == ExtendClientAreaToDecorationsHintProperty ||
            change.Property == ExtendClientAreaTitleBarHeightHintProperty)
        {
            // Avalonia可能在回调后重新开启DWM边框，延后到本轮UI事件结束后再关闭，确保最大化/还原后仍隐藏。
            Dispatcher.UIThread.Post(DisableLegacyWindowsDwmFrame, DispatcherPriority.Background);
        }
    }

    protected virtual bool UseCustomChrome()
    {
        //Windows 11保留系统边框和阴影。Windows 10及更早版本由模板绘制圆角阴影；
        //Windows 7/8的Aero边框也要通过关闭DWM非客户区绘制来避免露出原生边框。
        return OperatingSystem.IsWindows()
               && !OperatingSystem.IsWindowsVersionAtLeast(10, build: 22000);
    }

    protected virtual bool UseCustomStyle()
    {
        //仅在Windows上使用自定义样式
        return OperatingSystem.IsWindows();
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int valueSize);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hwnd, out Win32Rect rect);

    private void DisableLegacyWindowsDwmFrame()
    {
        if (IsClosed || !OperatingSystem.IsWindows() || !UseCustomChrome() || !ExtendClientAreaToDecorationsHint ||
            WindowDecorations != WindowDecorations.Full)
        {
            return;
        }

        IntPtr handle = TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
        if (handle != IntPtr.Zero)
        {
            int policy = DwmNcRenderingDisabled;
            DwmSetWindowAttribute(handle, DwmNcRenderingPolicy, ref policy, sizeof(int));
        }
    }

    private void OnActualThemeVariantChanged(object sender, EventArgs e)
    {
        UpdateNativeFrameTheme();
    }

    private void UpdateNativeFrameTheme()
    {
        if (!OperatingSystem.IsWindows() || IsClosed || !OperatingSystem.IsWindowsVersionAtLeast(10, build: 17763))
        {
            return;
        }

        IntPtr handle = TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
        if (handle == IntPtr.Zero)
        {
            return;
        }

        // Windows 10不会像Windows 11那样由Avalonia同步原生框主题；不设置时，
        // 最小化动画会露出系统浅色顶边，在暗色窗口中形成白线。
        int useDarkMode = (PlatformThemeVariant?)ActualThemeVariant == PlatformThemeVariant.Dark ? 1 : 0;
        int attribute = OperatingSystem.IsWindowsVersionAtLeast(10, build: 18985)
            ? DwmwaUseImmersiveDarkMode
            : DwmwaUseImmersiveDarkModeFallback;
        DwmSetWindowAttribute(handle, attribute, ref useDarkMode, sizeof(int));
    }

    private IntPtr OnLegacyWindowsWndProcHook(IntPtr hWnd, uint message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message != WmNcHitTest || !IsResizeGripVisible || !GetWindowRect(hWnd, out Win32Rect rect))
        {
            return IntPtr.Zero;
        }

        long lParamValue = lParam.ToInt64();
        int x = unchecked((short)(lParamValue & 0xFFFF));
        int y = unchecked((short)((lParamValue >> 16) & 0xFFFF));
        if (x < rect.Left || x >= rect.Right || y < rect.Top || y >= rect.Bottom)
        {
            return IntPtr.Zero;
        }

        int size = (int)Math.Ceiling(ResizeCornerGripThickness * RenderScaling);
        bool left = x < rect.Left + size;
        bool right = x >= rect.Right - size;
        bool top = y < rect.Top + size;
        bool bottom = y >= rect.Bottom - size;

        Win32Properties.Win32HitTestValue hitTest = default;
        if (top && left)
        {
            hitTest = Win32Properties.Win32HitTestValue.TopLeft;
        }
        else if (top && right)
        {
            hitTest = Win32Properties.Win32HitTestValue.TopRight;
        }
        else if (bottom && left)
        {
            hitTest = Win32Properties.Win32HitTestValue.BottomLeft;
        }
        else if (bottom && right)
        {
            hitTest = Win32Properties.Win32HitTestValue.BottomRight;
        }

        if (hitTest != default)
        {
            handled = true;
            return new IntPtr((int)hitTest);
        }

        return IntPtr.Zero;
    }

    private void UpdateMargins()
    {
        if (!UseCustomStyle())
        {
            return;
        }

        // 禁用缩放时不显示热区，避免出现缩放光标或绕过CanResize。
        IsResizeGripVisible = WindowState == WindowState.Normal && UseCustomChrome() && CanResize;
        ResizeGripThickness = UseCustomChrome() ? DefaultShadowWidth + 6 : 0;
        ResizeCornerGripThickness = UseCustomChrome() ? ResizeGripThickness + 6 : 0;

        if (WindowState != WindowState.Normal || !UseCustomChrome())
        {
            //非正常状态不显示阴影
            ShadowWidth = 0;
            ShadowThickness = default;
            CornerRadius = default;
        }
        else
        {
            ShadowWidth = DefaultShadowWidth;
            ShadowThickness = new Thickness(DefaultShadowWidth);
            CornerRadius = DefaultCornerRadius;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Win32Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }
}
