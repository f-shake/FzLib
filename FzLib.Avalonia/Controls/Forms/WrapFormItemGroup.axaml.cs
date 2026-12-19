using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using FzLib.Avalonia.Controls;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace FzLib.Avalonia.Controls;

public partial class WrapFormItemGroup : WrapPanel
{
    public static readonly StyledProperty<double> HorizontalSpacingProperty =
        AvaloniaProperty.Register<WrapFormItemGroup, double>(nameof(HorizontalSpacing), 16);

    public static readonly StyledProperty<Thickness> ItemMarginProperty =
            AvaloniaProperty.Register<WrapFormItemGroup, Thickness>(
            nameof(ItemMargin), new Thickness(0, 0, 16, 8));

    public static readonly StyledProperty<double> LabelWidthProperty =
        FormItem.LabelWidthProperty.AddOwner<WrapFormItemGroup>();

        public static readonly StyledProperty<double> VerticalSpacingProperty =
        AvaloniaProperty.Register<WrapFormItemGroup, double>(nameof(VerticalSpacing), 8);

        private readonly ConditionalWeakTable<Control, MarginState> marginStates = new();

    public WrapFormItemGroup()
    {
        InitializeComponent();
    }

    public double HorizontalSpacing
    {
        get => GetValue(HorizontalSpacingProperty);
        set => SetValue(HorizontalSpacingProperty, value);
    }

    public Thickness ItemMargin
    {
        get => GetValue(ItemMarginProperty);
        set => SetValue(ItemMarginProperty, value);
    }

    public double LabelWidth
    {
        get => GetValue(LabelWidthProperty);
        set => SetValue(LabelWidthProperty, value);
    }
    public new Orientation Orientation
    {
        get => base.Orientation;
        set => throw new Exception("不支持修改Orientation");
    }

    public double VerticalSpacing
    {
        get => GetValue(VerticalSpacingProperty);
        set => SetValue(VerticalSpacingProperty, value);
    }
    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        CalculatePositions();
    }

        protected override void OnSizeChanged(SizeChangedEventArgs e)
        {
            base.OnSizeChanged(e);
            CalculatePositions();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == HorizontalSpacingProperty ||
                change.Property == VerticalSpacingProperty ||
                change.Property == ItemMarginProperty)
            {
                if (IsLoaded)
                {
                    CalculatePositions();
                }
            }
        }

        private void CalculatePositions()
        {
            double panelWidth = Bounds.Width;
            double x = 0; //当前行最右侧的坐标
            bool useItemMargin = IsSet(ItemMarginProperty);
            Thickness horizontalSpacing = useItemMargin
                ? new Thickness(ItemMargin.Left, 0, ItemMargin.Right, 0)
                : new Thickness(0, 0, HorizontalSpacing, 0);

            List<List<Control>> controlsPerRow = new List<List<Control>>()
        {
            new List<Control>()
        };
        foreach (Control child in Children)
        {
            MarginState state = GetMarginState(child);
            // Bounds不含Margin，换行判断必须按WrapPanel实际占用的宽度计算。
            double controlWidth = child.Bounds.Width +
                state.Original.Left + state.Original.Right +
                horizontalSpacing.Left + horizontalSpacing.Right;

            if (controlWidth + x > panelWidth)
            {
                // 如果当前位置超过了面板宽度，则移到下一行
                x = 0;
                controlsPerRow.Add(new List<Control>());
            }

            x += controlWidth; //右侧坐标增加
            controlsPerRow[^1].Add(child);
        }

        //根据统计情况，为所有控件设置右边距，为最后一行以外的控件设置下边距
        for (int i = 0; i < controlsPerRow.Count; i++)
        {
            foreach (var control in controlsPerRow[i])
            {
                MarginState state = GetMarginState(control);
                Thickness spacing = useItemMargin
                    ? ItemMargin
                    : new Thickness(0, 0, HorizontalSpacing,
                        i == controlsPerRow.Count - 1 ? 0 : VerticalSpacing);
                state.Applied = new Thickness(
                    state.Original.Left + spacing.Left,
                    state.Original.Top + spacing.Top,
                    state.Original.Right + spacing.Right,
                    state.Original.Bottom + spacing.Bottom);
                control.Margin = state.Applied;
            }
        }
        }

        private MarginState GetMarginState(Control control)
        {
            MarginState state = marginStates.GetValue(control, static c => new MarginState(c.Margin));
            if (state.Applied != control.Margin)
            {
                // 外部修改了Margin时把它作为新的原始值，避免继续套用旧值。
                state.Original = control.Margin;
                state.Applied = control.Margin;
            }
            return state;
        }

        private sealed class MarginState
        {
            public MarginState(Thickness margin)
            {
                Original = margin;
                Applied = margin;
            }

            public Thickness Original { get; set; }

            public Thickness Applied { get; set; }
        }
    }
