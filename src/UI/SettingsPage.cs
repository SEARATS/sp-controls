using Noesis;
using static UI.NativeUi;

namespace UI;

/// <summary>A draft belongs to one editor. Only Apply and OK notify its owner.</summary>
public abstract class SettingRow
{
    public string Label { get; }
    public string Help { get; }
    public bool Advanced { get; }
    protected SettingRow(string label, string help, bool advanced)
        => (Label, Help, Advanced) = (label, help, advanced);

    public abstract bool Dirty { get; }
    public abstract string DefaultText { get; }
    public abstract FrameworkElement Editor();
    internal virtual FrameworkElement Editor(Action edited) => Editor();
    public abstract void Reset();
    public abstract void Cancel();
    public abstract void Apply();
}

public sealed class SettingRow<T> : SettingRow
{
    private readonly Func<T, Action<T>, FrameworkElement> editor;
    private readonly Action<T> save;
    private readonly T initial;
    private T committed;
    public T Value { get; private set; }
    public override string DefaultText { get; }
    public override bool Dirty => !EqualityComparer<T>.Default.Equals(Value, committed);

    public SettingRow(string label, string help, T current, T defaultValue, Action<T> save,
        Func<T, Action<T>, FrameworkElement> editor, bool advanced = false, string? defaultText = null)
        : base(label, help, advanced)
    {
        committed = Value = current;
        initial = defaultValue;
        DefaultText = defaultText ?? defaultValue?.ToString() ?? "";
        this.editor = editor;
        this.save = save;
    }

    public override FrameworkElement Editor() => editor(Value, next => Value = next);
    internal override FrameworkElement Editor(Action edited) => editor(Value, next =>
    {
        Value = next;
        edited();
    });
    public override void Reset() => Value = initial;
    public override void Cancel() => Value = committed;
    public override void Apply()
    {
        if (!Dirty) return;
        save(Value);
        committed = Value;
    }
}

public static partial class NativeUi
{
    public static Grid NumberStepper(double value, double min, double max, double step,
        Action<double> changed, string unit = "")
    {
        if (!double.IsFinite(step) || step <= 0) throw new ArgumentOutOfRangeException(nameof(step));
        var box = Number(value, min, max, next => { value = next; changed(next); });
        box.Width = 78;
        void Move(int direction) => box.Text = Math.Clamp(value + direction * step, min, max)
            .ToString(System.Globalization.CultureInfo.CurrentCulture);
        var strip = Docked(box, (Dock.Left, Repeat("−", () => Move(-1))),
            (Dock.Right, Text("  " + unit)), (Dock.Right, Repeat("+", () => Move(1))));
        strip.HorizontalAlignment = HorizontalAlignment.Left;
        var grid = new Grid();
        grid.Children.Add(strip);
        return grid;
    }

    public static DockPanel ScrollingTabs(IReadOnlyList<string> titles, int current, Action<int> select,
        StylePack? style = null, bool secondary = false, Action<Button>? onTabCreated = null)
    {
        if (current < 0 || current >= titles.Count) throw new ArgumentOutOfRangeException(nameof(current));
        var pack = style ?? StylePack.Vanilla;
        var strip = new StackPanel { Orientation = Orientation.Horizontal };
        var view = new ScrollViewer { Content = strip, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled };
        var buttons = new List<Button>();
        void FocusTab(int index)
        {
            float start = 0;
            for (int i = 0; i < buttons.Count; i++)
            {
                if (pack == StylePack.Vanilla)
                    buttons[i].Background = StylePack.Paint(i == index ? pack.Selected : pack.Card);
                else
                {
                    buttons[i].Foreground = StylePack.Paint(i == index ? pack.Text : pack.Muted);
                    buttons[i].Background = StylePack.Paint(secondary
                        ? (i == index ? pack.Canvas : pack.Card)
                        : (i == index ? pack.Card : 0x2B3038));
                    buttons[i].BorderBrush = StylePack.Paint(secondary && i == index ? pack.Text : pack.Line);
                }
                if (i < index) start += buttons[i].ActualWidth + 4;
            }
            float end = start + buttons[index].ActualWidth + 4;
            if (start < view.HorizontalOffset) view.ScrollToHorizontalOffset(start);
            else if (end > view.HorizontalOffset + view.ViewportWidth)
                view.ScrollToHorizontalOffset(Math.Max(0, end - view.ViewportWidth));
        }
        for (int i = 0; i < titles.Count; i++)
        {
            int index = i;
            var tab = Button(titles[i], () => { current = index; FocusTab(index); select(index); });
            if (pack != StylePack.Vanilla)
            {
                tab.Template = secondary ? pack.SubTabFace : pack.TabFace;
                tab.FontSize = secondary ? 12 : 13;
                tab.Padding = secondary ? new Thickness(12, 4) : new Thickness(14, 6);
                tab.BorderThickness = secondary ? new Thickness(1) : new Thickness(1, 1, 1, 0);
            }
            onTabCreated?.Invoke(tab);
            buttons.Add(tab);
            strip.Children.Add(tab);
        }
        void Shift(int direction) => view.ScrollToHorizontalOffset(Math.Max(0, view.HorizontalOffset + direction * 140));
        var left = Repeat("◀", () => Shift(-1));
        var right = Repeat("▶", () => Shift(1));
        view.MouseWheel += (_, e) => { Shift(e.Delta > 0 ? -1 : 1); e.Handled = true; };
        void Layout()
        {
            left.Visibility = right.Visibility = strip.ActualWidth > view.ActualWidth +
                left.ActualWidth + right.ActualWidth ? Visibility.Visible : Visibility.Collapsed;
            FocusTab(current);
        }
        view.SizeChanged += (_, _) => Layout();
        view.Loaded += (_, _) => Layout();
        return Docked(view, (Dock.Left, left), (Dock.Right, right));
    }
}

