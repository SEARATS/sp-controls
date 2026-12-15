using Noesis;
using SeapowerUI;
using UI;
using static UI.NativeUi;
namespace SeaPower.GameBridge;

// Alternative fixture for UiGallery.cs. No real mod settings or diagnostics are changed.
internal static class UiGallery
{
    private static SeapowerUI.Window? window;
    private static bool alternative;
    private static readonly List<IDisposable> registrations = new();
    private static bool debug;

    private static SettingRow Flag(string title, string help, bool value = true) =>
        SettingEditors.Checkbox(title, help, value, value, _ => { });

    private static SettingRow NumberRow(string title, string help, double value, string unit = "") =>
        new SettingRow<double>(title, help, value, value, _ => { },
            (v, set) => NumberStepper(v, 0, 100, 1, set, unit));

    private static SettingsSection Section(string title, params SettingRow[] rows) =>
        new(title, new SettingsGroup(title, rows));

    private static void Register()
    {
        if (registrations.Count > 0) return;
        registrations.Add(SettingsHub.Register("demo.interface", "Game Interface", () =>
        [
            new SettingsSection("Windows", new SettingsGroup("Moving and snapping",
                Flag("Drag partly off-screen", "Allow dragging a window beyond the left, right or bottom edge."),
                NumberRow("Visible at the edge", "Minimum visible width.", 25, "px"),
                Flag("Maximize by double-click", "Double-click the title to maximize."),
                Flag("No size limits", "Allow larger windows."),
                Flag("Snap edges", "Align nearby edges."),
                NumberRow("Snap distance", "Distance between edges.", 10, "px"),
                Flag("Resize docked windows", "Adjust adjacent windows.")),
                new SettingsGroup("General", Flag("Remember positions", "Restore the last layout.")),
                new SettingsGroup("Order and look", NumberRow("Opacity", "Panel opacity.", 95, "%"))),
            Section("Desktop", SettingEditors.Dropdown("Scale", "Size of desktop icons.", "Normal", "Normal",
                new[] { "Small", "Normal", "Large" }, v => v, _ => { })),
            Section("Event log", Enumerable.Range(1, 40).Select(i =>
                Flag("Event filter " + i, "Scroll down and switch tabs to check retention.")).ToArray())
        ], 10));
        registrations.Add(SettingsHub.Register("demo.control", "Weapons Control", () =>
        [
            Section("Debug", SettingEditors.Checkbox("Debug trace", "Verbose logging for the demo session.",
                debug, false, value => debug = value),
                SettingEditors.Dropdown("Trace detail", "Choose how much information appears in the trace.",
                    "Normal", "Normal", new[] { "Brief", "Normal", "Detailed" }, v => v, _ => { }))
        ], 20));
        registrations.Add(SettingsHub.Register("demo.damage", "Damage Model", () =>
        [
            Section("Sinking", Flag("Keep centre of mass", "Keep the original centre of mass during sinking."),
                NumberRow("Wreck drag", "Resistance to horizontal motion.", 3, "×")),
            Section("User Interface", Flag("Display status", "Show condition indicators."))
        ], 30));
        registrations.Add(SettingsHub.Register("demo.effects", "Special Effects", () =>
        [
            Section("Sinking and view", NumberRow("Sinking bubbles stop after", "Time before bubbles stop.", 10, "min"),
                Flag("Hide targets that are not seen in 3D", "Hide objects outside the view.", false),
                Flag("Hide submarines too", "Include submarines.", false),
                Flag("Colour grading without the depth mask", "Apply grading to the entire view.")),
            Section("Lights", Flag("Night lighting", "Show lights at night."))
        ], 40));
        registrations.Add(StatusHub.Register("demo.interface", "Game Interface", () =>
        [
            new StatusLine("Window layout", "Ready", StatusLevel.Ready, "Positions are stored for this session."),
            new StatusLine("Desktop", "Updating", StatusLevel.Busy, "Applying the selected scale.")
        ]));
        registrations.Add(StatusHub.Register("demo.control", "Diagnostics", () =>
        [
            new StatusLine("Trace", debug ? "Enabled" : "Disabled", debug ? StatusLevel.Warning : StatusLevel.Unavailable,
                "Apply the Debug trace setting to update this indicator.")
        ], 10));
    }

    internal static object Open(GameCommand command)
    {
        MenuControls.RequireConfirm(command);
        if (MainGameView.Instance?.IsVisible != true ||
            Singleton<WindowHostManager>.Instance.CurrentHost?.AssociatedObject is not UIElement host)
            throw new InvalidOperationException("Open the encyclopedia first.");
        Register();
        var pack = alternative ? StylePack.Alternative : StylePack.Vanilla;
        var layer = new Grid { Background = StylePack.Paint(pack.Canvas) };
        void Close() => WindowHostCommands.CloseWindowCommand.Execute(window, host);
        FloatingFrame? frame = null;
        void Status()
        {
            frame?.Dispose();
            frame = new FloatingFrame(layer, pack, "Mod status", new UI.StatusPanel(pack).View, 570, 410);
            frame.Place(220, 125, 570, 410);
        }
        var status = pack.Apply(Button("Mod status", Status));
        var content = UI.SettingsHub.Create(pack, Close, status);
        layer.Children.Add(content);
        if (window?.IsVisible == true) window.Content = layer;
        else
        {
            window = Window("HubGallery", "Alternative Mods", layer, 1040, 760);
            WindowHostCommands.OpenWindowCommand.Execute(window, host);
        }
        alternative = !alternative;
        return new { ok = true, theme = pack.Name };
    }
}
