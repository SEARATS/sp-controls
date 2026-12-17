# SP Controls preview

Open [index.html](index.html) directly in a browser. Vanilla is the baseline for every view and for the preview toolbar. The Alternative palette loads on demand when you select Alternative or Compare. Both use the same controls and state. Pick a page, component or widget in the top left. Use Compare to show both packs. Narrow windows stack the two previews. Choose Palette to edit colors and text size, then copy the C# constructor into a mod. Reset restores the examples. Changes are local to the tab.

The browser uses HTML equivalents. It shares palette values and settings data with the Noesis gallery. It does not execute a mod or parse Noesis XAML. The browser uses an extra filter strip for the Windows rows. Game resource templates, keyboard capture, popups and font metrics need an in-game check.

## Edit the examples

- Edit the constructors in `src/UI/StylePack.cs` and `src/UI/AlternativeTheme.cs` for permanent palette changes.
- Add settings in `catalog.js`. Use unique labels. Booleans create checkboxes, numbers create steppers and strings need a list of choices. Add a named view in `preview.js` for other page layouts.
- Run `node preview/generate.mjs` from the repository root. Commit the generated text files `preview/packs.js`, `preview/alternative.js` and `src/UI/GallerySettings.cs`.
- Run `node preview/generate.mjs --check` to detect stale output. Append `?test` to the preview URL to run the browser smoke tests. The title changes to PASS on success.

## Design credit

The Alternative palette, settings layout, tab navigation, help and reset interactions draw on [rgreat's AlternativeBase](https://github.com/rgreat/SeaPower.AlternativeBase/tree/27e8acda68bfce75219c29a9c1a5915ae00c03a2) and the supplied reference screenshot. The implementations are independent. No upstream files are bundled. The upstream repository had no explicit license at that revision. The cross-mod registry, game input interception and screenshot automation are outside this implementation.

## Compare with Sea Power

Open [gallery.html](gallery.html) or select **Noesis comparison** in the preview toolbar. The ten reference states cover the eight tabs of the test window, advanced settings and the open popup. The browser rendition uses the same sample labels and initial values. Only the browser side is interactive. Reload to return to the captured state before inspecting differences.

- Game shows the actual CLI capture. Side by side places the browser on the left and the game on the right.
- Fit scales the gallery to the viewport. Actual pixels accounts for the device pixel ratio. Use 200% to inspect edges and scroll across the frame. Game mode blocks edits to the browser underneath.
- Overlay blends the capture over the browser. Difference uses RGB difference blending. Black indicates matching pixels at the displayed scale.
- Reference images are local to `preview/captures/` and ignored by Git. The browser rendition also works without captures.

### Rebuild the references

1. In a disposable copy of the Crimean Tom SeaPower.GameBridge build, replace UiGallery.cs with [the gallery fixture](../scripts/theme-gallery/UiGallery.cs). Point the UI.props import at this checkout and build with `-p:SPControlsAlternativeTheme=true -p:DeployToGame=false`. Use the regular SeaPower CLI test procedure for temporarily deploying and restoring the bridge.
2. Launch through the CLI. Use the encyclopedia at 2560 × 1600 with the game UI scaled to a 1080-high canvas. Wait for loading to finish, close Unit Reference and Formation Manager, then run `./scripts/theme-gallery/capture.ps1 -Cli <path-to-seapower-cli.exe>` before opening the gallery. The fixture alternates themes for each ui-gallery request. The script crops the 1541 × 1126 window at (59, 89). Inspect for overlays before accepting a new baseline.
3. For a matching browser viewport, render `gallery.html?shot&theme=vanilla&page=inputs` at 1541 × 1126 with device scale 1. Use the theme and page slug from each reference filename. Save the PNG with the same filename in a separate folder. Run `./scripts/theme-gallery/compare.ps1 -BrowserDirectory <folder>` with PowerShell 7 on Windows.

The comparison reports mean absolute RGB error on a 0–255 scale and the percentage of pixels where any channel differs by more than 16. Large flat areas count equally with glyphs. Check the overlays for alignment, text and clipping. These are fixed sample layouts, with no Noesis runtime in the browser. They cannot establish parity for arbitrary XAML, fonts, game-owned popups, animations or input behavior.
