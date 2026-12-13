using UnityEditor;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// One tunable value on one object: the serialized property to edit plus how to present it.
	/// </summary>
	internal sealed class TunableEntry
	{
		/// <summary>
		/// Creates the entry.
		/// </summary>
		/// <param name="property">Serialized property of the tunable field on its owner.</param>
		/// <param name="descriptor">Field description from the registry.</param>
		/// <param name="sourceLabel">Where the value lives, e.g. "PlayerJump" or "PlayerLook (BodyVisual)".</param>
		public TunableEntry(SerializedProperty property, TunableFieldDescriptor descriptor, string sourceLabel)
		{
			Property = property;
			Descriptor = descriptor;
			SourceLabel = sourceLabel;
		}

		/// <summary>
		/// Serialized property of the tunable field on its owner.
		/// </summary>
		public SerializedProperty Property { get; }

		/// <summary>
		/// Field description from the registry.
		/// </summary>
		public TunableFieldDescriptor Descriptor { get; }

		/// <summary>
		/// Where the value lives, e.g. "PlayerJump" or "PlayerLook (BodyVisual)".
		/// </summary>
		public string SourceLabel { get; }
	}
}
