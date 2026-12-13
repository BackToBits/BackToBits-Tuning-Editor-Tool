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
		/// during Play Mode, the live instance root for scene objects that come from a prefab; the GameObject itself for other
		/// scene objects; the asset for ScriptableObject assets; otherwise null.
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

			// While playing, live objects are tuned so changes show immediately; they are offered for the prefab on exit
			if (EditorApplication.isPlaying)
			{
				return TuningPrefabSources.TryFindLiveRoot(selectedObject, out GameObject liveRoot, out _) ? liveRoot : selectedObject;
			}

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
		/// <param name="sourcePrefab">Prefab a live Play Mode target came from, or null.</param>
		/// <returns>A short description, e.g. "Player_Prefab (prefab asset)".</returns>
		public static string Describe(Object target, GameObject sourcePrefab = null)
		{
			if (target == null) return "Nothing selected";

			if (sourcePrefab != null) return $"{target.name} (live, from {sourcePrefab.name})";

			if (target is GameObject targetObject && PrefabStageUtility.GetPrefabStage(targetObject) != null) return $"{target.name} (Prefab Mode)";

			if (target is ScriptableObject) return $"{target.name} (settings asset)";

			return EditorUtility.IsPersistent(target) ? $"{target.name} (prefab asset)" : $"{target.name} (scene object)";
		}
	}
}
