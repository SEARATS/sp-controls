# Shared UI source

The source package compiles into each consuming mod and needs no deployment
step. The mods and the CLI's development gallery import the same source.
The [Controls & Settings project](../Controls/README.md) builds that source
and the settings API as one Anchor Chain mod for the Workshop.

Add the source package to your mod project.

```xml
<PackageReference Include="SP.Controls.UI" Version="[0.2.0]" PrivateAssets="all" />
```

Build both packages from the repository root, then register the output folder
as a local NuGet source.

```powershell
dotnet pack src/UI -o artifacts/nuget
dotnet pack src/Settings -o artifacts/nuget
dotnet nuget add source (Resolve-Path artifacts/nuget).Path --name SeaPowerLocal
```

Use the direct import for a project that builds from this checkout.
Choose one source per project.

```xml
<Import Project="../UI/UI.props" />
```

The consumer supplies the game's Noesis, Seapower-Scripts and Unity references.
The source uses .NET Standard 2.1 or a compatible target, the repository's current
C# language version, implicit usings and nullable settings.
Linked files appear under `UI` in the consuming project.

```csharp
using static UI.NativeUi;

var rows = Table("Operations",
    TextColumn("State", nameof(OperationRow.State), 130),
    ContentColumn("Actions", nameof(OperationRow.Actions), 190));
var ready = Button("READY", Prepare, primary: true);
var window = Window("OperationsWindow", "Operations", content);
```

Column properties are trusted code-defined binding paths, not user input. Labels
are independent of property names. Content columns bind to native UI elements.
Tables retain native draggable column headers. Put them in a star-sized grid row
to fill remaining window height. The window disables its outer scrolling so the
table can manage overflow without pushing controls outside the window.

Labels, table text and headers use an explicit light foreground for the game's
dark panels. Do not rely on inherited text colors inside custom tab presenters
or expanders; those containers can supply a black foreground. Shared entry,
choice and checkbox controls use the same foreground.

The window uses itself as its initial data context for native window-host commands.
The caller can open and close it directly or use `HostedWindow`.

`CapacityMeters` groups capacity bars with centred values and an action beside the lower rows, matching Flight Deck.
The unreleased `Disclosure(label, expanded, changed)` control shows a clickable label and caret for expandable rows. Call
`EnableRowDisclosure(table, getToggle)` to expand from any cell in a summary row.
`UseLedgerRows(table, summaryProperty)` adds compact, vertically centered rows with
subtle dividers. Use `NumericColumn` for right-aligned quantities.
`Labelled` places a label above a control. `Find` searches the native visual tree.
`ToolbarToggle.Attach` inserts a styled toggle beside an existing native button,
handling stack, grid-column and margin-positioned toolbars. Its owner attaches
gameplay callbacks to `Button` and calls `Dispose` when the host changes to remove
the inserted slot and restore the native layout. It does not own selection or
window lifecycle.

## Forms and layouts

`Choice<T>` builds a dropdown and populates its initial selection before
subscribing to changes. Use `ChoicePicker<T>` for typed selection reads,
replacing options while retaining the selected value, or relabeling them.
`TryGetValue` distinguishes a selected null value from an empty selection.
`SearchablePicker<T>` connects a search box to a capped dropdown with empty and
overflow messages. The caller supplies the filtering rule. `Entry` supports
single-line and multiline input. `Number` accepts finite values within bounds;
invalid partial edits stay visible until focus leaves, then restore the last valid
value. `Range` and `SliderField` provide a slider with its label and current value.
`Check`, `TriState`, `Radio` and `Toggle` keep native styling. Give radio groups
unique names for each independent view.

`FormRow`, `Stack`, `Wrap`, `Columns`, `Card`, `Section`, `Tabs` and `Split` compose
layouts. `Split` uses a native draggable splitter. `Tree`/`Branch`, `List` and
`CollectionEditor` handle browsable collections. Callers own add/remove callbacks.
`FillPanel` gives remaining height to a body between optional header and footer
controls. `SyncSelection` replaces selector items and restores selection by key.
`KeyedPanel<T>` reuses controls when rows move, preserving state such as expanded
sections.
`SearchBar` combines an entry with filters. Use `SearchField(entry)` for a standalone search hint and `ActionFooter(leading, buttons)` for right-aligned actions. `BrowseField` pairs a path entry with
a browse action; it does not read files or choose a dialog policy. `Stepper`
positions decrement/value/increment controls, with a compact stacked-button
layout for cells. `ExpandableDetails` pairs a summary with a caret and bounded
scrolling content. `SegmentedProgress` displays weighted progress bars with
per-segment tooltips.

`CheckColumn` binds an editable boolean and `ProgressColumn` displays a percentage.
`Picture` accepts an existing image source. `Menu` and `MenuAction` build a native
context menu. `WithTooltip` wraps long tooltip text. `Bind` uses an explicit source
so helper bindings do not depend on an inherited data context.

`HostedWindow` opens and releases a native window with its host and reports
closure through an optional callback. `Overlay` builds a centered bordered panel
and backdrop for caller-supplied content and dimensions.

## Unit Status tabs

Keep one `UnitStatusPage` instance per mod controller. Use a unique numeric tab ID,
call `Refresh` with the current host, view model and availability, then
`SetContent` with a key and a factory that returns the view and its refresh action.
Call `RefreshContent` on the controller's UI update cadence. Dispose the page when
the controller is destroyed. The helper handles selection, replacement hosts and
presenter cleanup without global class handlers. It attaches to a visible view
belonging to the current host and view model. It clears content when its tab
becomes unavailable or its host changes. Boat Ops uses the optional insertion
anchor to follow Flight Deck.

