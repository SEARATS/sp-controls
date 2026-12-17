using System;
using System.Security;
using Noesis;

namespace UI;

// Shared by source-package consumers and the Controls DLL.
public static partial class NativeUi
{
    // These controls also live inside expanders and custom tab presenters, where
    // inherited text color can fall back to black despite the game's dark theme.

    public static Brush TextBrush { get; } = new SolidColorBrush(Color.FromRgb(208, 210, 214));
    public const float DefaultTextPadding = 6;

    public const float ControlHeight = 32;
    public const float ControlGap = 8;
    private const string LabelInset = "SP.Controls.LabelPadding";
    private const string ControlInset = "SP.Controls.ControlPadding";
    private static readonly Thickness DefaultControlPadding = new(12, 6);

    /// <summary>Nested panels inherit the nearest spacing resources. Explicit control padding wins.</summary>
    public static T WithSpacing<T>(T panel, float horizontal, float vertical = 6) where T : FrameworkElement
    {
        if (!float.IsFinite(horizontal) || horizontal < 0) throw new ArgumentOutOfRangeException(nameof(horizontal));
        if (!float.IsFinite(vertical) || vertical < 0) throw new ArgumentOutOfRangeException(nameof(vertical));
        panel.Resources[LabelInset] = new Thickness(horizontal, 0);
        panel.Resources[ControlInset] = new Thickness(horizontal, vertical);
        return panel;
    }

    private static void InheritPadding(FrameworkElement element, DependencyProperty property, string key, Thickness fallback)
    {
        element.SetValue(property, fallback);
        // Wait for attachment so even controls created before their parent see its resources.
        element.Loaded += (_, _) =>
        {
            if (fallback.Equals(element.GetValue(property)) && element.TryFindResource(key) is Thickness)
                element.SetResourceReference(property, key);
        };
    }

    private static T Spaced<T>(T control) where T : Control
    {
        InheritPadding(control, Control.PaddingProperty, ControlInset, DefaultControlPadding);
        return control;
    }

    // Keep the one-argument overload for compiled consumers and method groups.
    public static TextBlock Text(string text)
    {
        var label = Text(text, DefaultTextPadding);
        InheritPadding(label, TextBlock.PaddingProperty, LabelInset, label.Padding);
        return label;
    }

    /// <summary>Use zero when a surrounding card or cell already supplies its own inset.</summary>
    public static TextBlock Text(string text, float horizontalPadding) => new()
    {
        Padding = new Thickness(horizontalPadding, 0),
        Text = text, Foreground = TextBrush, FontSize = 12, TextWrapping = TextWrapping.Wrap,
        VerticalAlignment = VerticalAlignment.Center,
    };

    public static FrameworkElement? Find(DependencyObject parent, string name)
    {
        if (parent is FrameworkElement element && element.Name == name) return element;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            if (Find(VisualTreeHelper.GetChild(parent, i), name) is { } found) return found;
        return null;
    }

    public static StackPanel Labelled(string label, FrameworkElement control)
    {
        var stack = new StackPanel();
        stack.Children.Add(Text(label));
        stack.Children.Add(control);
        return stack;
    }

    public static Grid CapacityMeters(FrameworkElement action,
        params (string Label, ProgressBar Bar, TextBlock Value)[] meters)
    {
        if (meters.Length < 2) throw new ArgumentException("An action needs at least two meter rows.", nameof(meters));
        var grid = new Grid();
        foreach (var width in new[] { GridLength.Auto, new GridLength(10), new GridLength(1, GridUnitType.Star), new GridLength(10), GridLength.Auto })
            grid.ColumnDefinitions.Add(new() { Width = width });
        for (int i = 0; i < meters.Length; i++)
        {
            if (i > 0) grid.RowDefinitions.Add(new() { Height = new GridLength(i == 1 ? 5 : 2.5f) });
            grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
            var (label, bar, value) = meters[i];
            var title = Text(label);
            Grid.SetRow(title, i * 2);
            grid.Children.Add(title);
            var meter = new Grid();
            value.HorizontalAlignment = HorizontalAlignment.Center;
            meter.Children.Add(bar);
            meter.Children.Add(value);
            Grid.SetRow(meter, i * 2);
            Grid.SetColumn(meter, 2);
            Grid.SetColumnSpan(meter, i == 0 ? 3 : 1);
            grid.Children.Add(meter);
        }
        action.Margin = new Thickness(0);
        Grid.SetRow(action, 2);
        Grid.SetRowSpan(action, Math.Max(1, meters.Length * 2 - 3));
        Grid.SetColumn(action, 4);
        grid.Children.Add(action);
        return grid;
    }

    public static Button Button(string label, Action action, bool primary = false)
    {
        var button = new Button
        {
            Content = label, FontSize = 12,
            Margin = new Thickness(2, 0, 2, 0), HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
        };
        if (primary) button.Foreground = new SolidColorBrush(Color.FromRgb(213, 168, 118));
        button.Click += (_, _) => action();
        return Spaced(button);
    }

    public static GridViewColumn TextColumn(string header, string property, float width) =>
        TextColumn(header, property, width, StylePack.Vanilla);

