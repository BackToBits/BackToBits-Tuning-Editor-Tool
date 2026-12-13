using System;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// Draws one tunable value: its field (with the usual Range/Tooltip drawers) and a reset-to-default button.
	/// On prefab variants, a value that overrides the base prefab gets a marker and a revert button.
	/// </summary>
	internal sealed class TunableFieldRow : VisualElement
	{
		private const string ROW_CLASS = "tuning-row";
		private const string FIELD_CLASS = "tuning-row__field";
		private const string RESET_CLASS = "tuning-row__reset";
		private const string REVERT_CLASS = "tuning-row__revert";
		private const string OVERRIDDEN_CLASS = "tuning-row--overridden";

		private readonly TunableEntry _entry;
		private readonly string _searchableText;
		private readonly Button _revertButton;

		/// <summary>
		/// Raised after the value changes through this row, with the row's entry.
		/// </summary>
		public event Action<TunableEntry> ValueChanged;

		/// <summary>
		/// Creates the row and binds it to the entry's property.
		/// </summary>
		/// <param name="entry">The tunable value to draw.</param>
		public TunableFieldRow(TunableEntry entry)
		{
			_entry = entry;
			_searchableText = $"{entry.Descriptor.Label} {entry.Descriptor.Tooltip} {entry.Descriptor.Category} {entry.SourceLabel}".ToLowerInvariant();

			AddToClassList(ROW_CLASS);

			PropertyField valueField = new PropertyField(entry.Property, entry.Descriptor.Label);
			valueField.AddToClassList(FIELD_CLASS);
			valueField.BindProperty(entry.Property);
			valueField.RegisterValueChangeCallback(_ =>
			{
				RefreshOverrideState();
				ValueChanged?.Invoke(_entry);
			});
			Add(valueField);

			_revertButton = new Button(OnRevertClicked) { text = "Revert", tooltip = "Use the base prefab's value again" };
			_revertButton.AddToClassList(REVERT_CLASS);
			Add(_revertButton);

			Button resetButton = new Button(OnResetClicked) { text = "↺", tooltip = "Reset to the default value written in code" };
			resetButton.AddToClassList(RESET_CLASS);
			Add(resetButton);

			RefreshOverrideState();
		}

		/// <summary>
		/// Re-reads whether the value overrides its base prefab, e.g. after Undo, and updates the marker.
		/// </summary>
		public void RefreshOverrideState()
		{
			_entry.Property.serializedObject.UpdateIfRequiredOrScript();
			bool isOverridden = _entry.Property.prefabOverride && !_entry.Property.isDefaultOverride;

			EnableInClassList(OVERRIDDEN_CLASS, isOverridden);
			_revertButton.style.display = isOverridden ? DisplayStyle.Flex : DisplayStyle.None;
		}

		/// <summary>
		/// Shows the row only if it matches the search text (label, tooltip, category or source).
		/// </summary>
		/// <param name="lowerCaseSearch">Search text, already lower-cased. Empty shows the row.</param>
		/// <param name="onlyOverrides">Also hide the row unless it overrides its base prefab.</param>
		/// <returns>True when the row is visible.</returns>
		public bool ApplySearch(string lowerCaseSearch, bool onlyOverrides)
		{
			bool matchesSearch = string.IsNullOrEmpty(lowerCaseSearch) || _searchableText.Contains(lowerCaseSearch);
			bool isVisible = matchesSearch && (!onlyOverrides || IsOverridden);
			style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;

			return isVisible;
		}

		private void OnResetClicked()
		{
			if (!TunableDefaultValues.TryReset(_entry.Property)) return;

			RefreshOverrideState();
			ValueChanged?.Invoke(_entry);
		}

		private void OnRevertClicked()
		{
			PrefabUtility.RevertPropertyOverride(_entry.Property, InteractionMode.UserAction);
			RefreshOverrideState();
			ValueChanged?.Invoke(_entry);
		}

		/// <summary>
		/// The tunable value this row draws.
		/// </summary>
		public TunableEntry Entry => _entry;

		/// <summary>
		/// Whether the value overrides its base prefab (only possible on prefab variants and instances).
		/// </summary>
		public bool IsOverridden => ClassListContains(OVERRIDDEN_CLASS);
	}
}
