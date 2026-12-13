using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// Turns the current selection into the object to tune, preferring the prefab asset so values are tuned per prefab.
	/// </summary>
	internal static class TuningTargetResolver
	{
		/// <summary>
		/// Resolves a selected object into a tuning target.
		/// </summary>
		/// <param name="selected">Selected object (GameObject, Component or asset). May be null.</param>
		/// <returns>
		/// The prefab contents when the selection is inside Prefab Mode; the prefab asset root for prefab assets and instances;
		/// the GameObject itself for plain scene objects; the asset for ScriptableObject assets; otherwise null.
		/// </returns>
		public static Object Resolve(Object selected)
		{
			if (selected is Component component) selected = component.gameObject;

			if (selected is ScriptableObject settingsAsset) return EditorUtility.IsPersistent(settingsAsset) ? settingsAsset : null;

			if (selected is not GameObject selectedObject) return null;

			// In Prefab Mode the open contents are edited, so they stay in sync with the stage and its auto-save
			PrefabStage prefabStage = PrefabStageUtility.GetPrefabStage(selectedObject);

			if (prefabStage != null) return prefabStage.prefabContentsRoot;

			if (PrefabUtility.IsPartOfPrefabAsset(selectedObject)) return selectedObject.transform.root.gameObject;

			if (PrefabUtility.IsPartOfPrefabInstance(selectedObject))
			{
				string prefabPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(selectedObject);
				return AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
			}

			return selectedObject;
		}

		/// <summary>
		/// Describes the target for the window header.
		/// </summary>
		/// <param name="target">A resolved tuning target.</param>
		/// <returns>A short description, e.g. "Player_Prefab (prefab asset)".</returns>
		public static string Describe(Object target)
		{
			if (target == null) return "Nothing selected";

			if (target is GameObject targetObject && PrefabStageUtility.GetPrefabStage(targetObject) != null) return $"{target.name} (Prefab Mode)";

			if (target is ScriptableObject) return $"{target.name} (settings asset)";

			return EditorUtility.IsPersistent(target) ? $"{target.name} (prefab asset)" : $"{target.name} (scene object)";
		}
	}
}
