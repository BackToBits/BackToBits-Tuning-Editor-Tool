using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// Keeps pending Play Mode changes on disk, so they survive script recompiles and Editor restarts until applied or discarded.
	/// </summary>
	/// <remarks>
	/// Saved under Library/, so it is per user and never committed.
	/// </remarks>
	[FilePath("Library/BackToBitsTuning/PendingPlayModeChanges.asset", FilePathAttribute.Location.ProjectFolder)]
	internal sealed class PlayModeChangeStore : ScriptableSingleton<PlayModeChangeStore>
	{
		[SerializeField] private List<PlayModeChange> _pendingChanges = new List<PlayModeChange>();

		/// <summary>
		/// Adds a change, replacing any pending change to the same prefab value, and saves.
		/// </summary>
		/// <param name="change">Change to add.</param>
		public void AddOrReplace(PlayModeChange change)
		{
			_pendingChanges.RemoveAll(pendingChange => pendingChange.TargetsSameValueAs(change));
			_pendingChanges.Add(change);
			Save(true);
		}

		/// <summary>
		/// Removes the given changes and saves.
		/// </summary>
		/// <param name="changes">Changes to remove.</param>
		public void Remove(IEnumerable<PlayModeChange> changes)
		{
			HashSet<PlayModeChange> changesToRemove = new HashSet<PlayModeChange>(changes);
			_pendingChanges.RemoveAll(changesToRemove.Contains);
			Save(true);
		}

		/// <summary>
		/// Saves after a change was edited in place (e.g. ticked or unticked).
		/// </summary>
		public void SaveChanges()
		{
			Save(true);
		}

		/// <summary>
		/// Pending changes, oldest first.
		/// </summary>
		public IReadOnlyList<PlayModeChange> PendingChanges => _pendingChanges;
	}
}
