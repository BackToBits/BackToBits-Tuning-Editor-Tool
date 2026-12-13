using System.Reflection;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// Describes one [Tunable] field of a type: where it is, how it is labelled and where it is listed.
	/// </summary>
	internal readonly struct TunableFieldDescriptor
	{
		/// <summary>
		/// Creates the descriptor.
		/// </summary>
		/// <param name="field">The tunable field.</param>
		/// <param name="category">Category it is listed under.</param>
		/// <param name="order">Sort key from the attribute.</param>
		/// <param name="label">Display name.</param>
		/// <param name="tooltip">Tooltip text, used for search. Empty when the field has none.</param>
		public TunableFieldDescriptor(FieldInfo field, string category, int order, string label, string tooltip)
		{
			Field = field;
			Category = category;
			Order = order;
			Label = label;
			Tooltip = tooltip;
		}

		/// <summary>
		/// The tunable field. Its name is also its serialized property path.
		/// </summary>
		public FieldInfo Field { get; }

		/// <summary>
		/// Category the field is listed under.
		/// </summary>
		public string Category { get; }

		/// <summary>
		/// Sort key from the attribute.
		/// </summary>
		public int Order { get; }

		/// <summary>
		/// Display name.
		/// </summary>
		public string Label { get; }

		/// <summary>
		/// Tooltip text, used for search. Empty when the field has none.
		/// </summary>
		public string Tooltip { get; }
	}
}
