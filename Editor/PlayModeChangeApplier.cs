using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// Writes Play Mode changes into their source prefab assets, as one Undo step, and saves the prefabs.
	/// </summary>
	internal static class PlayModeChangeApplier
	{
		private const string UNDO_NAME = "Apply Play Mode Tuning";

		/// <summary>
		/// Applies the changes to their prefabs.
		/// </summary>
		/// <param name="changes">Changes to apply.</param>
		/// <returns>How many changes were applied. Changes whose prefab no longer matches are skipped with a warning.</returns>
		public static int Apply(IEnumerable<PlayModeChange> changes)
		{
			int undoGroup = Undo.GetCurrentGroup();
			Undo.SetCurrentGroupName(UNDO_NAME);

			HashSet<GameObject> changedPrefabs = new HashSet<GameObject>();
			int appliedCount = 0;

			foreach (PlayModeChange change in changes)
			{
				if (!TryApply(change)) continue;

				changedPrefabs.Add(change.SourcePrefab);
				appliedCount++;
			}

			Undo.CollapseUndoOperations(undoGroup);

			foreach (GameObject prefab in changedPrefabs)
			{
				AssetDatabase.SaveAssetIfDirty(prefab);
			}

			return appliedCount;
		}

		private static bool TryApply(PlayModeChange change)
		{
			Component prefabComponent = change.FindPrefabComponent();

			if (prefabComponent == null)
			{
				string prefabName = change.SourcePrefab != null ? change.SourcePrefab.name : "a deleted prefab";
				Debug.LogWarning($"Tuning: '{change.Label}' was not applied, {change.ComponentTypeDisplayName} is no longer in {prefabName}.");
				return false;
			}

			using SerializedObject prefabObject = new SerializedObject(prefabComponent);
			SerializedProperty property = prefabObject.FindProperty(change.PropertyPath);

			return property != null && change.Value.TryApplyTo(property);
		}
	}
}
