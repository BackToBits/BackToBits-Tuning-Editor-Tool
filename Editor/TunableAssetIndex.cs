using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// Lists the prefabs and ScriptableObject assets under Assets/ that have [Tunable] values.
	/// </summary>
	/// <remarks>
	/// The first full scan happens on first use. After that, <see cref="TunableAssetIndexPostprocessor"/> rechecks only the
	/// assets that were imported, deleted or moved, so saving while tuning never triggers a full rescan.
	/// </remarks>
	internal static class TunableAssetIndex
	{
		private const string SEARCH_FOLDER = "Assets";
		private const string PREFAB_EXTENSION = ".prefab";
		private const string ASSET_EXTENSION = ".asset";

		private static SortedSet<string> _AssetPathsCache;

		/// <summary>
		/// Raised after the list of tunable assets changed.
		/// </summary>
		public static event Action Changed;

		/// <summary>
		/// Forgets the list and scans the whole project again.
		/// </summary>
		public static void Rescan()
		{
			_AssetPathsCache = null;
			Changed?.Invoke();
		}

		/// <summary>
		/// Rechecks the assets that changed on disk. Called by the asset postprocessor.
		/// </summary>
		/// <param name="changedPaths">Imported paths and the new paths of moved assets.</param>
		/// <param name="removedPaths">Deleted paths and the old paths of moved assets.</param>
		public static void OnAssetsChanged(IEnumerable<string> changedPaths, IEnumerable<string> removedPaths)
		{
			if (_AssetPathsCache == null) return; // Not scanned yet: the first scan will see the new state

			bool hasChanged = false;

			foreach (string removedPath in removedPaths)
			{
				hasChanged |= _AssetPathsCache.Remove(removedPath);
			}

			foreach (string changedPath in changedPaths.Where(IsCandidatePath))
			{
				hasChanged |= HasTunableValues(changedPath) ? _AssetPathsCache.Add(changedPath) : _AssetPathsCache.Remove(changedPath);
			}

			if (hasChanged) Changed?.Invoke();
		}

		private static SortedSet<string> ScanProject()
		{
			SortedSet<string> assetPaths = new SortedSet<string>(Comparer<string>.Create(CompareByFileName));
			string[] searchFolders = { SEARCH_FOLDER };

			foreach (string guid in AssetDatabase.FindAssets("t:Prefab", searchFolders))
			{
				string path = AssetDatabase.GUIDToAssetPath(guid);

				if (HasTunableValues(path)) assetPaths.Add(path);
			}

			foreach (Type settingsType in GetTunableSettingsTypes())
			{
				foreach (string guid in AssetDatabase.FindAssets($"t:{settingsType.Name}", searchFolders))
				{
					string path = AssetDatabase.GUIDToAssetPath(guid);

					if (HasTunableValues(path)) assetPaths.Add(path);
				}
			}

			return assetPaths;
		}

		private static bool HasTunableValues(string path)
		{
			Object asset = AssetDatabase.LoadMainAssetAtPath(path);

			if (asset is ScriptableObject settingsAsset) return TunableFieldRegistry.GetFields(settingsAsset.GetType()).Count > 0;

			if (asset is not GameObject prefab) return false;

			return prefab.GetComponentsInChildren<Component>(true)
				.Any(component => component != null && TunableFieldRegistry.GetFields(component.GetType()).Count > 0);
		}

		private static IEnumerable<Type> GetTunableSettingsTypes()
		{
			return TypeCache.GetTypesDerivedFrom<ScriptableObject>()
				.Where(type => !type.IsAbstract && !type.IsGenericType && TunableFieldRegistry.GetFields(type).Count > 0);
		}

		private static bool IsCandidatePath(string path)
		{
			return path.StartsWith(SEARCH_FOLDER + "/", StringComparison.Ordinal)
				&& (path.EndsWith(PREFAB_EXTENSION, StringComparison.OrdinalIgnoreCase) || path.EndsWith(ASSET_EXTENSION, StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>
		/// Sorts by file name first, so the list reads alphabetically; the full path breaks ties.
		/// </summary>
		private static int CompareByFileName(string left, string right)
		{
			int byName = string.Compare(System.IO.Path.GetFileName(left), System.IO.Path.GetFileName(right), StringComparison.OrdinalIgnoreCase);

			return byName != 0 ? byName : string.CompareOrdinal(left, right);
		}

		/// <summary>
		/// Paths of the tunable assets, sorted by file name. Scans the project on first use.
		/// </summary>
		public static IReadOnlyCollection<string> AssetPaths => _AssetPathsCache ??= ScanProject();
	}
}
