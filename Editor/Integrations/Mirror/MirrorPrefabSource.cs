using Mirror;
using UnityEditor;
using UnityEngine;

namespace BackToBits.Tuning.Editor.Integrations.Mirror
{
	/// <summary>
	/// Tells the Tuning window which prefab a Mirror-spawned object came from, using its NetworkIdentity asset ID.
	/// </summary>
	/// <remarks>
	/// Only compiled when the project defines MIRROR (Mirror adds it automatically).
	/// </remarks>
	[InitializeOnLoad]
	internal static class MirrorPrefabSource
	{
		static MirrorPrefabSource()
		{
			TuningPrefabSources.Register(FindSpawnedPrefab);
		}

		private static GameObject FindSpawnedPrefab(GameObject liveObject)
		{
			if (!liveObject.TryGetComponent(out NetworkIdentity identity) || identity.assetId == 0) return null;

			return NetworkClient.prefabs.TryGetValue(identity.assetId, out GameObject prefab) ? prefab : null;
		}
	}
}
