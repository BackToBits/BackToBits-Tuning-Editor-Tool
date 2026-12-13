using System;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// Draws one tunable value: its field (with the usual Range/Tooltip drawers), where it lives, and a reset-to-default button.
	/// </summary>
	internal sealed class TunableFieldRow : VisualElement
	{
		private const string ROW_CLASS = "tuning-row";
		private const string FIELD_CLASS = "tuning-row__field";
		private const string SOURCE_CLASS = "tuning-row__source";
		private const string RESET_CLASS = "tuning-row__reset";

		private readonly TunableEntry _entry;
		private readonly string _searchableText;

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
			valueField.RegisterValueChangeCallback(_ => ValueChanged?.Invoke(_entry));
			Add(valueField);

			Label sourceLabel = new Label(entry.SourceLabel) { tooltip = $"Stored on {entry.SourceLabel}" };
			sourceLabel.AddToClassList(SOURCE_CLASS);
			Add(sourceLabel);

			Button resetButton = new Button(OnResetClicked) { text = "↺", tooltip = "Reset to the default value written in code" };
			resetButton.AddToClassList(RESET_CLASS);
			Add(resetButton);
		}

		/// <summary>
		/// Shows the row only if it matches the search text (label, tooltip, category or source).
		/// </summary>
		/// <param name="lowerCaseSearch">Search text, already lower-cased. Empty shows the row.</param>
		/// <returns>True when the row is visible.</returns>
		public bool ApplySearch(string lowerCaseSearch)
		{
			bool isVisible = string.IsNullOrEmpty(lowerCaseSearch) || _searchableText.Contains(lowerCaseSearch);
			style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;

			return isVisible;
		}

		private void OnResetClicked()
		{
			if (TunableDefaultValues.TryReset(_entry.Property)) ValueChanged?.Invoke(_entry);
		}
	}
}
