# Controls & Settings change notes

Merges add notes under `## Unreleased`; a release turns it into `## x.y.z - <date>` ([release process](../release-process.md)).

## Unreleased

## 0.4.0 - 2026-12-16

- Mods can register actions in the native main menu alongside Mod Manager. Buttons show progress while an action runs.
- Includes SP.Controls.UI 0.3.0 and SP.Controls.Settings 0.4.0 as separate source packages.

- Vanilla tabs now meet the settings panel at a thin divider. Brighter text and the panel background mark the selection. Verified both themes in the Sea Power encyclopedia and checked the Vanilla tab join in Chrome.

- Vanilla settings now group actions on the right. Search bars show an in-field hint until you enter text.

- Added mod tab icons and initial page selection. Alternative settings support section-specific editor widths, compact controls and separate game defaults. Matched the comparison fixture to the published Workshop window sizes.

- Added opt-in settings and status hubs for independent SP Controls providers, typed setting editors, a reusable help pane, per-tab scroll retention and an embedded movable frame. Captured four settings samples and the status view in both packs using the Sea Power encyclopedia. Existing AlternativeBase providers require explicit integration.

- Alternative settings now use raised tabs, outlined subtabs, aligned editors, a persistent help pane and per-section undo. The gallery supports native-size and 200% inspection. Checked the updated settings in Sea Power, compared 20 browser and CLI frames, and tested undo in the browser. Vanilla remains the default.

- Added Vanilla-first UI styling and an optional Alternative theme (`SPControlsAlternativeTheme=true`), staged settings pages and an offline browser gallery with palette export. Existing callers keep native styling. Verified both build configurations and captured the gallery in Sea Power 0.9.3-261116 on Windows. Added browser comparison modes for 20 local reference frames.

- Added a labeled disclosure toggle for expandable rows and sections. Tables can toggle a summary from any cell, align numeric columns to the right, and center cells within multi-line rows.

Nothing has been released under this process yet; the notes below were written under the numbers they were planned for.

### Planned as 0.3.1

- The runtime DLL embeds generated bindings for the Options constructor and
  Accept handler. Initialize the pinned sp-internals submodule before building.
- Verified by Release build and offline member resolution against Sea Power
  `0.9.3-261116`.

### Planned as 0.3.0

- Uses Controls, Settings, and UI as the project and namespace names.
- Builds Controls.dll and packages the source as SP.Controls.UI 0.2.0 and
  SP.Controls.Settings 0.3.0.
- Updates the examples and consuming mod references.
- Verification passed for both Release solutions, the source packages, and a
  consumer restored from the packages.

### Planned as 0.2.2

- Moves SharedUi, SharedSettings, and the Controls DLL project to
  `SEARATS/sp-controls`, retaining their source history and existing assembly names.
- Names the Workshop item Controls & Settings.
- Versions the UI source package at 0.1.2 and settings source package and runtime
  at 0.2.2. Runtime consumers declare Controls & Settings 0.2.2 or newer.
- Builds the runtime and typed provider examples from `SpControls.slnx`.
  Source consumers update their import paths to this checkout.
- Keeps Workshop artwork with the package source so standalone builds stage
  the thumbnail and previews.
- Verification passed for the standalone Release solution, both source packages,
  a consumer restored from those packages, and the Crimean Tom Release solution
  using the extracted projects. This extraction has build verification only.

### Planned as 0.2.1

- Combines Controls and the settings system in one Anchor Chain mod, retaining
  the `SeaPower.Controls.dll` assembly name and existing native-control namespaces.
- Adds automatic registration for declarative and scripted settings-provider
  interfaces on the loader's existing mod instance. No duplicate plugin instances
  are constructed. Consumers declare the library dependency and start after it.
- Public providers use concrete settings models and typed editor selectors.
  Annotated bool, numeric and enum properties generate fields without exposing
  string-keyed value stores to the example mods.
- Exposes settings values, persistence, draft validation, boolean/number/choice
  editors, and scripted page refresh through the public DLL.
- Queues dynamic page rebuilds through the Noesis dispatcher so the control
  handling the current native input event is not removed inside that event.
- Ignores control initialization events during rebuilds and unchanged mode/value
  notifications, preventing refresh loops and unrelated pages being marked dirty.
- Checks every page's validation before saving any page. Existing settings files
  stay in their original location.
- Stages Workshop metadata, documentation, thumbnail and available preview images
  at build time. The standalone Settings listing is retired.

Deck Tweaks, Amphibs, UNREP and Observer move to version 0.1.1 and reference this
shared runtime instead of compiling private copies of its controls and settings.
Players need Controls & Settings enabled alongside those updated mods.

The whole solution and the two public-API examples are build-checked. Runtime
verification and screenshots are recorded separately with the staged artifacts.
