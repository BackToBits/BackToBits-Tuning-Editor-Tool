# BackToBits Tuning manual

The Tuning window lists the `[Tunable]` values of a prefab or settings asset in one searchable list, grouped by category.
Programmers decide which values appear; designers tune them without digging through every component.

- [For programmers](#for-programmers)
- [For designers](#for-designers)
- [Tuning while playing](#tuning-while-playing)
- [Runtime-spawned objects](#runtime-spawned-objects)
- [Tests](#tests)
- [Troubleshooting](#troubleshooting)

## For programmers

```csharp
using BackToBits.Tuning;

[Header("Speed")]
[Tunable("Movement")]
[Tooltip("Top horizontal speed, in meters per second.")]
[Range(0.5f, 15f)]
[SerializeField] private float _maxSpeed = 5f;
```

- Scripts in an **assembly definition** must add `BackToBits.Tuning` to its references to use `[Tunable]`. Scripts without
  an asmdef (Assembly-CSharp) get it automatically. The window finds tunable fields in every loaded assembly.
- Fields inherited from base classes are listed too, including generic bases (`MovementBase<T>`), base fields first.
- The field must be serializable: `public`, or `private` with `[SerializeField]`. Invalid uses are logged as warnings and skipped.
- `[Range]`, `[Tooltip]`, `[Min]` and other drawers keep working; `[Tunable]` is not a drawer.
- Optional named arguments: `Order` (sort key, lower first) and `Label` (display name override).
- Only mark values designers should tune. Wiring (references, input actions, layers) stays in the regular Inspector.
- Read tunable values when you use them, not once in `Awake`, so changes made while playing take effect immediately.

## For designers

Open **Tools → BackToBits → Tuning** and pick a prefab in the **Assets** sidebar, or select one in the Project window
(or any instance of it in a scene).

- Values are grouped by category. The grey text next to a category says which component stores its values; when a
  category mixes components, each group gets a small heading instead.
- Type in the search box to filter by name, tooltip, category or component.
- **↺** resets a value to the default written in code.
- Selecting a scene instance edits its **prefab asset**, so every instance gets the change. Changes are saved automatically.
- **Lock** keeps the current prefab while you click around. **Ping** shows it in the Project window.
- Inside Prefab Mode, the open prefab is edited instead.
- The **Assets** sidebar lists every prefab and settings asset with tunable values; filter it by name, ↻ rescans.
- **Copy** takes every value of the current prefab; **Paste** writes them into another one (matching components by place,
  or by type when the hierarchy differs). Paste is one Undo step.
- On prefab **variants**, values that override the base have a blue bar and a **Revert** button.
  **Overrides only** lists just those.

### Tuning while playing

1. Enter Play Mode and select the object in the Hierarchy (e.g. the spawned player). The header says
   `(live, from Player_Prefab)`.
2. Tune it; changes take effect immediately.
3. Stop playing. The window opens with every value you changed, shown as `prefab value → tuned value`.
4. Untick what you don't want and press **Apply selected** (unticked values are discarded), or **Discard** everything.

Only values changed through the Tuning window are offered. Pending changes survive script recompiles and Editor restarts
(they are kept in `Library/`, per user) until you apply or discard them.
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

## Tests

Edit Mode tests live in `Tests/Editor` (assembly `BackToBits.Tuning.Editor.Tests`). They show in the Test Runner while the
package is embedded. When it is installed from git, add it to the project's `Packages/manifest.json` to run them:

```json
"testables": [ "com.backtobits.tuning" ]
```

## Troubleshooting

| Symptom | Cause and fix |
|---|---|
| A field is missing from the window | It needs `[Tunable]` and must be serializable. Check the Console for a `[Tunable] … is ignored` warning. |
| `The type or namespace 'Tunable' could not be found` | The script's assembly definition must reference `BackToBits.Tuning`. |
| A prefab is missing from the **Assets** sidebar | Only assets under `Assets/` are listed. Press ↻ to rescan. |
| Play Mode changes are not offered | The live object must come from a known prefab (see [Runtime-spawned objects](#runtime-spawned-objects)), and the value must be changed through the Tuning window. |
| A change was skipped with a warning when applying | The prefab's hierarchy changed since Play Mode (a child was renamed, moved or removed). |
