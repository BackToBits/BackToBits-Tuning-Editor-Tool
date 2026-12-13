using System;
using UnityEditor;
using UnityEngine;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// One tunable value changed during Play Mode, and where it belongs in its source prefab.
	/// </summary>
	/// <remarks>
	/// The component is located by its address under the prefab root, because the live object it was tuned on no longer
	/// exists once Play Mode ends. Serializable so pending changes survive script recompiles and Editor restarts.
	/// </remarks>
	[Serializable]
	internal sealed class PlayModeChange
	{
		[SerializeField] private GameObject _sourcePrefab;
		[SerializeField] private TunableComponentAddress _componentAddress;
		[SerializeField] private TunableValueSnapshot _value;
		[SerializeField] private string _label;
		[SerializeField] private string _category;
		[SerializeField] private string _valueText;
		[SerializeField] private string _prefabValueText;
		[SerializeField] private bool _isSelected = true;

		/// <summary>
		/// Describes a change on a live component, to be applied to the matching component of the source prefab.
		/// </summary>
		/// <param name="liveComponent">Component the value was tuned on.</param>
		/// <param name="liveRoot">Root of the live prefab instance.</param>
		/// <param name="sourcePrefab">Prefab asset the live root was spawned from.</param>
		/// <param name="liveProperty">The tuned property on the live component, used to snapshot its value.</param>
		/// <param name="descriptor">Field description, for display.</param>
		/// <returns>The change.</returns>
		public static PlayModeChange Create(Component liveComponent, GameObject liveRoot, GameObject sourcePrefab,
			SerializedProperty liveProperty, TunableFieldDescriptor descriptor)
		{
			return new PlayModeChange
			{
				_sourcePrefab = sourcePrefab,
				_componentAddress = TunableComponentAddress.Create(liveComponent, liveRoot.transform),
				_value = TunableValueSnapshot.Capture(liveProperty),
				_label = descriptor.Label,
				_category = descriptor.Category
			};
		}

		/// <summary>
		/// Finds the component in the source prefab that this change applies to.
		/// </summary>
		/// <returns>The prefab's component, or null if the prefab or its structure no longer matches.</returns>
		public Component FindPrefabComponent()
		{
			return _componentAddress.FindIn(_sourcePrefab);
		}

		/// <summary>
		/// Whether both changes target the same value of the same prefab.
		/// </summary>
		/// <param name="other">Change to compare with.</param>
		/// <returns>True when they would write to the same property.</returns>
		public bool TargetsSameValueAs(PlayModeChange other)
		{
			return _sourcePrefab == other._sourcePrefab && _componentAddress.Matches(other._componentAddress) && PropertyPath == other.PropertyPath;
		}

		/// <summary>
		/// Stores how the value and the prefab's value read, for the review list.
		/// </summary>
		/// <param name="valueText">The tuned value, formatted.</param>
		/// <param name="prefabValueText">The prefab's value when Play Mode ended, formatted.</param>
		public void SetDisplayTexts(string valueText, string prefabValueText)
		{
			_valueText = valueText;
			_prefabValueText = prefabValueText;
		}

		/// <summary>
		/// Prefab asset the change applies to. Null if it was deleted.
		/// </summary>
		public GameObject SourcePrefab => _sourcePrefab;

		/// <summary>
		/// Short name of the component type, for display even when the type no longer exists.
		/// </summary>
		public string ComponentTypeDisplayName => _componentAddress.TypeDisplayName;

		/// <summary>
		/// The tuned value.
		/// </summary>
		public TunableValueSnapshot Value => _value;

		/// <summary>
		/// Serialized property path of the value.
		/// </summary>
		public string PropertyPath => _value.PropertyPath;

		/// <summary>
		/// Display name of the value, e.g. "Max Speed".
		/// </summary>
		public string Label => _label;

		/// <summary>
		/// Category of the value, e.g. "Movement".
		/// </summary>
		public string Category => _category;

		/// <summary>
		/// The tuned value, formatted for display.
		/// </summary>
		public string ValueText => _valueText;

		/// <summary>
		/// The prefab's value when Play Mode ended, formatted for display.
		/// </summary>
		public string PrefabValueText => _prefabValueText;

		/// <summary>
		/// Whether the change is ticked for applying.
		/// </summary>
		public bool IsSelected
		{
			get => _isSelected;
			set => _isSelected = value;
		}
	}
}
