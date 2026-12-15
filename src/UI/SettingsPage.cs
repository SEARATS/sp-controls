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
        StylePack? style = null)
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
                buttons[i].Background = StylePack.Paint(i == index ? pack.Selected : pack.Card);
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
        return pack.Apply(Docked(view, (Dock.Left, left), (Dock.Right, right)));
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
        if (sections.Count == 0 || sections.Any(s => s.Groups.Count == 0))
            throw new ArgumentException("Each workspace needs a section and each section needs a group.", nameof(sections));
        int section = 0;
        var active = new int[sections.Count];
        bool advanced = false;
        var rows = sections.SelectMany(s => s.Groups).SelectMany(group => group.Rows).ToArray();
        var body = Stack();
        var help = Text("");
        help.MinHeight = 42;
        var search = WithTooltip(Entry(""), "Search settings");
        search.Width = 160;
        var more = Toggle("Advanced", false, value => { advanced = value; Refresh(); });
        var tabs = Stack();
        var groupBar = Stack();
        void SelectSection(int index)
        {
            section = index;
            var titles = sections[index].Groups.Select(group => group.Title).ToArray();
            groupBar.Children.Clear();
            groupBar.Children.Add(ScrollingTabs(titles, active[index],
                i => { active[index] = i; search.Text = ""; Refresh(); }, style));
            search.Text = "";
            Refresh();
        }
        if (sections.Count > 1)
            tabs.Children.Add(ScrollingTabs(sections.Select(s => s.Title).ToArray(), 0, SelectSection, style));
        tabs.Children.Add(groupBar);
        void Refresh()
        {
            var groups = sections[section].Groups;
            body.Children.Clear();
            help.Text = "";
            string term = search.Text.Trim();
            foreach (var group in groups)
            {
                if (term.Length == 0 && group != groups[active[section]]) continue;
                var matches = group.Rows.Where(row => (advanced || !row.Advanced) &&
                    (row.Label + " " + row.Help).IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
                if (matches.Length == 0) continue;
                var heading = Text(group.Title.ToUpperInvariant());
                heading.Foreground = StylePack.Paint(style.Muted);
                heading.Margin = new Thickness(0, 8, 0, 6);
                body.Children.Add(heading);
                foreach (var row in matches)
                {
                    var reset = WithTooltip(Button("↺", () => { row.Reset(); Refresh(); }), "Restore default");
                    var hint = Text("Default: " + row.DefaultText);
                    hint.Foreground = StylePack.Paint(style.Muted);
                    var line = FormRow(row.Label, Docked(row.Editor(), (Dock.Right, reset), (Dock.Right, hint)), 210);
                    line.MouseEnter += (_, _) => help.Text = row.Label + " — " + row.Help;
                    body.Children.Add(style.Apply(line));
                }
            }
            if (body.Children.Count == 0) body.Children.Add(style.Apply(Text("No matching settings")));
        }
        void Save() { foreach (var row in rows) row.Apply(); }
        void Cancel() { foreach (var row in rows) row.Cancel(); Refresh(); close?.Invoke(); }
        search.TextChanged += (_, _) => Refresh();
        var ok = Button("OK", () => { Save(); close?.Invoke(); }, true);
        var footer = Stack(Card(help), Wrap(Text("Search "), search, more, Button("Cancel", Cancel),
            Button("Apply", Save), ok));
        var page = FillPanel("SettingsPage", 10, tabs, Scroll(body), footer);
        style.Apply(footer);
        ok.Foreground = StylePack.Paint(style.Accent);
        ok.Background = StylePack.Paint(style.Selected);
        page.Background = StylePack.Paint(style.PanelColor);
        SelectSection(0);
        return page;
    }
}
