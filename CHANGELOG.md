# Changelog

All notable changes to this package are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/)
and the package uses [Semantic Versioning](https://semver.org/).

## [0.3.0] - 2026-12-13

### Added
- **Assets** sidebar listing every prefab and ScriptableObject asset under `Assets/` with `[Tunable]` fields, with a name
  filter and rescan. Kept up to date incrementally as assets are imported, moved or deleted.
- **Copy / Paste** of all tunable values between targets, matching components by path, type and index (falling back to
  the only copied component of that type). One Undo step.
- Prefab variant support: overriding values show a blue bar and a **Revert** button; an **Overrides only** filter.
- Edit Mode tests (`Tests/Editor`, assembly `BackToBits.Tuning.Editor.Tests`).
- Window tab icon (`Editor/Icons`, light and dark skin variants).
- Release packaging: `LICENSE.md` (proprietary), manual in `Documentation~/`, **Basic Usage** sample in `Samples~/`, and
  documentation, changelog, license and author metadata in `package.json`. Distributed from
  `github.com/BackToBits/BackToBits-Tuning-Editor-Tool`.

### Changed
- The window is one split view; the main toolbar sits above the tuning list instead of across the whole window.
- The component storing the values is named once per category (or per group) instead of on every row.
- Pending Play Mode changes are stored in `Library/BackToBitsTuning/` and survive script recompiles and Editor restarts.
- Values are stored and restored through a JSON snapshot of their owner, so every serializable field type can be applied.

### Fixed
- `[Tunable]` fields declared in generic base classes were not found.

## [0.2.0] - 2026-12-13

### Added
- Play Mode tuning: selecting a scene object while playing tunes the live instance; when Play Mode ends, the window opens with
  the changed values (`prefab value → tuned value`) to apply to the source prefab or discard. Applying is one Undo step.
- `TuningPrefabSources.Register` to tell the tool which prefab a runtime-spawned object came from.
- Mirror integration (compiled only when `MIRROR` is defined): spawned objects are matched to their prefab by `NetworkIdentity.assetId`.
- Fallback match of `Name(Clone)` objects to the single prefab asset with that name.

## [0.1.0] - 2026-12-13

### Added
- Requires Unity 6.7 (6000.7) or newer.
- `[Tunable("Category")]` attribute with optional `Order` and `Label`.
- Tuning window (**Tools → BackToBits → Tuning**): edits the selected prefab asset's tunable values, grouped by category.
- Search by name, tooltip, category or component; reset to code default; lock and ping; auto-save of prefab and settings assets.
- Warnings for `[Tunable]` fields Unity cannot serialize.
