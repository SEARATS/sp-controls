using Noesis;
using static UI.NativeUi;
using PageFactory = System.Func<int[], float, System.Action, System.Action<bool>, System.Action,
    (Noesis.Grid View, System.Func<bool> Dirty, System.Action<bool> Finish)>;
using StatusSource = System.Func<(string Title, string Value, int Level, string Detail)[]>;

namespace UI;

// UI-thread only. The source package is compiled independently into each mod.
// Only BCL contracts and the game's Noesis types may cross this boundary.
internal static class ModRegistry<T> where T : Delegate
{
    internal static (string Id, string Title, int Order, Func<bool> Enabled, T Factory)[] Read(string key)
        => AppDomain.CurrentDomain.GetData(key) as (string, string, int, Func<bool>, T)[] ?? [];

    internal static IDisposable Add(string key, string id, string title, int order, Func<bool>? enabled, T factory)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Provide a unique mod ID.", nameof(id));
        var next = Read(key).Where(x => x.Id != id).ToList();
        next.Add((id, title, order, enabled ?? (() => true), factory));
        AppDomain.CurrentDomain.SetData(key, next.OrderBy(x => x.Order).ThenBy(x => x.Id, StringComparer.Ordinal).ToArray());
        return new Registration(() => AppDomain.CurrentDomain.SetData(key,
            Read(key).Where(x => x.Id != id || !ReferenceEquals(x.Factory, factory)).ToArray()));
    }

    private sealed class Registration(Action remove) : IDisposable
    {
        public void Dispose() => remove();
    }
}

public static class SettingsHub
{
    private const string Key = "sp.controls.settings.v1";

    public static IDisposable Register(string id, string title, Func<SettingsSection[]> sections,
        int order = 0, Func<bool>? enabled = null)
        => ModRegistry<PageFactory>.Add(Key, id, title, order, enabled, (colors, size, changed, finish, close) =>
        {
            var style = colors.Length == 0 ? StylePack.Vanilla : new StylePack("Shared", colors[0],
                colors[1], colors[2], colors[3], colors[4], colors[5], colors[6], colors[7], colors[8], colors[9], size);
            var content = sections();
            var rows = content.SelectMany(s => s.Groups).SelectMany(g => g.Rows).ToArray();
            var view = SettingsPage.Build(style, content, close, changed, finish, out var refresh);
            return (view, () => rows.Any(r => r.Dirty), apply =>
            {
                foreach (var row in rows)
                    if (apply) row.Apply(); else row.Cancel();
                refresh();
            });
        });

    public static Grid Create(StylePack style, Action? close = null, FrameworkElement? tools = null,
        Action<string>? selected = null, Func<string, string?>? icon = null)
    {
        var mods = ModRegistry<PageFactory>.Read(Key).Where(m => m.Enabled()).ToArray();
        var root = new Grid();
        if (mods.Length == 0)
        {
            root.Children.Add(style.Apply(Text("No active settings providers")));
            return root;
        }
        int[] colors = style == StylePack.Vanilla ? [] : [style.Canvas, style.PanelColor, style.Card,
            style.Field, style.Line, style.Text, style.Muted, style.Accent, style.Selected, style.Check];
        var views = new Grid();
        var tabs = new List<Button>();
        var pages = new List<(Grid View, Func<bool> Dirty, Action<bool> Finish)>();
        void Changed()
        {
            for (int i = 0; i < pages.Count; i++)
                tabs[i].Content = (pages[i].Dirty() ? "● " : "") + mods[i].Title;
        }
        void Finish(bool apply)
        {
            foreach (var page in pages) page.Finish(apply);
            Changed();
        }
        void Select(int index)
        {
            for (int i = 0; i < pages.Count; i++)
                pages[i].View.Visibility = i == index ? Visibility.Visible : Visibility.Collapsed;
            selected?.Invoke(mods[index].Id);
        }
        var bar = ScrollingTabs(mods.Select(m => m.Title).ToArray(), 0, Select, style, true, tabs.Add);
        if (style != StylePack.Vanilla)
        {
            for (int i = 0; i < tabs.Count; i++)
            {
                var button = tabs[i];
                button.FontSize = 13;
                button.Padding = new Thickness(9, 5);
                if (icon?.Invoke(mods[i].Id) is string geometry)
                    button.Template = StylePack.IconTab(geometry);
            }
        }
        foreach (var mod in mods)
        {
            var page = mod.Factory(colors, style.Size, Changed, Finish, () => close?.Invoke());
            pages.Add(page);
            views.Children.Add(page.View);
        }
        Select(0);
        Changed();
        var header = tools == null ? bar : Docked(bar, (Dock.Right, tools));
        header.Margin = new Thickness(12, 14, 12, 0);
        root.Children.Add(Docked(views, (Dock.Top, header)));
        return root;
    }
}

