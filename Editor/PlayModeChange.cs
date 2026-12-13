using System;
using UnityEditor;
using UnityEngine;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// One tunable value changed during Play Mode, and where it belongs in its source prefab.
	/// </summary>
	/// <remarks>
	/// The component is located by its path under the prefab root, its type and its index among same-type components,
	/// because the live object it was tuned on no longer exists once Play Mode ends.
	/// </remarks>
	internal sealed class PlayModeChange
	{
		private PlayModeChange(GameObject sourcePrefab, string componentPath, Type componentType, int componentIndex, string propertyPath)
		{
			SourcePrefab = sourcePrefab;
			ComponentPath = componentPath;
			ComponentType = componentType;
			ComponentIndex = componentIndex;
			PropertyPath = propertyPath;
		}

		/// <summary>
		/// Describes a change on a live component, locating the matching component in the source prefab.
		/// </summary>
		/// <param name="liveComponent">Component the value was tuned on.</param>
		/// <param name="liveRoot">Root of the live prefab instance.</param>
		/// <param name="sourcePrefab">Prefab asset the live root was spawned from.</param>
		/// <param name="propertyPath">Serialized property path of the tuned value.</param>
		/// <returns>The change, without its value yet.</returns>
		public static PlayModeChange Create(Component liveComponent, GameObject liveRoot, GameObject sourcePrefab, string propertyPath)
		{
			Type componentType = liveComponent.GetType();
			string componentPath = AnimationUtility.CalculateTransformPath(liveComponent.transform, liveRoot.transform);
			int componentIndex = Array.IndexOf(liveComponent.GetComponents(componentType), liveComponent);

			return new PlayModeChange(sourcePrefab, componentPath, componentType, componentIndex, propertyPath);
		}

		/// <summary>
		/// Finds the component in the source prefab that this change applies to.
		/// </summary>
		/// <returns>The prefab's component, or null if the prefab's structure no longer matches.</returns>
		public Component FindPrefabComponent()
		{
			if (SourcePrefab == null) return null;

			Transform owner = string.IsNullOrEmpty(ComponentPath) ? SourcePrefab.transform : SourcePrefab.transform.Find(ComponentPath);

			if (owner == null) return null;

			Component[] components = owner.GetComponents(ComponentType);

			return ComponentIndex >= 0 && ComponentIndex < components.Length ? components[ComponentIndex] : null;
		}

		/// <summary>
		/// Whether both changes target the same value of the same prefab.
		/// </summary>
		/// <param name="other">Change to compare with.</param>
		/// <returns>True when they would write to the same property.</returns>
		public bool TargetsSameValueAs(PlayModeChange other)
		{
			return SourcePrefab == other.SourcePrefab && ComponentPath == other.ComponentPath && ComponentType == other.ComponentType
				&& ComponentIndex == other.ComponentIndex && PropertyPath == other.PropertyPath;
		}

		/// <summary>
		/// Prefab asset the change applies to.
		/// </summary>
		public GameObject SourcePrefab { get; }

		/// <summary>
		/// Path of the component's GameObject under the prefab root. Empty for the root itself.
		/// </summary>
		public string ComponentPath { get; }

		/// <summary>
		/// Type of the component holding the value.
		/// </summary>
		public Type ComponentType { get; }

		/// <summary>
		/// Index among components of the same type on that GameObject.
		/// </summary>
		public int ComponentIndex { get; }

		/// <summary>
		/// Serialized property path of the value.
		/// </summary>
		public string PropertyPath { get; }

		/// <summary>
		/// Display name of the value, e.g. "Max Speed".
		/// </summary>
		public string Label { get; set; }

		/// <summary>
		/// Category of the value, e.g. "Movement".
		/// </summary>
		public string Category { get; set; }

		/// <summary>
		/// The tuned value, as SerializedProperty.boxedValue.
		/// </summary>
		public object Value { get; set; }

		/// <summary>
		/// The tuned value, formatted for display.
		/// </summary>
		public string ValueText { get; set; }

		/// <summary>
		/// The prefab's value when Play Mode ended, formatted for display.
		/// </summary>
		public string PrefabValueText { get; set; }

		/// <summary>
		/// Whether the change is ticked for applying.
		/// </summary>
		public bool IsSelected { get; set; } = true;
	}
}
