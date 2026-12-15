using Noesis;
using static UI.NativeUi;

namespace UI;

/// <summary>A shared, scrollable description for controls inside or outside settings.</summary>
public sealed class ContextHelp
{
    private readonly TextBlock label = Text("", 0);
    private readonly ScrollViewer viewer;
    public Border Pane { get; }

    public ContextHelp(StylePack style, float height = 96)
    {
        label.TextWrapping = TextWrapping.Wrap;
        label.VerticalAlignment = VerticalAlignment.Top;
        label.Foreground = StylePack.Paint(style.Text);
        label.FontSize = style.Size;
        viewer = Scroll(label);
        Pane = new Border { Child = viewer, Height = height, Padding = new Thickness(10),
            CornerRadius = new CornerRadius(3), Background = StylePack.Paint(style.Field),
            BorderBrush = StylePack.Paint(style.Line), BorderThickness = new Thickness(1) };
    }

    public void Show(string description)
    {
        if (label.Text == description) return;
        label.Text = description;
        viewer.ScrollToVerticalOffset(0);
    }

    public T Bind<T>(T element, Func<string> description) where T : FrameworkElement
    {
        element.MouseEnter += (_, _) => Show(description());
        element.GotKeyboardFocus += (_, _) => Show(description());
        return element;
    }
}

public static class SettingEditors
{
    public static SettingRow<bool> Checkbox(string label, string help, bool current, bool initial, Action<bool> save)
        => new(label, help, current, initial, save, (value, change) => Check("", value, change));

    public static SettingRow<T> Dropdown<T>(string label, string help, T current, T initial,
        IEnumerable<T> options, Func<T, string> caption, Action<T> save, Func<T, string>? detail = null)
    {
        var values = options.ToArray();
        if (Array.IndexOf(values, current) < 0 || Array.IndexOf(values, initial) < 0)
            throw new ArgumentException("Include both current and default values.", nameof(options));
        return new(label, help, current, initial, save, (value, change) =>
        {
            var control = Choice(values, caption, Array.IndexOf(values, value), change, detail);
            control.MaxWidth = 245;
            control.HorizontalAlignment = HorizontalAlignment.Left;
            return control;
        }, defaultText: caption(initial));
    }
}

/// <summary>Remember independent positions across synchronous content rebuilds.</summary>
public sealed class ScrollMemory<TKey>(ScrollViewer viewer) where TKey : notnull
{
    private readonly Dictionary<TKey, float> offsets = new();
    private TKey previous = default!;
    private bool initialized;

    public void Rebuild(TKey key, Action build)
    {
        if (initialized) offsets[previous] = viewer.VerticalOffset;
        previous = key;
        initialized = true;
        build();
        viewer.UpdateLayout();
        viewer.ScrollToVerticalOffset(offsets.TryGetValue(key, out float offset) ? offset : 0);
    }
}

/// <summary>Mount on a dedicated, stretching panel above the host content.</summary>
public sealed class FloatingFrame : IDisposable
{
    private readonly Panel host;
    private readonly Grid frame = new() { HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Top };
    private readonly Action? closed;
    private bool disposed;
    private float x, y;

    public FloatingFrame(Panel host, StylePack style, string title, FrameworkElement content,
        float width = 820, float height = 620, Action? closed = null)
    {
        this.host = host;
        this.closed = closed;
        var grip = new Border { Child = style.Apply(Text(title, 0)), Padding = new Thickness(10, 6),
            Background = StylePack.Paint(style.PanelColor) };
        var bar = Docked(grip, (Dock.Right, style.Apply(Button("×", Dispose))));
        frame.Children.Add(new Border { Child = Docked(content, (Dock.Top, bar)),
            BorderThickness = new Thickness(1), BorderBrush = StylePack.Paint(style.Line),
            Background = StylePack.Paint(style.Canvas), Padding = new Thickness(5) });
        Drag(grip, 0, 0);
        foreach (int dx in new[] { -1, 0, 1 })
        foreach (int dy in new[] { -1, 0, 1 })
        {
            if (dx == 0 && dy == 0) continue;
            var handle = new Border { Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0)),
                HorizontalAlignment = dx < 0 ? HorizontalAlignment.Left : dx > 0 ? HorizontalAlignment.Right : HorizontalAlignment.Stretch,
                VerticalAlignment = dy < 0 ? VerticalAlignment.Top : dy > 0 ? VerticalAlignment.Bottom : VerticalAlignment.Stretch };
            if (dx != 0) handle.Width = dy == 0 ? 5 : 12;
            if (dy != 0) handle.Height = dx == 0 ? 5 : 12;
            if (dx == 1 && dy == 1) handle.Child = style.Apply(Text("◢", 0));
            frame.Children.Add(handle);
            Drag(handle, dx, dy);
        }
        Place(12, 12, width, height);
        host.Children.Add(frame);
        host.SizeChanged += Fit;
    }

    private void Fit(object sender, SizeChangedEventArgs e) => Place(x, y, frame.Width, frame.Height);

    public void Place(float left, float top, float width, float height)
    {
        float w = host.ActualWidth > 0 ? host.ActualWidth : float.MaxValue;
        float h = host.ActualHeight > 0 ? host.ActualHeight : float.MaxValue;
        frame.Width = Math.Min(w, Math.Max(360, width));
        frame.Height = Math.Min(h, Math.Max(240, height));
        x = Math.Clamp(left, 0, w - frame.Width);
        y = Math.Clamp(top, 0, h - frame.Height);
        frame.Margin = new Thickness(x, y, 0, 0);
    }

    private void Drag(Border handle, int dx, int dy)
    {
        float left = 0, top = 0, width = 0, height = 0;
        Point start = default;
        handle.MouseLeftButtonDown += (_, e) =>
        {
            left = x; top = y; width = frame.Width; height = frame.Height;
            start = e.GetPosition(host);
            handle.CaptureMouse();
            e.Handled = true;
        };
        handle.MouseMove += (_, e) =>
        {
            if (!handle.IsMouseCaptured) return;
            var p = e.GetPosition(host);
            float a = p.X - start.X, b = p.Y - start.Y;
            if (dx == 0 && dy == 0) Place(left + a, top + b, width, height);
            else
            {
                if (dx < 0) a = Math.Clamp(a, -left, Math.Max(0, width - 360));
                if (dy < 0) b = Math.Clamp(b, -top, Math.Max(0, height - 240));
                if (dx > 0) a = Math.Min(a, host.ActualWidth - left - width);
                if (dy > 0) b = Math.Min(b, host.ActualHeight - top - height);
                Place(left + (dx < 0 ? a : 0), top + (dy < 0 ? b : 0), width + dx * a, height + dy * b);
            }
        };
        handle.MouseLeftButtonUp += (_, e) =>
        {
            if (!handle.IsMouseCaptured) return;
            handle.ReleaseMouseCapture();
            e.Handled = true;
        };
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        host.SizeChanged -= Fit;
        host.Children.Remove(frame);
        closed?.Invoke();
    }
}
