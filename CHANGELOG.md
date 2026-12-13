# Changelog

All notable changes to this package are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/)
and the package uses [Semantic Versioning](https://semver.org/).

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
