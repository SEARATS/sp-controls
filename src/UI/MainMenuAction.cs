using System;
using System.Threading.Tasks;
using Noesis;
using SeapowerUI;
using UnityEngine;
using Button = Noesis.Button;

namespace UI;

/// <summary>Registers an asynchronous action on Sea Power's main menu. Call on the Unity thread.</summary>
public sealed class MainMenuAction : MonoBehaviour
{
    private const string PanelName = "SpControlsMenuActions";
    private string id = null!;
    private string label = null!;
    private string busyLabel = null!;
    private Func<Task> action = null!;
    private Grid? attached;
    private Button? button;
    private Task? pending;
    private float nextCheck;
    private bool failed;

    public static void Register(string id, string label, string busyLabel, Func<Task> action)
    {
        if (action == null) throw new ArgumentNullException(nameof(action));
        var name = PanelName + "." + id;
        if (GameObject.Find(name) != null) return;
        var host = new GameObject(name);
        DontDestroyOnLoad(host);
        var item = host.AddComponent<MainMenuAction>();
        item.id = id;
        item.label = label;
        item.busyLabel = busyLabel;
        item.action = action;
    }

    private void Update()
    {
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 0.4f;
        var menu = MainMenuView.Instance;
        if (menu == null || !menu.IsVisible || menu.Content is not UIElement content) return;
        // Quickload temporarily wraps the content of the same menu instance.
        if (content != attached)
        {
            if (content is not Grid root)
            {
                root = new Grid();
                menu.Content = null;
                root.Children.Add(content);
                menu.Content = root;
            }
            Attach(root);
            attached = root;
        }
        if (pending is not { IsCompleted: true }) return;
        failed = pending.IsFaulted || pending.IsCanceled;
        if (pending.Exception is { } error)
            Debug.LogError($"[{id}] {error.GetBaseException()}");
        pending = null;
        Refresh();
    }

    private static StackPanel? FindMenu(DependencyObject node)
    {
        // Match the vertical list structurally so translated labels and UI scale don't matter.
        if (node is StackPanel stack && stack.Orientation == Orientation.Vertical)
        {
            int count = 0;
            foreach (var child in stack.Children)
                if (child is Button && ++count >= 5) return stack;
        }
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
            if (FindMenu(VisualTreeHelper.GetChild(node, i)) is { } found) return found;
        return null;
    }

    private void Attach(Grid root)
    {
        var panel = FindMenu(root);
        bool native = panel != null;
        // Fallback for a replaced menu. Share one panel across source-linked plugins by name.
        foreach (var child in root.Children)
            if (panel == null && child is StackPanel candidate && candidate.Name == PanelName) panel = candidate;
        if (panel == null)
        {
            panel = new StackPanel
            {
                Name = PanelName,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(16)
            };
            Grid.SetColumnSpan(panel, Math.Max(1, root.ColumnDefinitions.Count));
            Grid.SetRowSpan(panel, Math.Max(1, root.RowDefinitions.Count));
            root.Children.Add(panel);
        }
        if (button == null)
        {
            button = new Button { Name = id };
            button.Click += (_, _) =>
            {
                if (pending != null) return;
                failed = false;
                try { pending = action(); }
                catch (Exception error) { pending = Task.FromException(error); }
                Refresh();
            };
        }
        if (button.Parent is Panel previous) previous.Children.Remove(button);
        if (native)
        {
            // Copy the regular menu styling, never the command or data bindings.
            int index = panel.Children.Count;
            int seen = 0;
            for (int i = panel.Children.Count - 1; i >= 0; i--)
            {
                if (panel.Children[i] is not Button sample || ++seen != 3) continue;
                index = i + 1; // Between Mod Manager and Credits.
                button.Style = sample.Style;
                button.FontSize = sample.FontSize;
                button.FontFamily = sample.FontFamily;
                button.HorizontalAlignment = sample.HorizontalAlignment;
                button.HorizontalContentAlignment = sample.HorizontalContentAlignment;
                button.Padding = sample.Padding;
                button.Margin = sample.Margin;
                break;
            }
            panel.Children.Insert(index, button);
        }
        else
        {
            button.FontSize = 20;
            button.Padding = new Thickness(16, 7, 16, 7);
            button.Margin = new Thickness(0, 0, 0, 6);
            panel.Children.Add(button);
        }
        Refresh();
        Debug.Log($"[{id}] Attached {label} to the main menu.");
    }

    private void Refresh()
    {
        button!.IsEnabled = pending == null;
        button.Content = pending != null ? busyLabel : failed ? "Retry " + label : label;
    }
}
