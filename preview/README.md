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
