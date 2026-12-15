# Changelog

## [1.10.0] - 2026-12-15

### Added

- The material keyword list (Material Optimizer and `MaterialEditor.KeywordsGUI`) is now split into two collapsible groups with their counts, "Valid Keywords (n)" and "Invalid Keywords (n)". The second group lists keywords the current shader does not declare (`m_InvalidKeywords`, Unity 2021.2+) and can delete one or all of them.
- Added `EZEditorGUIUtility.SplitPrefixLabelRect` and `EZEditorGUIUtility.FoldoutPropertyField`, which draw a foldout in the label area of a row while keeping its field aligned with `EditorGUILayout.PropertyField`.

### Changed

- Player Builder now snapshots the whole PlayerSettings object before building and restores it afterwards, so settings changed by build hooks are restored too.
- Material Optimizer now expands and collapses each material group (Tex Envs, Floats, Colors, Valid and Invalid Keywords) for all listed materials at once, and adds Expand All and Collapse All buttons. Single textures still expand individually. Material inspectors keep their per-material state.
- Material property groups show their property counts, for example "All Floats (12)".
- Texture, float and color rows in material property lists now line up with standard property fields and scale with the window, instead of using fixed widths inside horizontal layouts. Material Optimizer uses the Inspector's proportional label width.
- Asset List Renamer renames in two phases (temporary names first, then final names), so assets in the list can swap or shift names. It only cancels when two assets get the same name or a target is taken by an asset outside the list. All renames are batched into one asset database update.
- Hierarchy Diff Checker keeps its target and source per window and across script reloads (no longer static fields). It checks paths with a hash set instead of scanning every path for each row, and restores the GUI background color after drawing.
- `TransformExt.CopyTRSFrom` registers one full hierarchy undo at the root instead of one for every level.
- EditorPrefs Editor "Delete All" and Script Template Manager "Apply Patterns" and template "Delete" end the GUI pass after their confirmation dialog, avoiding layout errors after the modal dialog.
- Script Statistics shows per-file progress and can be canceled. The result table header uses two lines and shows total and valid line counts in separate columns.
- Material Map lists the target model's source materials with their current (remapped or imported) material, and its list header reads Source Material / Material.

### Fixed

- Script Statistics no longer counts a file more than once when include paths or file patterns overlap, exclude paths only match whole folders (`Assets/Plugins` no longer excludes `Assets/PluginsExtra`), and proportions are 0 instead of NaN when there are no valid lines.
- Material Map no longer throws when the target is not a model or the inspector opens before the asset was validated; it looks up the model importer when applying instead of caching it.
- Copy List applies blacklist patterns to relative paths and path segments, compiles valid patterns once per operation, creates missing destination folders, skips identical source and destination paths, rejects copying a folder into itself or a subfolder, reports a result summary, and always clears its progress bar.

## [1.9.0] - 2026-12-14

### Breaking Changes

- Raised the minimum supported Unity version to 2022.3. The samples are maintained with Unity 2022.3.

### Changed

- `README.md` is now the English documentation; the Chinese documentation moved to `README.zh-Hans.md`.
- The Bundle Builder's default build options are now `None` instead of the obsolete `DeterministicAssetBundle`, which is always enabled in the current AssetBundle build system.

### Removed

