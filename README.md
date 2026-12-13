# BackToBits Tuning

A designer-facing **Tuning window** for Unity. Programmers mark the fields designers should touch with
`[Tunable("Category")]`; designers pick a prefab and get one clean, searchable list grouped by category instead of digging
through every component.

- Tune prefabs and ScriptableObject settings assets, with search, reset to code defaults, and an asset sidebar.
- Tune live objects in Play Mode and apply the changes to their prefab when you stop.
- Copy and paste values between prefabs, and see which values a prefab variant overrides.
- Works with Mirror-spawned objects out of the box, and with any spawning system through one hook.

## Install

Requires Unity 6.7 (6000.7) or newer.

**Window → Package Manager → + → Install package from git URL…** and paste:

```
https://github.com/BackToBits/BackToBits-Tuning-Editor-Tool.git#v0.3.0
```

Or add it to `Packages/manifest.json`:

```json
"com.backtobits.tuning": "https://github.com/BackToBits/BackToBits-Tuning-Editor-Tool.git#v0.3.0"
```

Always pin a release tag (`#vX.Y.Z`) so every teammate gets the same version. To update, change the tag. Available
versions are listed in the [changelog](CHANGELOG.md).

## Quick start

```csharp
using BackToBits.Tuning;
using UnityEngine;

public sealed class PlayerMovement : MonoBehaviour
{
	[Tunable("Movement")]
	[Tooltip("Top horizontal speed, in meters per second.")]
	[Range(0.5f, 15f)]
	[SerializeField] private float _maxSpeed = 5f;
}
```

Then open **Tools → BackToBits → Tuning** and select the prefab. Scripts in an assembly definition must reference
`BackToBits.Tuning`. The **Basic Usage** sample (Package Manager → Samples) shows a component and a settings asset.

The full manual is in [Documentation~/index.md](Documentation~/index.md).

## Package layout

| Folder | Assembly | Contents |
|---|---|---|
| `Runtime/` | `BackToBits.Tuning` | `TunableAttribute` |
| `Editor/` | `BackToBits.Tuning.Editor` | Tuning window and its helpers (Editor only) |
| `Editor/Integrations/Mirror/` | `BackToBits.Tuning.Editor.Mirror` | Mirror spawned-object support (only when `MIRROR` is defined) |
| `Tests/Editor/` | `BackToBits.Tuning.Editor.Tests` | Edit Mode tests (only when tests are enabled for the package) |
| `Samples~/BasicUsage/` | `BackToBits.Tuning.Samples.BasicUsage` | Importable example scripts |
| `Documentation~/` | | Manual |

`BackToBits.Tuning` and `BackToBits.Tuning.Editor` are auto-referenced, so projects without assembly definitions can use
the attribute and register prefab sources. The runtime assembly has no engine references and ships in builds at no cost.

## Contributing

- Follow the BackToBits coding guidelines (namespaces under `BackToBits.Tuning`, one goal per file, tabs, 160 columns).
- Commit every `.meta` file: packages installed from git are read-only, so Unity cannot generate them.
- Add a [changelog](CHANGELOG.md) entry, bump `version` in `package.json` and tag the release `vX.Y.Z`.

## License

Proprietary. Copyright © 2026 BackToBits Studio. See [LICENSE.md](LICENSE.md).
