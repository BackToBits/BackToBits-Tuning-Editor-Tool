using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// Creates toolbar search fields that stretch with their pane instead of keeping Unity's fixed width, and show a
	/// placeholder so several search fields can be told apart.
	/// </summary>
	internal static class TuningSearchField
	{
		private const float MIN_WIDTH = 60f;

		/// <summary>
		/// Creates a stretching search field.
		/// </summary>
		/// <param name="placeholder">Grey hint shown while the field is empty, e.g. "Search values".</param>
		/// <param name="tooltip">Tooltip of the field.</param>
		/// <returns>The search field.</returns>
		public static ToolbarSearchField Create(string placeholder, string tooltip)
		{
			ToolbarSearchField searchField = new ToolbarSearchField { tooltip = tooltip };
			searchField.style.width = StyleKeyword.Auto;
			searchField.style.flexGrow = 1;
			searchField.style.flexShrink = 1;
			searchField.style.minWidth = MIN_WIDTH;

			TextField textField = searchField.Q<TextField>();

			if (textField != null)
			{
				textField.textEdition.placeholder = placeholder;
				textField.textEdition.hidePlaceholderOnFocus = true;
			}

			return searchField;
		}
	}
}
