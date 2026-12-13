# Changelog

All notable changes to this package are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/)
and the package uses [Semantic Versioning](https://semver.org/).

## [0.1.0] - 2026-12-13

### Added
- Requires Unity 6.7 (6000.7) or newer.
- `[Tunable("Category")]` attribute with optional `Order` and `Label`.
- Tuning window (**Tools → BackToBits → Tuning**): edits the selected prefab asset's tunable values, grouped by category.
- Search by name, tooltip, category or component; reset to code default; lock and ping; auto-save of prefab and settings assets.
- Warnings for `[Tunable]` fields Unity cannot serialize.
