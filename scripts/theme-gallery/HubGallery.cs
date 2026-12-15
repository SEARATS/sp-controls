using Noesis;
using SeapowerUI;
using UI;
using static UI.NativeUi;
namespace SeaPower.GameBridge;

// Alternative fixture for UiGallery.cs. No real mod settings or diagnostics are changed.
internal static class UiGallery
{
    private static SeapowerUI.Window? window;
    private static bool alternative = true;
    private static Action? pendingStatus;
    private static readonly List<IDisposable> registrations = new();
    private static bool debug = true;

    private static string? Icon(string id) => id switch
    {
        "demo.interface" => "M1,2 H15 V14 H1 Z M1,5 H15 M5,5 V14",
        "demo.control" => "M8,0 V5 M8,11 V16 M0,8 H5 M11,8 H16 M8,3 A5,5 0 1 1 7.99,3",
        "demo.damage" => "M1,8 H15 L12,13 H4 Z M5,8 V5 H11 V8 M8,5 V1",
        "demo.effects" => "M8,0 L10,6 16,8 10,10 8,16 6,10 0,8 6,6 Z",
        _ => null
    };

    private static void Resize(Grid layer, string id)
    {
        if (window == null) return;
        window.Width = id == "demo.damage" ? 848 : 800;
        window.Height = id switch { "demo.interface" => 560, "demo.effects" => 472, _ => 420f };
    }

    private static SettingRow Flag(string title, string help, bool value = true, string? game = null,
        string? heading = null) => new SettingRow<bool>(title, help, value, value, _ => { },
            (v, change) => Check("", v, change)) { GameDefault = game, Heading = heading };

    private static SettingRow NumberRow(string title, string help, double value, string unit = "", string? game = null) =>
        new SettingRow<double>(title, help, value, value, _ => { },
            (v, set) => NumberStepper(v, 0, 100, 1, set, unit)) { GameDefault = game };

    private static SettingsSection Section(string title, params SettingRow[] rows) =>
        new(title, new SettingsGroup(title, rows));