The [control catalogue](catalogue.md) records the inspected screens and the limits
of the survey. Run `seapower-cli ui-gallery --confirm` in a mission or encyclopedia
to inspect sample controls. Gallery actions change sample values, not gameplay.

The helpers use native controls. Do not add globally named Noesis types,
application resource registrations, Harmony patches or shared mutable
registries here. Mods using the source package contain their own implementation;
updating one deployed mod does not update another. This isolates helper versions,
not changes to the game's native UI API.

Build consumers normally. Use `-p:DeployToGame=false` while Sea Power is running.

## Style packs and settings pages

Vanilla is the default for every component. The same controls also accept custom packs.
For rgreat compatibility, enable the optional Alternative palette with
`-p:SPControlsAlternativeTheme=true` or set `<SPControlsAlternativeTheme>true</SPControlsAlternativeTheme>`
in Directory.Build.props before importing the source package. This adds the named palette without switching any controls to it.
Pass `StylePack.Alternative` instead of `StylePack.Vanilla` when building a new tree.
Use `WidgetGallery.StyledPage(StylePack.Vanilla)` to include the settings demo.
The [browser preview](../../preview/README.md) can also export a custom pack.

```csharp
var style = StylePack.Vanilla;
var distance = new SettingRow<double>("Snap distance", "Align nearby windows.",
    current: 12, defaultValue: 10, save: value => options.Distance = value,
    editor: (value, set) => NativeUi.NumberStepper(value, 0, 60, 1, set, "px"));
var group = new SettingsGroup("Windows", distance);
var page = SettingsPage.Create(style, new[] { group }, close: CloseSettings);
var window = NativeUi.Window("DisplaySettings", "Interface settings", page, 980, 640);
```

Use `SettingsPage.Workspace` with multiple `SettingsSection` instances for two levels of navigation. Each section remembers its selected tab. Apply saves changed rows across sections, OK also closes, and Cancel discards drafts since the last Apply. The host owns window lifetime. When closing through the title bar, discard the row objects or call Cancel on each pending row.

For other components use `style.Apply(NativeUi.Stack(...))` before mounting. Apply the same pack to new dynamic children when creating them. Rebuild from the model to change packs. Supply the pack to TextColumn, NumericColumn and UseLedgerRows for their XAML templates. Apply walks explicit panel children, content, borders, menu and item controls. Bound item templates, native popup windows and third-party templates own their inner visuals.

## Cross-mod panels

SP.Controls.UI is compiled into each mod. Register providers on the UI thread, hold their handles while the mod is active and dispose them when it unloads. A second registration with the same ID replaces the first. SettingsHub snapshots active providers on open, ordered by priority then ID. Use a fresh row factory so closing without applying drops the drafts. Apply and OK commit drafts across all tabs. Cancel rolls back to the last Apply. The host owns its menu entry and closing action.

```csharp
var settings = SettingsHub.Register("example.display", "Display", () =>
[
    new SettingsSection("Windows", new SettingsGroup("General",
        SettingEditors.Checkbox("Show labels", "Display names beside icons.",
            options.Labels, true, v => options.Labels = v),
        SettingEditors.Dropdown("Scale", "Icon size.", options.Scale, 100,
            new[] { 75, 100, 125 }, v => v + "%", v => options.Scale = v)))
]);
var status = StatusHub.Register("example.display", "Display", () =>
[
    new StatusLine("Labels", options.Labels ? "On" : "Off",
        StatusLevel.Normal, "Uses the last applied setting.")
]);
var page = SettingsHub.Create(StylePack.Vanilla, CloseSettings);
var reports = new StatusPanel(StylePack.Vanilla);
```

SettingsSection.InitiallySelected and InitialGroup choose the opening page and zero-based subtab. LabelFraction sets the Alternative editor column position. Use SettingsGroup.Heading for a separate heading, SettingRow.Heading to start a subgroup and GameDefault to display the game value under the mod default. Hub pages open expanded. The advanced toggle appears only when a row is marked advanced. SettingsHub.Create accepts an optional selection callback and a function mapping mod IDs to trusted vector path geometry for Alternative tabs.

Call reports.Refresh() when data changes or use the Refresh button. ContextHelp.Bind attaches a description to any element on hover and keyboard focus. ScrollMemory.Rebuild keeps a separate vertical offset per key. Settings pages do this automatically for each section, tab and search mode.

NativeUi.Window supports the game's window host. For a panel inside an existing view, construct FloatingFrame with a stretching Grid, pack, title and content. Drag its title or resize from edges and corners. Dispose it before removing its host.

These registries have their own versioned AppDomain keys. Existing AlternativeBase mods need an adapter or explicit registration. No menu patches or third-party dependencies are installed. The [hub fixture](../../scripts/theme-gallery/HubGallery.cs) exercises both packs. Substitute it for UiGallery.cs in the temporary bridge and use capture-hubs.ps1 with -Cli and -OutputDirectory after opening the encyclopedia and closing its overlays.

The comparison fixture uses the window dimensions from the four Workshop references. Run capture-hubs.ps1 with the 2560 × 1600 setup in the preview guide. Each theme takes two ui-gallery requests, first the settings window and then its floating status panel. The capture script normalizes the 1600/1080 game scale to the references’ 4/3 scale after the native window resizes. Output sizes are 1067 × 746 for Interface, 1067 × 560 for Debug, 1130 × 560 for Damage and 1067 × 629 for Effects and Status. Language is a sample dropdown only.
