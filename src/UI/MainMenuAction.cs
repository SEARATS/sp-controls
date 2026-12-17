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

    private void Attach(Grid root)
    {
        // The library is source-linked, so share one panel across plugin assemblies by name.
        StackPanel? panel = null;
        foreach (var child in root.Children)
            if (child is StackPanel candidate && candidate.Name == PanelName) panel = candidate;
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
            button = new Button
            {
                Name = id,
                Padding = new Thickness(16, 7, 16, 7),
                Margin = new Thickness(0, 0, 0, 6)
            };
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
        panel.Children.Add(button);
        Refresh();
        Debug.Log($"[{id}] Attached {label} to the main menu.");
    }

    private void Refresh()
    {
        button!.IsEnabled = pending == null;
        button.Content = pending != null ? busyLabel : failed ? "Retry " + label : label;
    }
}
