using System;
using System.Collections.Generic;
using UnityEditor;
using Object = UnityEngine.Object;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// Resets tunable values to the defaults written in code, read from hidden untouched instances of each type.
	/// </summary>
	internal static class TunableDefaultValues
	{
		private static readonly Dictionary<Type, Object> _DefaultInstances = new Dictionary<Type, Object>();

		/// <summary>
		/// Copies the code default of a property into it, with Undo.
		/// </summary>
		/// <param name="property">Property of a tunable field.</param>
		/// <returns>True when the default was found and applied.</returns>
		public static bool TryReset(SerializedProperty property)
		{
			Object defaultInstance = GetDefaultInstance(property.serializedObject.targetObject.GetType());

			if (defaultInstance == null) return false;

			using SerializedObject serializedDefaults = new SerializedObject(defaultInstance);
			SerializedProperty defaultProperty = serializedDefaults.FindProperty(property.propertyPath);

			if (defaultProperty == null) return false;

			property.serializedObject.CopyFromSerializedProperty(defaultProperty);
			property.serializedObject.ApplyModifiedProperties();

			return true;
		}

		/// <summary>
		/// Destroys the hidden default instances. Call when the tool closes.
		/// </summary>
		public static void Clear()
		{
			foreach (Object defaultInstance in _DefaultInstances.Values)
			{
				HiddenInstanceFactory.Destroy(defaultInstance);
			}

			_DefaultInstances.Clear();
		}

		private static Object GetDefaultInstance(Type type)
		{
			if (_DefaultInstances.TryGetValue(type, out Object cachedInstance) && cachedInstance != null) return cachedInstance;

			Object defaultInstance = HiddenInstanceFactory.Create(type);
			_DefaultInstances[type] = defaultInstance;

			return defaultInstance;
		}
	}
}
