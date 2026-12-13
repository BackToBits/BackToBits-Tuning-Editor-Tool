using System.Linq;
using UnityEditor;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// Tells <see cref="TunableAssetIndex"/> which assets were imported, deleted or moved.
	/// </summary>
	internal sealed class TunableAssetIndexPostprocessor : AssetPostprocessor
	{
		private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
		{
			TunableAssetIndex.OnAssetsChanged(importedAssets.Concat(movedAssets), deletedAssets.Concat(movedFromAssetPaths));
		}
	}
}