public sealed class SettingsGroup(string title, params SettingRow[] rows)
{
    public string Title { get; } = title;
    public IReadOnlyList<SettingRow> Rows { get; } = rows;
}

public sealed class SettingsSection(string title, params SettingsGroup[] groups)
{
    public string Title { get; } = title;
    public IReadOnlyList<SettingsGroup> Groups { get; } = groups;
}

public static class SettingsPage
{
    public static Grid Create(StylePack style, IReadOnlyList<SettingsGroup> groups, Action? close = null)
    {
        return Workspace(style, new[] { new SettingsSection("", groups.ToArray()) }, close);
    }

    /// <summary>Switch between settings sections without committing drafts or losing the last tab.</summary>
    public static Grid Workspace(StylePack style, IReadOnlyList<SettingsSection> sections, Action? close = null)
    {
        return Build(style, sections, close, null, null, out _);
    }

    internal static Grid Build(StylePack style, IReadOnlyList<SettingsSection> sections, Action? close,
        Action? changed, Action<bool>? finish, out Action refresh)
    {
        if (sections.Count == 0 || sections.Any(s => s.Groups.Count == 0))
            throw new ArgumentException("Each workspace needs a section and each section needs a group.", nameof(sections));
        int section = 0;
        var active = new int[sections.Count];
        bool framed = style != StylePack.Vanilla;
        bool advanced = false;
        var rows = sections.SelectMany(s => s.Groups).SelectMany(group => group.Rows).ToArray();
        var body = Stack();
        var scroll = Scroll(body);
        var memory = new ScrollMemory<(int, int)>(scroll);
        var help = Text("");
        help.MinHeight = 42;
        var search = WithTooltip(Entry(""), "Search settings");
        search.Width = 160;
        var sectionButtons = new List<Button>();
        var tabs = Stack();
        var undo = WithTooltip(Button("↶", () => { }), "Revert edits on this tab");
        undo.Click += (_, _) =>
        {
            foreach (var row in sections[section].Groups.SelectMany(g => g.Rows)) row.Cancel();
            Refresh();
        };
        var more = Toggle("Advanced", false, value => { advanced = value; Refresh(); });
        void UpdateEdits()
        {
            changed?.Invoke();
            if (!framed) return;
            undo.Visibility = sections[section].Groups.Any(g => g.Rows.Any(row => row.Dirty))
                ? Visibility.Visible : Visibility.Collapsed;
            for (int i = 0; i < sectionButtons.Count; i++)
            {
                var name = sections[i].Title;
                sectionButtons[i].Content = (sections[i].Groups.Any(g => g.Rows.Any(row => row.Dirty)) ? "● " : "") + name;
            }
        }
        var groupBar = Stack();
        void SelectSection(int index)
        {
            section = index;
            var titles = sections[index].Groups.Select(group => group.Title).ToArray();
            groupBar.Children.Clear();
            if (!framed || sections.Count == 1 || titles.Length > 1)
                groupBar.Children.Add(ScrollingTabs(titles, active[index],
                    i => { active[index] = i; search.Text = ""; Refresh(); }, style, framed && sections.Count > 1));
            search.Text = "";
            Refresh();
        }
        if (sections.Count > 1)
            tabs.Children.Add(ScrollingTabs(sections.Select(s => s.Title).ToArray(), 0, SelectSection, style, onTabCreated: sectionButtons.Add));
        if (!framed || sections.Count == 1) tabs.Children.Add(groupBar);
        refresh = Refresh;
        void Refresh() => memory.Rebuild((section, string.IsNullOrWhiteSpace(search.Text) ? active[section] : -1), Populate);
        void Populate()
        {
            var groups = sections[section].Groups;
            body.Children.Clear();
            help.Text = "";
            UpdateEdits();
            string term = search.Text.Trim();
            foreach (var group in groups)
            {
                if (term.Length == 0 && group != groups[active[section]]) continue;
                var matches = group.Rows.Where(row => (advanced || !row.Advanced) &&
                    (row.Label + " " + row.Help).IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
                if (matches.Length == 0) continue;
                var heading = Text(group.Title.ToUpperInvariant());
                if (framed) heading.FontSize = 11;
                heading.Foreground = StylePack.Paint(style.Muted);
                heading.Margin = new Thickness(0, 8, 0, 6);
                body.Children.Add(heading);
                foreach (var row in matches)
                {
                    var reset = WithTooltip(Button("↺", () => { row.Reset(); Refresh(); }), "Restore default");
                    var hint = Text(framed ? "default: " + (row.DefaultText switch
                    {
                        "True" => "on", "False" => "off", _ => row.DefaultText
                    }) : "Default: " + row.DefaultText);
                    hint.Foreground = StylePack.Paint(style.Muted);
                    var editor = row.Editor(UpdateEdits);
                    var line = FormRow(row.Label, Docked(editor, (Dock.Right, reset), (Dock.Right, hint)), 210);
                    if (framed)
                    {
                        line.ColumnDefinitions[0].Width = new GridLength(0.46f, GridUnitType.Star);
                        line.ColumnDefinitions[2].Width = new GridLength(0.54f, GridUnitType.Star);
                        line.Margin = new Thickness(12, 3, 0, 3);
                        line.Background = StylePack.Paint(style.Card);
                        line.MouseEnter += (_, _) => line.Background = StylePack.Paint(0x343A42);
                        line.MouseLeave += (_, _) => line.Background = StylePack.Paint(style.Card);
                        if (string.IsNullOrEmpty(help.Text)) help.Text = row.Label + " — " + row.Help;
                    }
                    line.MouseEnter += (_, _) => help.Text = row.Label + " — " + row.Help;
                    body.Children.Add(style.Apply(line));
                    if (framed)
                    {
                        hint.FontSize = 11;
                        hint.Margin = new Thickness(0, 0, 6, 0);
                        reset.Width = 25;
                        reset.Padding = new Thickness(0);
                        reset.Foreground = StylePack.Paint(style.Muted);
                    }
                }
            }
            if (body.Children.Count == 0) body.Children.Add(style.Apply(Text("No matching settings")));
        }
        void Save()
        {
            if (finish != null) finish(true);
            else foreach (var row in rows) row.Apply();
            UpdateEdits();
        }
        void Cancel()
        {
            if (finish != null) finish(false);
            else foreach (var row in rows) row.Cancel();
            Refresh();
            close?.Invoke();
        }
        search.TextChanged += (_, _) => Refresh();
        var ok = Button("OK", () => { Save(); close?.Invoke(); }, true);
        if (framed)
        {
            var moreButton = Button("Show all settings", () => { });
            moreButton.Click += (_, _) =>
            {
                advanced = !advanced;
                moreButton.Content = advanced ? "Show fewer settings" : "Show all settings";
                Refresh();
            };
            moreButton.Background = StylePack.Paint(style.Selected);
            moreButton.Foreground = StylePack.Paint(style.Accent);
            var hint = Text("Search…");
            hint.Foreground = StylePack.Paint(style.Muted);
            hint.IsHitTestVisible = false;
            hint.Margin = new Thickness(8, 0, 0, 0);
            search.TextChanged += (_, _) => hint.Visibility = search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            search.Width = float.NaN;
            search.Background = StylePack.Paint(style.Field);
            var field = new Grid();
            field.Children.Add(search);
            field.Children.Add(hint);
            var frame = new Border { Child = field, BorderBrush = StylePack.Paint(style.Muted),
                BorderThickness = new Thickness(1), Width = 175 };
            var legend = Text("↺ = the default   ");
            legend.Foreground = StylePack.Paint(style.Muted);
            legend.HorizontalAlignment = HorizontalAlignment.Right;
            var actions = Wrap(undo, moreButton, Button("Cancel", Cancel), Button("Apply", Save), ok);
            ok.Foreground = StylePack.Paint(style.Muted);
            var controls = Docked(legend, (Dock.Left, frame), (Dock.Right, actions));
            help.Foreground = StylePack.Paint(0xC2C7CC);
            help.FontSize = 13;
            help.VerticalAlignment = VerticalAlignment.Top;
            var pane = new Border { Child = Scroll(help), Height = 102, Padding = new Thickness(10),
                CornerRadius = new CornerRadius(3), Background = StylePack.Paint(0x22262C),
                BorderBrush = StylePack.Paint(style.Line), BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 8, 0, 10) };
            var surface = new Border { Child = sections.Count > 1 ? Docked(scroll, (Dock.Top, groupBar)) : scroll,
                Background = StylePack.Paint(style.Card), BorderBrush = StylePack.Paint(style.Line),
                BorderThickness = new Thickness(1), Padding = new Thickness(12, 10) };
            groupBar.Margin = new Thickness(0, 0, 0, 6);
            var result = FillPanel("SettingsPage", 10, tabs, surface, Stack(pane, controls));
            result.Background = StylePack.Paint(style.Canvas);
            SelectSection(0);
            return result;
        }
        var footer = Stack(Card(help), Wrap(Text("Search "), search, more, Button("Cancel", Cancel),
            Button("Apply", Save), ok));
        var page = FillPanel("SettingsPage", 10, tabs, scroll, footer);
        style.Apply(footer);
        ok.Foreground = StylePack.Paint(style.Accent);
        ok.Background = StylePack.Paint(style.Selected);
        page.Background = StylePack.Paint(style.PanelColor);
        SelectSection(0);
        return page;
    }
}