    private static void Register()
    {
        if (registrations.Count > 0) return;
        registrations.Add(SettingsHub.Register("demo.interface", "Game Interface", () =>
        [
            new SettingsSection("Windows",
                new SettingsGroup("General", Flag("Remember positions", "Restore the last layout.")),
                new SettingsGroup("Moving and snapping",
                Flag("Drag partly off-screen", "Allow dragging a window beyond the left, right or bottom edge."),
                NumberRow("Visible at the edge", "Minimum visible width.", 25, "px"),
                Flag("Maximize by double-click", "Double-click the title to maximize."),
                new SettingRow<bool>("No size limits", "Allow larger windows.", true, true, _ => { },
                    (v, set) => Check("", v, set), advanced: true),
                Flag("Snap edges", "Align nearby edges."),
                NumberRow("Snap distance", "Distance between edges.", 10, "px"),
                new SettingRow<bool>("Resize docked windows", "Adjust adjacent windows.", true, true,
                    _ => { }, (v, change) => Check("   zone reaches inside at screen edges", v, change)))
                    { Heading = "Moving, sizing and snapping" },
                new SettingsGroup("Order and look", NumberRow("Opacity", "Panel opacity.", 95, "%"))) { InitialGroup = 1, LabelFraction = 0.47f },
            Section("Desktop", SettingEditors.Dropdown("Scale", "Size of desktop icons.", "Normal", "Normal",
                new[] { "Small", "Normal", "Large" }, v => v, _ => { })),
            Section("Tactical Display", Flag("Show labels", "Display map labels.")),
            Section("Event log", Enumerable.Range(1, 40).Select(i =>
                Flag("Event filter " + i, "Scroll down and switch tabs to check retention.")).ToArray()),
            Section("Formation Manager", Flag("Remember position", "Restore the manager position.")),
            Section("Formation Editor", Flag("Show grid", "Show alignment guides.")),
            Section("In Mission", Flag("Show clock", "Show the mission clock.")),
            Section("Camera", Flag("Smooth motion", "Smooth camera movement."))
        ], 10));
        registrations.Add(SettingsHub.Register("demo.control", "Weapons Control", () =>
        [
            Section("Weapons panel", Flag("Show summary", "Show the compact view.")),
            Section("Auto fire", Flag("Show indicator", "Display the indicator.")),
            Section("Guns", Flag("Show labels", "Display labels.")),
            Section("Accuracy", Flag("Show percentages", "Display percentages.")),
            Section("AI", Flag("Show notifications", "Display notifications.")),
            new SettingsSection("Debug", new SettingsGroup("Diagnostics", SettingEditors.Checkbox("Debug trace", "Verbose logging for the demo session.",
                debug, false, value => debug = value),
                SettingEditors.Dropdown("Trace detail", "Choose how much information appears in the trace.",
                    "Normal", "Normal", new[] { "Brief", "Normal", "Detailed" }, v => v, _ => { }))) { InitiallySelected = true, LabelFraction = 0.425f }
        ], 20));
        registrations.Add(SettingsHub.Register("demo.damage", "Damage Model", () =>
        [
            Section("User Interface", Flag("Display status", "Show condition indicators.")),
            new SettingsSection("Sinking", new SettingsGroup("Sinking and wreck",
                Flag("Keep centre of mass", "Keep the original centre of mass during sinking. Turn this off to use the game default.", true, "off"),
                NumberRow("Wreck drag", "Resistance to horizontal motion.", 3, "× horizontal resistance", "1")))
                { InitiallySelected = true, LabelFraction = 0.26f },
            Section("Damage Model", Flag("Display details", "Show extra information.")),
            Section("DC Teams", Flag("Show team icons", "Display team icons.")),
            Section("Debug", Flag("Log events", "Show diagnostic events.", false))
        ], 30));
        registrations.Add(SettingsHub.Register("demo.effects", "Special Effects", () =>
        [
            Section("Lights", Flag("Night lighting", "Show lights at night.")),
            Section("Fires and Smoke", Flag("Show smoke", "Enable smoke effects.")),
            new SettingsSection("Sinking and view", new SettingsGroup("Sinking",
                NumberRow("Sinking bubbles stop after", "Minutes before the bubble effect stops. A value of zero keeps the effect active while the wreck exists.", 10, "min · 0 = never"),
                Flag("Hide targets that are not seen in 3D", "Hide objects outside the view.", false, "off", "3D view"),
                Flag("Hide submarines too", "Include submarines.", false, "off"),
                Flag("Colour grading without the depth mask", "Apply grading to the entire view.", true, "off"))) { InitiallySelected = true, LabelFraction = 0.425f },
            Section("Guns", Flag("Display flashes", "Show flashes.")),
            Section("Funnel Smoke", Flag("Show exhaust", "Display exhaust effects.")),
            Section("Debug", Flag("Show diagnostics", "Display diagnostics.", false))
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
        if (pendingStatus != null && window?.IsVisible == true)
        {
            pendingStatus();
            pendingStatus = null;
            return new { ok = true, theme = "status" };
        }
        Register();
        var pack = alternative ? StylePack.Alternative : StylePack.Vanilla;
        var layer = new Grid { Background = StylePack.Paint(pack.Canvas) };
        void Close() => WindowHostCommands.CloseWindowCommand.Execute(window, host);
        FloatingFrame? frame = null;
        void Status()
        {
            frame?.Dispose();
            frame = new FloatingFrame(layer, pack, "Mod status", new UI.StatusPanel(pack).View, 570, 410);
            frame.Place(110, 25, 570, 410);
        }
        var language = pack.Apply(Choice(new[] { "Default", "English" }, name => name));
        language.Width = 130;
        language.FontSize = 12;
        var tools = Wrap(Text("Language  "), language);
        var content = UI.SettingsHub.Create(pack, Close, tools, id => Resize(layer, id), Icon);
        pendingStatus = Status;
        layer.Children.Add(content);
        if (window?.IsVisible == true && window.Content is Grid container)
        {
            container.Children.Clear();
            container.Children.Add(layer);
        }
        else
        {
            var root = new Grid();
            root.Children.Add(layer);
            window = Window("HubGallery", "Alternative Mods", root, 800, 560);
            WindowHostCommands.OpenWindowCommand.Execute(window, host);
        }
        Resize(layer, "demo.interface");
        alternative = !alternative;
        return new { ok = true, theme = pack.Name };
    }
}
