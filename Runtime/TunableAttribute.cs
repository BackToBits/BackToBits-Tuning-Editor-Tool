using System;

namespace BackToBits.Tuning
{
	/// <summary>
	/// Marks a serialized field as designer-tunable, so the Tuning window shows it under the given category.
	/// </summary>
	/// <remarks>
	/// This is deliberately not a PropertyAttribute: Unity draws only one property drawer per field, so it must not displace
	/// [Range] and similar drawers. The field still has to be serializable (public, or private with [SerializeField]).
	/// </remarks>
	[AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
	public sealed class TunableAttribute : Attribute
	{
		/// <summary>
		/// Creates the attribute.
		/// </summary>
		/// <param name="category">Group the field is listed under in the Tuning window, e.g. "Movement".</param>
		public TunableAttribute(string category = "General")
		{
			Category = string.IsNullOrWhiteSpace(category) ? "General" : category;
		}

		/// <summary>
		/// Group the field is listed under in the Tuning window.
		/// </summary>
		public string Category { get; }

		/// <summary>
		/// Sort key inside the category and between categories. Lower comes first; ties keep declaration order.
		/// </summary>
		public int Order { get; set; }

		/// <summary>
		/// Optional display name. Defaults to the field's name, made readable (_maxSpeed becomes "Max Speed").
		/// </summary>
		public string Label { get; set; }
	}
}
