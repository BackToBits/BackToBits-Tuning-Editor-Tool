using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// Copies every tunable value of one target and pastes them into another, e.g. from one prefab to a similar one.
	/// </summary>
	/// <remarks>
	/// A value is pasted into the component at the same place (child path, type, index). If the hierarchy differs, it falls
	/// back to the only copied component of the same type. Values with no match are skipped.
	/// </remarks>
	internal static class TunableValueClipboard
	{
		private static readonly List<CopiedValue> _CopiedValues = new List<CopiedValue>();
		private static string _SourceName;

		/// <summary>
		/// Replaces the clipboard with the given entries' current values.
		/// </summary>
		/// <param name="target">Tuning target the entries belong to.</param>
		/// <param name="entries">Entries to copy.</param>
		/// <returns>How many values were copied.</returns>
		public static int Copy(Object target, IEnumerable<TunableEntry> entries)
		{
			_CopiedValues.Clear();
			_SourceName = target.name;

			foreach (TunableEntry entry in entries)
			{
				TunableComponentAddress address = TunableComponentAddress.Create(entry.Property.serializedObject.targetObject, GetRoot(target));
				_CopiedValues.Add(new CopiedValue(address, TunableValueSnapshot.Capture(entry.Property)));
			}

			return _CopiedValues.Count;
		}

		/// <summary>
		/// Pastes the copied values into the matching entries, as one Undo step.
		/// </summary>
		/// <param name="target">Tuning target the entries belong to.</param>
		/// <param name="entries">Entries to paste into.</param>
		/// <param name="changedEntries">Receives the entries whose value changed.</param>
		public static void Paste(Object target, IEnumerable<TunableEntry> entries, List<TunableEntry> changedEntries)
		{
			int undoGroup = Undo.GetCurrentGroup();
			Undo.SetCurrentGroupName($"Paste Tunable Values from {_SourceName}");

			foreach (TunableEntry entry in entries)
			{
				TunableComponentAddress address = TunableComponentAddress.Create(entry.Property.serializedObject.targetObject, GetRoot(target));
				CopiedValue copiedValue = FindMatch(address, entry.Property.propertyPath);

				if (copiedValue != null && copiedValue.Value.TryApplyTo(entry.Property)) changedEntries.Add(entry);
			}

			Undo.CollapseUndoOperations(undoGroup);
		}

		private static CopiedValue FindMatch(TunableComponentAddress address, string propertyPath)
		{
			CopiedValue[] candidates = _CopiedValues
				.Where(copiedValue => copiedValue.Address.TypeName == address.TypeName && copiedValue.Value.PropertyPath == propertyPath)
				.ToArray();

			CopiedValue exactMatch = candidates.FirstOrDefault(copiedValue => copiedValue.Address.Matches(address));

			return exactMatch ?? (candidates.Length == 1 ? candidates[0] : null);
		}

		private static Transform GetRoot(Object target)
		{
			return target is GameObject rootObject ? rootObject.transform : null;
		}

		/// <summary>
		/// Whether anything was copied.
		/// </summary>
		public static bool HasValues => _CopiedValues.Count > 0;

		/// <summary>
		/// Name of the target the values were copied from.
		/// </summary>
		public static string SourceName => _SourceName;

		private sealed class CopiedValue
		{
			public CopiedValue(TunableComponentAddress address, TunableValueSnapshot value)
			{
				Address = address;
				Value = value;
			}

			/// <summary>
			/// Where the value's owner sat in the copied target.
			/// </summary>
			public TunableComponentAddress Address { get; }

			/// <summary>
			/// The copied value.
			/// </summary>
			public TunableValueSnapshot Value { get; }
		}
	}
}