public enum StatusLevel { Normal, Ready, Busy, Warning, Unavailable }

public sealed class StatusLine(string title, string value, StatusLevel level = StatusLevel.Normal, string detail = "")
{
    public string Title { get; } = title;
    public string Value { get; } = value;
    public StatusLevel Level { get; } = level;
    public string Detail { get; } = detail;
}

public static class StatusHub
{
    private const string Key = "sp.controls.status.v1";

    public static IDisposable Register(string id, string title, Func<IEnumerable<StatusLine>> read,
        int order = 0, Func<bool>? enabled = null)
        => ModRegistry<StatusSource>.Add(Key, id, title, order, enabled,
            () => read().Select(s => (s.Title, s.Value, (int)s.Level, s.Detail)).ToArray());

    public static IEnumerable<(string Title, StatusLine[] Rows)> Read()
    {
        foreach (var source in ModRegistry<StatusSource>.Read(Key))
            if (source.Enabled())
                yield return (source.Title, source.Factory().Select(r =>
                    new StatusLine(r.Title, r.Value, (StatusLevel)r.Level, r.Detail)).ToArray());
    }
}

public sealed class StatusPanel
{
    private readonly StackPanel body = Stack();
    private readonly StylePack style;
    private readonly ContextHelp help;
    private readonly ScrollMemory<int> position;
    public DockPanel View { get; }

    public StatusPanel(StylePack style)
    {
        this.style = style;
        help = new ContextHelp(style);
        var scroll = Scroll(body);
        position = new ScrollMemory<int>(scroll);
        View = Docked(scroll, (Dock.Top, style.Apply(Button("Refresh", Refresh))), (Dock.Bottom, help.Pane));
        View.Background = StylePack.Paint(style.PanelColor);
        Refresh();
    }

    public void Refresh() => position.Rebuild(0, () =>
    {
        body.Children.Clear();
        help.Show("");
        bool first = true;
        foreach (var group in StatusHub.Read())
        {
            var title = style.Apply(Text(group.Title.ToUpperInvariant(), 0));
            title.Margin = new Thickness(12, 14, 12, 6);
            title.Foreground = StylePack.Paint(style.Muted);
            body.Children.Add(title);
            foreach (var row in group.Rows)
            {
                var value = style.Apply(Text(row.Value, 0));
                value.Foreground = StylePack.Paint(row.Level switch
                {
                    StatusLevel.Ready => 0x88C59A, StatusLevel.Warning => style.Accent,
                    StatusLevel.Busy => 0x91B9DE, StatusLevel.Unavailable => style.Muted, _ => style.Text
                });
                value.Margin = new Thickness(12, 0, 0, 0);
                var line = new Border { Child = Docked(style.Apply(Text(row.Title, 0)), (Dock.Right, value)),
                    Background = StylePack.Paint(style.Card), Padding = new Thickness(12, 8),
                    Margin = new Thickness(0, 1, 0, 0) };
                body.Children.Add(help.Bind(line, () => row.Detail));
                if (first) help.Show(row.Detail);
                first = false;
            }
        }
        if (first) help.Show("No status reports");
    });
}