    public static GridViewColumn TextColumn(string header, string property, float width, StylePack style) =>
        Column(header, width, $"<TextBlock Text=\"{{Binding {SecurityElement.Escape(property)}}}\" Foreground=\"#{style.Text:X6}\" Margin=\"4,2\" VerticalAlignment=\"Center\"/>");

    public static GridViewColumn NumericColumn(string header, string property, float width) =>
        NumericColumn(header, property, width, StylePack.Vanilla);

    public static GridViewColumn NumericColumn(string header, string property, float width, StylePack style) =>
        Column(header, width, $"<TextBlock Text=\"{{Binding {SecurityElement.Escape(property)}}}\" Foreground=\"#{style.Text:X6}\" TextAlignment=\"Right\" Margin=\"4,2,8,2\" VerticalAlignment=\"Center\"/>");

    /// <summary>Compact inventory-style rows with subtle rules and optional summary shading.</summary>
    public static void UseLedgerRows(ListView table, string summaryProperty) =>
        UseLedgerRows(table, summaryProperty, StylePack.Vanilla);

    public static void UseLedgerRows(ListView table, string summaryProperty, StylePack style)
    {
        string ColorOf(int value, string fallback) => style == StylePack.Vanilla ? fallback : $"#{value:X6}";
        table.ItemContainerStyle = FromXaml<Style>($$"""
            <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ListViewItem">
                <Setter Property="HorizontalContentAlignment" Value="Stretch"/>
                <Setter Property="VerticalContentAlignment" Value="Center"/>
                <Setter Property="Background" Value="{{ColorOf(style.PanelColor, "#292C30")}}"/>
                <Setter Property="Template">
                    <Setter.Value><ControlTemplate TargetType="ListViewItem">
                        <Border x:Name="Row" Background="{TemplateBinding Background}" BorderBrush="{{ColorOf(style.Line, "#3B3E41")}}"
                                BorderThickness="0,0,0,1" Padding="0,3" MinHeight="25">
                            <GridViewRowPresenter Content="{TemplateBinding Content}" Columns="{TemplateBinding GridView.ColumnCollection}"
                                                  VerticalAlignment="Center"/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Row" Property="Background" Value="{{ColorOf(style.Line, "#393D41")}}"/></Trigger>
                            <Trigger Property="IsSelected" Value="True"><Setter TargetName="Row" Property="Background" Value="{{ColorOf(style.Selected, "#54403F")}}"/></Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate></Setter.Value>
                </Setter>
                <Style.Triggers>
                    <DataTrigger Binding="{Binding {{SecurityElement.Escape(summaryProperty)}}}" Value="True">
                        <Setter Property="Background" Value="{{ColorOf(style.Card, "#2E3135")}}"/>
                    </DataTrigger>
                </Style.Triggers>
            </Style>
            """);
    }

    public static GridViewColumn ContentColumn(string header, string property, float width) =>
        Column(header, width, $"<ContentControl Content=\"{{Binding {SecurityElement.Escape(property)}}}\" HorizontalAlignment=\"Left\"/>");

    public static GridViewColumn CheckColumn(string header, string property, float width) =>
        Column(header, width, $"<CheckBox IsChecked=\"{{Binding {SecurityElement.Escape(property)}, Mode=TwoWay}}\" HorizontalAlignment=\"Center\" VerticalAlignment=\"Center\"/>");

    public static GridViewColumn ProgressColumn(string header, string property, float width) =>
        Column(header, width, $"<ProgressBar Value=\"{{Binding {SecurityElement.Escape(property)}}}\" Maximum=\"100\" Height=\"14\" Margin=\"4,2\" VerticalAlignment=\"Center\"/>");

    public static ListView Table(string name, params GridViewColumn[] columns)
    {
        var view = new GridView();
        foreach (var column in columns) view.Columns.Add(column);
        return new ListView { Name = name, View = view, HorizontalContentAlignment = HorizontalAlignment.Stretch };
    }

    public static SeapowerUI.Window Window(string name, string title, FrameworkElement content,
        float width = 760, float height = 480, float minWidth = 600, float minHeight = 300)
    {
        var window = new SeapowerUI.Window
        {
            Name = name, Header = title, Content = content, Width = width, Height = height,
            MinWidth = minWidth, MinHeight = minHeight, HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top, Draggable = true, CanResize = true, X = 40, Y = 60,
        };
        window.DataContext = window;
        window.Loaded += (_, _) =>
        {
            // Constrain the outer panel. Tables inside it own their scrolling.
            DependencyObject parent = content;
            while (parent != null && parent is not ScrollViewer) parent = VisualTreeHelper.GetParent(parent);
            if (parent is not ScrollViewer scroll) return;
            scroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
            scroll.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            scroll.VerticalContentAlignment = VerticalAlignment.Stretch;
        };
        return window;
    }

    private static GridViewColumn Column(string header, float width, string template) => new()
    {
        Header = Text(header), Width = width,
        CellTemplate = (DataTemplate)GUI.ParseXaml(
            $"<DataTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">{template}</DataTemplate>"),
    };
}