- Removed Asset Reference Viewer. It only searched loaded scenes and forward dependencies; use a project-wide reference tool such as [FR2 (Find Reference 2)](https://assetstore.unity.com/packages/tools/utilities/find-reference-2-59092) for reverse lookups.

### Fixed

- Fixed nested property drawers keeping a stale target after Undo, prefab revert or script assignment, which could apply edits to the previously referenced object.
- Fixed the Material Map "Apply Material Map" button calling a method that does not exist.
- Fixed the material keyword UI throwing on Unity 2021.2+ materials, which no longer serialize `m_ShaderKeywords`; removing a keyword no longer corrupts longer keywords that contain it.
- Player Builder now restores the PlayerSettings it changes through the PlayerSettings API, even when the build or a copy list throws, instead of rewriting `ProjectSettings.asset` on disk.
- Image Canvas Tool now reads sizes and pixels from the source image instead of the imported texture, so overwriting no longer writes downscaled or compressed pixels back to the original.
- Fixed Hierarchy Diff Checker throwing after the hierarchy changed or while a root was unset.
- Copy List now copies folders recursively and builds correct destination paths when the source path ends with a separator.
- Bundle Builder force rebuild refuses empty, project-root and protected project folders and asks before deleting the output folder; `.meta` files and scripts are no longer passed as assets; `All Subfolders` mode now includes files directly in the root folder; pre/post-build hooks are found with `TypeCache`, including non-public classes.
- Script Statistics no longer leaves the progress bar open when there are no files or an error occurs.
- Image Capture no longer leaks render textures and textures, falls back to RGBA32 for unsupported formats, saves to `EZScreenshots` when the output folder is empty, and no longer overwrites captures taken within the same second.
- Asset List Renamer checks for name conflicts before renaming and reports rename errors instead of leaving a partial rename.
- Added confirmations before EditorPrefs "Delete All", clearing the persistent data folder and deleting script templates.

## [1.8.0] - 2026-12-01

### Added

- Added Folder Structure Tool to remove subfolders or create subfolders from filename ranges or separators.
- Added path previews, conflict checks, confirmation, and bilingual instructions for folder operations.

## [1.7.1] - 2026-12-01

### Changed

- Hide Renamer action buttons and show a message when no corresponding assets or scene objects are selected.
- Rename the Renamer's Collapse option to Merge Same Names to clarify its effect.

## [1.7.0] - 2026-12-01

### Changed

- Use natural sorting for the Renamer asset list and warn about conflicting destination paths before renaming.
- Preserve naming rules after renaming and place action buttons inside their expandable lists.
- Updated the language menu to use a bilingual name.

## [1.6.0] - 2026-11-30

### Removed

- Removed the Image Canvas Tool shortcut from image Inspectors; canvas operations remain available in the tool window.

## [1.5.0] - 2026-11-30

### Changed

- Extended Image Canvas Tool with multiple-of-4, 5, 6, 8, 10 and 12, power-of-two, and custom canvas size modes.
- Collect selected images and folders together, with an optional recursive folder scan and collapsible folder groups.
- Save processed copies by default; folder results preserve the relative directory structure. Confirm before cropping and show processing results.
- Use natural sorting for image and folder paths and support source overwriting as an explicit option.
- Changed the image Inspector shortcut to create a processed copy rather than overwrite the source.

## [1.4.0] - 2026-11-26

### Added

- Moved script template management, personal replacement patterns, and template samples from EZProjectSettings.
- Added bilingual support to editor windows and localized window titles.
- Added scene font viewing and replacement for UGUI Text and optional TextMeshPro components.
- Added Unix timestamp and tick parsing to Time Panel.

### Changed

- Improved asset, hierarchy, shader keyword, and Animator Controller tool descriptions and controls.
- Reorganized script tools and their localization entries.

## [1.3.0] - 2026-11-24

### Changed

- Bundle names now default to the selected folder name instead of the full `Assets` path.
- Split Bundle names are generated from folder names with underscores replacing path separators.

## [1.2.0] - 2026-11-24

### Added

- Added `Single`, `DirectSubfolders`, and `AllSubfolders` Bundle Builder modes.
- Added support for adding multiple Bundle Builder sources by dragging folders onto the Bundle List.

### Changed

- Bundle names now default to the selected folder path.
- Generated Bundle names replace path separators with underscores when using a split mode.
- Replaced the Bundle Builder file search option with an explicit Bundle build mode.

## [1.1.0] - 2026-11-24

### Added

- Added a current platform button to the Bundle Builder and Player Builder quick build controls.
- Added folder asset references for Bundle Builder bundle source directories.

### Changed

- Reordered Quick Build and Build controls in the Bundle Builder and Player Builder inspectors.
- Changed Bundle Builder file list output from JSON Lines to `_files.json`.
- Removed the configurable file list name and the copy to `Assets/Resources`.
- Updated the package sample to use folder references for bundle sources.

## [1.0.3] - 2026-11-20

### Added

- Added lightweight editor localization with Chinese and English language options.
- Moved localization text back into `EZLocalization.cs` for the bilingual implementation.
- Added the `EditorPrefs Editor` window for viewing, editing, and deleting EditorPrefs data on Windows.
- Added the `Scene Object Active Toggle` menu for enabling or disabling GameObject Active toggles in the Hierarchy.
- Added editor-local persistence for Image Canvas Tool preferences, Asset Reference Viewer recursion, and Material Optimizer property names.
- Grouped localization entries by editor window class names in `EZLocalization.cs`.
- Added Chinese localization support for the `Renamer` window.
- Removed the System language option; English is now the default language.
- Added the `Image Canvas Tool` editor window for checking image resolutions in a selected folder.
- Added an image Inspector button for expanding the current image canvas to a multiple of 4.
- Added three image collection scopes to the `Image Canvas Tool`.
- Added custom asset samples for Bundle Builder, Image Capture, Player Builder, and Script Statistics.
- Added sample documentation images and registered the demo in `package.json`.
- Added the Material Map sample with its model, materials, and test scene.

### Changed

- Renamed the window menu to `Image Canvas Tool` and grouped it with asset processing tools.
- Renamed the implementation scripts to match the `Image Canvas Tool` feature name.
- Improved Image Capture messages for Play Mode and Target Camera requirements.
- Clarified Script Statistics naming and result column headers.
- Added WebGL and explicit Win32/Win64 quick build buttons to Bundle Builder and Player Builder.
- Updated the README screenshots and custom asset descriptions.

## [1.0.1] - 2026-11-19

### Documentation

- Reorganized the Chinese and English README window descriptions by menu category.
- Updated window and custom asset names to use their Unity menu names.
- Improved the Chinese descriptions and synchronized the English documentation.
