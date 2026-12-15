using System;
using Noesis;

namespace UI;

public static partial class NativeUi
{
    public static UniformGrid Columns(int count, params FrameworkElement[] children)
    {
        if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
        var grid = new UniformGrid { Columns = count };
        foreach (var child in children) grid.Children.Add(child);
        return grid;
    }

    // Keep file selection policy and dialogs in the caller.
    public static Grid BrowseField(TextBox path, Action browse)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        grid.Children.Add(path);
        var button = Button("...", browse);
        Grid.SetColumn(button, 1);
        grid.Children.Add(button);
        return grid;
    }

    public static StackPanel Stack(params FrameworkElement[] children)
    {
        var panel = new StackPanel();
        foreach (var child in children) panel.Children.Add(child);
        return panel;
    }

    public static Grid FillPanel(string name, float margin, FrameworkElement? header, FrameworkElement body,
        FrameworkElement? footer = null, float minimumBodyHeight = 0)
    {
        var grid = new Grid { Name = name, Margin = new Thickness(margin) };
        if (header != null)
        {
            grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
            grid.Children.Add(header);
        }
        Grid.SetRow(body, grid.RowDefinitions.Count);
        grid.RowDefinitions.Add(new() { Height = new GridLength(1, GridUnitType.Star), MinHeight = minimumBodyHeight });
        grid.Children.Add(body);
        if (footer != null)
        {
            Grid.SetRow(footer, grid.RowDefinitions.Count);
            grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
            grid.Children.Add(footer);
        }
        return grid;
    }

    public static Grid FormRow(string label, FrameworkElement editor, float labelWidth = 180)
    {
        var grid = new Grid { Margin = new Thickness(0, 4, 0, 4) };
        grid.ColumnDefinitions.Add(new() { Width = new GridLength(labelWidth) });
        grid.ColumnDefinitions.Add(new() { Width = new GridLength(10) });
        grid.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) });
        grid.Children.Add(Text(label));
        Grid.SetColumn(editor, 2);
        grid.Children.Add(editor);
        return grid;
    }

    public static ScrollViewer Scroll(FrameworkElement content) => new()
    {
        Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        HorizontalContentAlignment = HorizontalAlignment.Stretch,
    };

    public static Border Card(FrameworkElement content) => new()
    {
        Child = content, Padding = new Thickness(12), BorderThickness = new Thickness(1),
        BorderBrush = new SolidColorBrush(Color.FromRgb(59, 62, 67)),
        Background = new SolidColorBrush(Color.FromRgb(36, 38, 41)),
    };

    public static FrameworkElement EventRow(string timestamp, string title, string detail)
    {
        TextBlock headline = Text(title);
        headline.FontWeight = FontWeights.SemiBold;
        StackPanel content = Stack(Text(timestamp));
        if (!string.IsNullOrWhiteSpace(title)) content.Children.Add(headline);
        if (!string.IsNullOrWhiteSpace(detail)) content.Children.Add(Text(detail));
        Border row = Card(content);
        row.Padding = new Thickness(8, 5);
        row.Margin = new Thickness(0, 0, 0, 3);
        return row;
    }

    public static Expander Section(string title, FrameworkElement content, bool expanded = true) => new()
    {
        Header = title, Content = content, IsExpanded = expanded,
        Margin = new Thickness(0, 4, 0, 4), HorizontalContentAlignment = HorizontalAlignment.Stretch,
    };

    // Keep native TabItem selection, keyboard navigation and wrapping. Only the header changes.
    private static class TabChrome
    {
        internal static readonly ControlTemplate Header = FromXaml<ControlTemplate>("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="TabItem">
                <Border x:Name="Face" Background="#232528" BorderBrush="#3F4147" BorderThickness="1,1,1,0"
                        CornerRadius="3,3,0,0" Margin="0,2,2,0" MinHeight="32">
                    <Grid>
                        <Border x:Name="Accent" Height="2" VerticalAlignment="Bottom" Background="Transparent"/>
                        <TextBlock x:Name="Title" Text="{TemplateBinding Header}" Foreground="#AEB4BB"
                                   Margin="12,6,12,6" VerticalAlignment="Center" HorizontalAlignment="Center"/>
                    </Grid>
                </Border>
                <ControlTemplate.Triggers>
                    <Trigger Property="IsMouseOver" Value="True">
                        <Setter TargetName="Face" Property="Background" Value="#393D40"/>
                        <Setter TargetName="Title" Property="Foreground" Value="#F1F2F3"/>
                    </Trigger>
                    <Trigger Property="IsSelected" Value="True">
                        <Setter TargetName="Face" Property="Background" Value="#2B2D31"/>
                        <Setter TargetName="Accent" Property="Background" Value="#D5A876"/>
                        <Setter TargetName="Title" Property="Foreground" Value="#D7D7D7"/>
                    </Trigger>
                    <Trigger Property="IsKeyboardFocused" Value="True">
                        <Setter TargetName="Face" Property="BorderBrush" Value="#D0D2D6"/>
                    </Trigger>
                    <Trigger Property="IsEnabled" Value="False">
                        <Setter TargetName="Face" Property="Opacity" Value="0.5"/>
                    </Trigger>
                </ControlTemplate.Triggers>
            </ControlTemplate>
            """);
    }

    public static TabItem Tab(string title, FrameworkElement? content = null, StylePack? style = null)
    {
        var tab = new TabItem { Header = title, Content = content };
        if (style == null || style == StylePack.Vanilla) tab.Template = TabChrome.Header;
        return tab;
    }

    public static TabControl Tabs(params (string Title, FrameworkElement Content)[] pages) =>
        StyledTabs(StylePack.Vanilla, pages);

    internal static TabControl StyledTabs(StylePack style, params (string Title, FrameworkElement Content)[] pages)
    {
        var tabs = new TabControl
        {
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
        };
        foreach (var (title, content) in pages) tabs.Items.Add(Tab(title, content, style));
        tabs.SelectedIndex = pages.Length > 0 ? 0 : -1;
        return tabs;
    }

    public static Grid Split(FrameworkElement first, FrameworkElement second, bool vertical = false, float firstWeight = 1, float secondWeight = 2)
    {
        if (!float.IsFinite(firstWeight) || !float.IsFinite(secondWeight) || firstWeight <= 0 || secondWeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(firstWeight));
        var grid = new Grid();
        var splitter = new GridSplitter
        {
            HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch,
            ResizeDirection = vertical ? GridResizeDirection.Rows : GridResizeDirection.Columns,
            ResizeBehavior = GridResizeBehavior.PreviousAndNext,
        };
        foreach (var size in new[] { new GridLength(firstWeight, GridUnitType.Star), new GridLength(6), new GridLength(secondWeight, GridUnitType.Star) })
        {
            if (vertical) grid.RowDefinitions.Add(new() { Height = size });
            else grid.ColumnDefinitions.Add(new() { Width = size });
        }
        if (vertical) { Grid.SetRow(splitter, 1); Grid.SetRow(second, 2); }
        else { Grid.SetColumn(splitter, 1); Grid.SetColumn(second, 2); }
        grid.Children.Add(first);
        grid.Children.Add(splitter);
        grid.Children.Add(second);
        return grid;
    }

    public static TreeViewItem Branch(string label, object? value = null, params TreeViewItem[] children)
    {
        var item = new TreeViewItem { Header = label, Tag = value };
        foreach (var child in children) item.Items.Add(child);
        return item;
    }

    public static TreeView Tree(params TreeViewItem[] roots)
    {
        var tree = new TreeView();
        foreach (var root in roots) tree.Items.Add(root);
        return tree;
    }

    public static ListBox List(params object[] items)
    {
        var list = new ListBox { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        foreach (var item in items) list.Items.Add(item);
        return list;
    }

    public static Grid CollectionEditor(ListBox list, Action add, Action<object> remove)
    {
        var grid = new Grid();
        grid.RowDefinitions.Add(new() { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.Children.Add(list);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        var removeButton = Button("Remove", () => { if (list.SelectedItem is { } item) remove(item); });
        removeButton.IsEnabled = list.SelectedItem != null;
        list.SelectionChanged += (_, _) => removeButton.IsEnabled = list.SelectedItem != null;
        buttons.Children.Add(Button("Add", add));
        buttons.Children.Add(removeButton);
        Grid.SetRow(buttons, 1);
        grid.Children.Add(buttons);
        return grid;
    }

    public static WrapPanel Wrap(params FrameworkElement[] children)
    {
        var panel = new WrapPanel();
        foreach (var child in children) panel.Children.Add(child);
        return panel;
    }

    // Keep the hint outside TextBox.Text so it never participates in filtering.
    public static Grid SearchField(TextBox search, string placeholder = "Search…", StylePack? style = null)
    {
        var field = new Grid();
        field.Children.Add(search);
        if (style == null || style == StylePack.Vanilla)
        {
            search.Placeholder = placeholder;
            return field;
        }
        // Custom palettes supply their own muted hint color.
        search.Placeholder = "";
        var hint = Text(placeholder, 0);
        hint.Foreground = StylePack.Paint((style ?? StylePack.Vanilla).Muted);
        hint.IsHitTestVisible = false;
        Bind(hint, TextBlock.PaddingProperty, nameof(search.Padding), search);
        void UpdateHint() => hint.Visibility = string.IsNullOrEmpty(search.Text)
            ? Visibility.Visible : Visibility.Collapsed;
        UpdateHint();
        search.TextChanged += (_, _) => UpdateHint();
        field.Children.Add(hint);
        return field;
    }

    public static DockPanel ActionFooter(FrameworkElement leading, params FrameworkElement[] buttons)
    {
        const float halfGap = ControlGap / 2;
        foreach (var item in buttons)
        {
            item.Margin = new Thickness(halfGap);
            item.VerticalAlignment = VerticalAlignment.Center;
            if (item is Button button)
            {
                button.MinHeight = Math.Max(button.MinHeight, ControlHeight);
                if (float.IsNaN(button.Width)) button.MinWidth = Math.Max(button.MinWidth, 72);
            }
        }
        var actions = Wrap(buttons);
        actions.HorizontalAlignment = HorizontalAlignment.Right;
        actions.Margin = new Thickness(halfGap, -halfGap, -halfGap, -halfGap);
        leading.VerticalAlignment = VerticalAlignment.Center;
        var footer = Docked(actions, (Dock.Left, leading));
        footer.Margin = new Thickness(12, 10);
        return footer;
    }

    public static Grid SearchBar(TextBox search, params FrameworkElement[] filters)
    {
        var grid = new Grid();
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.Children.Add(SearchField(search, string.IsNullOrEmpty(search.Placeholder) ? "Search…" : search.Placeholder));
        if (filters.Length == 0) return grid;
        var options = Wrap(filters);
        options.Margin = new Thickness(0, 5, 0, 5);
        Grid.SetRow(options, 1);
        grid.Children.Add(options);
        return grid;
    }

    public static MenuItem MenuAction(string label, Action execute, bool enabled = true)
    {
        var item = new MenuItem { Header = label, IsEnabled = enabled };
        item.Click += (_, _) => execute();
        return item;
    }

    public static ContextMenu Menu(params MenuItem[] items)
    {
        var menu = new ContextMenu();
        foreach (var item in items) menu.Items.Add(item);
        return menu;
    }

    public static Image Picture(ImageSource source, float height = 120) => new()
    {
        Source = source, Height = height, Stretch = Stretch.Uniform,
    };

    public static T? Find<T>(DependencyObject root, Func<T, bool>? predicate = null) where T : FrameworkElement
    {
        if (root is T match && (predicate == null || predicate(match))) return match;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            if (Find(VisualTreeHelper.GetChild(root, i), predicate) is { } found) return found;
        return null;
    }
}
