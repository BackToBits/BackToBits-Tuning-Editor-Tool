# BackToBits Tuning

A designer-facing **Tuning window** for Unity. Programmers mark the fields designers should touch with `[Tunable("Category")]`;
designers select a prefab and get one clean, searchable list grouped by category instead of digging through every component.

## Install

Unity 6.7 (6000.7) or newer.

**Package Manager → + → Add package from git URL…** and paste one of:

```
https://github.com/<org>/BackToBitsStudio.git                                  # package at the repository root
https://github.com/<org>/BackToBitsStudio.git?path=/Packages/com.backtobits.tuning   # package in a subfolder
https://github.com/<org>/BackToBitsStudio.git#v0.2.0                           # pin a release tag (recommended)
```

Or add it to `Packages/manifest.json`:

```json
"com.backtobits.tuning": "https://github.com/<org>/BackToBitsStudio.git#v0.2.0"
```

Code that uses `[Tunable]` must reference the `BackToBits.Tuning` assembly in its `.asmdef`.

## For programmers

```csharp
using BackToBits.Tuning;

[Header("Speed")]
[Tunable("Movement")]
[Tooltip("Top horizontal speed, in meters per second.")]
[Range(0.5f, 15f)]
[SerializeField] private float _maxSpeed = 5f;
```

- The field must be serializable: `public`, or `private` with `[SerializeField]`. Invalid uses are logged as warnings and skipped.
- `[Range]`, `[Tooltip]`, `[Min]` and other drawers keep working; `[Tunable]` is not a drawer.
- Optional named arguments: `Order` (sort key, lower first) and `Label` (display name override).
- Only mark values designers should tune. Wiring (references, input actions, layers) stays in the regular Inspector.
- Read tunable values when you use them, not once in `Awake`, so changes made while playing take effect immediately.

## For designers

Open **Tools → BackToBits → Tuning** and select a prefab (in the Project window, or any instance of it in a scene).

- Values are grouped by category; the grey text on the right says which component stores each value.
- Type in the search box to filter by name, tooltip, category or component.
- **↺** resets a value to the default written in code.
- Selecting a scene instance edits its **prefab asset**, so every instance gets the change. Changes are saved automatically.
- **Lock** keeps the current prefab while you click around. **Ping** shows it in the Project window.
- Inside Prefab Mode, the open prefab is edited instead.
- Prefab variants work as usual: changed values show in bold and can be reverted from the right-click menu.

### Tuning while playing

1. Enter Play Mode and select the object in the Hierarchy (e.g. the spawned player). The header says
   `(live, from Player_Prefab)`.
2. Tune it; changes take effect immediately.
3. Stop playing. The window opens with every value you changed, shown as `prefab value → tuned value`.
4. Untick what you don't want and press **Apply selected** (unticked values are discarded), or **Discard** everything.

Only values changed through the Tuning window are offered. Apply or discard them before scripts recompile, or they are lost.
Selecting the prefab asset while playing edits the asset directly; objects already spawned keep their old values.

## Runtime-spawned objects

To apply Play Mode changes, the tool must know which prefab a live object came from. It checks, in order:

1. The Editor prefab link (instances placed in a scene).
2. Registered resolvers. The package ships one for **Mirror** (`Editor/Integrations/Mirror`, compiled only when `MIRROR` is defined).
3. The object's name: `Player_Prefab(Clone)` matches the prefab asset `Player_Prefab` if exactly one prefab has that name.

For other spawning systems, register a resolver from an editor script:

```csharp
[InitializeOnLoad]
internal static class MyPoolPrefabSource
{
	static MyPoolPrefabSource()
	{
		TuningPrefabSources.Register(liveObject => MyPool.GetSourcePrefab(liveObject));
	}
}
```

## Package layout

| Folder | Assembly | Contents |
|---|---|---|
| `Runtime/` | `BackToBits.Tuning` | `TunableAttribute` |
| `Editor/` | `BackToBits.Tuning.Editor` | Tuning window and its helpers (Editor only) |
| `Editor/Integrations/Mirror/` | `BackToBits.Tuning.Editor.Mirror` | Mirror spawned-object support (only when `MIRROR` is defined) |

Keep every `.meta` file in the repository: packages installed from git are read-only, so Unity cannot generate them.
