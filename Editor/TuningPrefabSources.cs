using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// Finds the prefab asset a live Play Mode object came from, so tuning done on it can be applied back to that prefab.
	/// </summary>
	/// <remarks>
	/// Tries, in order: the Editor prefab link (instances placed in a scene), resolvers registered with <see cref="Register"/>
	/// (e.g. the Mirror integration), and finally a "Name(Clone)" match against a single prefab asset with that name.
	/// </remarks>
	public static class TuningPrefabSources
	{
		private const string CLONE_SUFFIX = "(Clone)";

		private static readonly List<Func<GameObject, GameObject>> _Resolvers = new List<Func<GameObject, GameObject>>();
		private static readonly Dictionary<string, GameObject> _PrefabsByCloneName = new Dictionary<string, GameObject>();

		/// <summary>
		/// Adds a way to find the source prefab of objects spawned at runtime (e.g. by a networking library).
		/// </summary>
		/// <param name="resolver">Returns the prefab asset a live object was spawned from, or null if it doesn't know.</param>
		/// <remarks>Call it from an [InitializeOnLoad] editor class. Registering the same delegate twice has no effect.</remarks>
		public static void Register(Func<GameObject, GameObject> resolver)
		{
			if (resolver != null && !_Resolvers.Contains(resolver)) _Resolvers.Add(resolver);
		}

		/// <summary>
		/// Finds the prefab asset a live object is an instance of.
		/// </summary>
		/// <param name="liveObject">A scene object, usually during Play Mode.</param>
		/// <returns>The prefab asset root, or null when the object doesn't come from a known prefab.</returns>
		public static GameObject FindSourcePrefab(GameObject liveObject)
		{
			if (liveObject == null || EditorUtility.IsPersistent(liveObject)) return null;

			if (PrefabUtility.IsAnyPrefabInstanceRoot(liveObject))
			{
				string prefabPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(liveObject);
				return AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
			}

			foreach (Func<GameObject, GameObject> resolver in _Resolvers)
			{
				GameObject prefab = resolver(liveObject);

				if (prefab != null && EditorUtility.IsPersistent(prefab)) return prefab.transform.root.gameObject;
			}

			return FindPrefabByCloneName(liveObject.name);
		}

		/// <summary>
		/// Walks up from a selected object to the nearest ancestor (or itself) that comes from a known prefab.
		/// </summary>
		/// <param name="selectedObject">Selected scene object.</param>
		/// <param name="liveRoot">The ancestor that is the prefab instance's root.</param>
		/// <param name="sourcePrefab">The prefab asset it comes from.</param>
		/// <returns>True when a source prefab was found.</returns>
		internal static bool TryFindLiveRoot(GameObject selectedObject, out GameObject liveRoot, out GameObject sourcePrefab)
		{
			for (Transform current = selectedObject.transform; current != null; current = current.parent)
			{
				sourcePrefab = FindSourcePrefab(current.gameObject);

				if (sourcePrefab == null) continue;

				liveRoot = current.gameObject;
				return true;
			}

			liveRoot = null;
			sourcePrefab = null;

			return false;
		}

		/// <summary>
		/// Matches "Player_Prefab(Clone)" to the prefab asset named "Player_Prefab", only when exactly one prefab has that name.
		/// </summary>
		private static GameObject FindPrefabByCloneName(string objectName)
		{
			if (!objectName.EndsWith(CLONE_SUFFIX, StringComparison.Ordinal)) return null;

			string prefabName = objectName.Substring(0, objectName.Length - CLONE_SUFFIX.Length).Trim();

			if (_PrefabsByCloneName.TryGetValue(prefabName, out GameObject cachedPrefab) && cachedPrefab != null) return cachedPrefab;

			string[] matchingPaths = AssetDatabase.FindAssets($"t:Prefab {prefabName}")
				.Select(AssetDatabase.GUIDToAssetPath)
				.Where(path => System.IO.Path.GetFileNameWithoutExtension(path) == prefabName)
				.ToArray();

			GameObject prefab = matchingPaths.Length == 1 ? AssetDatabase.LoadAssetAtPath<GameObject>(matchingPaths[0]) : null;
			_PrefabsByCloneName[prefabName] = prefab;

			return prefab;
		}
	}
}
