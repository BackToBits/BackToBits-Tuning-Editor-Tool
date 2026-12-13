using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// Collects the tunable entries of a tuning target: every component in a GameObject hierarchy, or a single ScriptableObject.
	/// </summary>
	internal static class TunableEntryCollector
	{
		/// <summary>
		/// Collects the target's tunable entries.
		/// </summary>
		/// <param name="target">A GameObject (its children are included) or a ScriptableObject.</param>
		/// <param name="serializedObjects">Receives every SerializedObject created, so the caller can dispose them.</param>
		/// <returns>Entries in component order, then declaration order.</returns>
		public static List<TunableEntry> Collect(Object target, List<SerializedObject> serializedObjects)
		{
			List<TunableEntry> entries = new List<TunableEntry>();

			if (target is GameObject rootObject)
			{
				foreach (Component component in rootObject.GetComponentsInChildren<Component>(true))
				{
					if (component == null) continue; // Missing script

					string sourceLabel = GetSourceLabel(component, rootObject.transform);
					CollectFromObject(component, sourceLabel, entries, serializedObjects);
				}
			}
			else if (target is ScriptableObject settingsAsset)
			{
				CollectFromObject(settingsAsset, settingsAsset.GetType().Name, entries, serializedObjects);
			}

			return entries;
		}

		/// <summary>
		/// Lists the objects that own the target's tunable values. Comparing two lists tells whether tunable components were
		/// added, removed or reordered.
		/// </summary>
		/// <param name="target">A GameObject or ScriptableObject.</param>
		/// <returns>The owners in component order. Empty when the target is null.</returns>
		public static List<Object> GetTunableOwners(Object target)
		{
			List<Object> owners = new List<Object>();

			if (target is not GameObject rootObject)
			{
				if (target != null) owners.Add(target);

				return owners;
			}

			foreach (Component component in rootObject.GetComponentsInChildren<Component>(true))
			{
				if (component != null && TunableFieldRegistry.GetFields(component.GetType()).Count > 0) owners.Add(component);
			}

			return owners;
		}

		private static void CollectFromObject(Object owner, string sourceLabel, List<TunableEntry> entries, List<SerializedObject> serializedObjects)
		{
			IReadOnlyList<TunableFieldDescriptor> fields = TunableFieldRegistry.GetFields(owner.GetType());

			if (fields.Count == 0) return;

			SerializedObject serializedOwner = new SerializedObject(owner);
			serializedObjects.Add(serializedOwner);

			foreach (TunableFieldDescriptor field in fields)
			{
				SerializedProperty property = serializedOwner.FindProperty(field.Field.Name);

				if (property != null) entries.Add(new TunableEntry(property, field, sourceLabel)); // Null when the field's type isn't serializable
			}
		}

		private static string GetSourceLabel(Component component, Transform root)
		{
			string componentName = ObjectNames.NicifyVariableName(component.GetType().Name);

			if (component.transform == root) return componentName;

			return $"{componentName} ({AnimationUtility.CalculateTransformPath(component.transform, root)})";
		}
	}
}
