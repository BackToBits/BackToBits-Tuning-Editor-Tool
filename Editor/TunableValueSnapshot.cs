using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// A saved copy of one serialized value that survives script recompiles and Editor restarts, and can be written into
	/// the same property of another object.
	/// </summary>
	/// <remarks>
	/// Stores the owner's full state as JSON and the property path. Restoring loads the JSON into a hidden scratch instance
	/// and copies that one property, so every property type Unity serializes is supported.
	/// </remarks>
	[Serializable]
	internal sealed class TunableValueSnapshot
	{
		[SerializeField] private string _ownerTypeName;
		[SerializeField] private string _ownerJson;
		[SerializeField] private string _propertyPath;

		/// <summary>
		/// Takes a snapshot of a property's current value.
		/// </summary>
		/// <param name="property">Property to copy. Its serialized object must have no unapplied changes.</param>
		/// <returns>The snapshot.</returns>
		public static TunableValueSnapshot Capture(SerializedProperty property)
		{
			Object owner = property.serializedObject.targetObject;

			return new TunableValueSnapshot
			{
				_ownerTypeName = owner.GetType().AssemblyQualifiedName,
				_ownerJson = EditorJsonUtility.ToJson(owner),
				_propertyPath = property.propertyPath
			};
		}

		/// <summary>
		/// Writes the saved value into a property of the same path, with Undo.
		/// </summary>
		/// <param name="target">Property to overwrite. Its serialized object gets its changes applied.</param>
		/// <returns>True when the target's value changed; false when it already matched or the value could not be restored.</returns>
		public bool TryApplyTo(SerializedProperty target)
		{
			Type ownerType = Type.GetType(_ownerTypeName);

			if (ownerType == null || target.propertyPath != _propertyPath) return false;

			Object scratchInstance = HiddenInstanceFactory.Create(ownerType);

			if (scratchInstance == null) return false;

			try
			{
				EditorJsonUtility.FromJsonOverwrite(_ownerJson, scratchInstance);

				using SerializedObject scratchObject = new SerializedObject(scratchInstance);
				SerializedProperty savedProperty = scratchObject.FindProperty(_propertyPath);

				if (savedProperty == null) return false;

				target.serializedObject.CopyFromSerializedProperty(savedProperty);

				return target.serializedObject.ApplyModifiedProperties();
			}
			finally
			{
				HiddenInstanceFactory.Destroy(scratchInstance);
			}
		}

		/// <summary>
		/// Serialized property path of the saved value.
		/// </summary>
		public string PropertyPath => _propertyPath;
	}
}
