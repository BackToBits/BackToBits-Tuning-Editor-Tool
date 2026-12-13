using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// Remembers which tunable values were edited on live objects during Play Mode and, just before Play Mode ends,
	/// turns the ones that differ from their prefab into pending changes.
	/// </summary>
	/// <remarks>
	/// Pending changes live in memory only: a script recompile before they are applied or discarded loses them.
	/// </remarks>
	[InitializeOnLoad]
	internal static class PlayModeChangeRecorder
	{
		private static readonly Dictionary<(Component, string), RecordedEdit> _RecordedEdits = new Dictionary<(Component, string), RecordedEdit>();
		private static readonly List<PlayModeChange> _PendingChanges = new List<PlayModeChange>();

		/// <summary>
		/// Raised back in Edit Mode when the Play Mode session that just ended left pending changes.
		/// </summary>
		public static event Action PendingChangesCaptured;

		static PlayModeChangeRecorder()
		{
			EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
		}

		/// <summary>
		/// Remembers that a value was edited on a live object, so it is offered for its prefab when Play Mode ends.
		/// </summary>
		/// <param name="entry">The edited value.</param>
		/// <param name="liveRoot">Root of the live prefab instance being tuned.</param>
		/// <param name="sourcePrefab">Prefab asset the live root came from.</param>
		public static void Record(TunableEntry entry, GameObject liveRoot, GameObject sourcePrefab)
		{
			if (entry.Property.serializedObject.targetObject is not Component liveComponent) return;

			string propertyPath = entry.Property.propertyPath;
			_RecordedEdits[(liveComponent, propertyPath)] = new RecordedEdit(liveComponent, propertyPath, liveRoot, sourcePrefab, entry.Descriptor);
		}

		/// <summary>
		/// Removes pending changes, e.g. after they were applied or discarded.
		/// </summary>
		/// <param name="changes">Changes to remove.</param>
		public static void RemovePending(IEnumerable<PlayModeChange> changes)
		{
			foreach (PlayModeChange change in new List<PlayModeChange>(changes))
			{
				_PendingChanges.Remove(change);
			}
		}

		private static void OnPlayModeStateChanged(PlayModeStateChange stateChange)
		{
			switch (stateChange)
			{
				case PlayModeStateChange.ExitingEditMode:
					_RecordedEdits.Clear();
					break;

				case PlayModeStateChange.ExitingPlayMode:
					CaptureRecordedEdits();
					break;

				case PlayModeStateChange.EnteredEditMode:
					if (_PendingChanges.Count > 0) PendingChangesCaptured?.Invoke();
					break;
			}
		}

		/// <summary>
		/// Reads every recorded value from its live object while it still exists, and keeps the ones that differ from the prefab.
		/// A newer change to the same prefab value replaces an older pending one.
		/// </summary>
		private static void CaptureRecordedEdits()
		{
			foreach (RecordedEdit edit in _RecordedEdits.Values)
			{
				PlayModeChange change = CaptureEdit(edit);

				if (change == null) continue;

				_PendingChanges.RemoveAll(pendingChange => pendingChange.TargetsSameValueAs(change));
				_PendingChanges.Add(change);
			}

			_RecordedEdits.Clear();
		}

		private static PlayModeChange CaptureEdit(RecordedEdit edit)
		{
			if (edit.LiveComponent == null || edit.LiveRoot == null || edit.SourcePrefab == null) return null;

			PlayModeChange change = PlayModeChange.Create(edit.LiveComponent, edit.LiveRoot, edit.SourcePrefab, edit.PropertyPath);
			Component prefabComponent = change.FindPrefabComponent();

			if (prefabComponent == null) return null;

			using SerializedObject liveObject = new SerializedObject(edit.LiveComponent);
			using SerializedObject prefabObject = new SerializedObject(prefabComponent);
			SerializedProperty liveProperty = liveObject.FindProperty(edit.PropertyPath);
			SerializedProperty prefabProperty = prefabObject.FindProperty(edit.PropertyPath);

			if (liveProperty == null || prefabProperty == null || SerializedProperty.DataEquals(liveProperty, prefabProperty)) return null;

			change.Label = edit.Descriptor.Label;
			change.Category = edit.Descriptor.Category;
			change.Value = liveProperty.boxedValue;
			change.ValueText = FormatValue(liveProperty);
			change.PrefabValueText = FormatValue(prefabProperty);

			return change;
		}

		private static string FormatValue(SerializedProperty property)
		{
			switch (property.propertyType)
			{
				case SerializedPropertyType.Float:
					return property.floatValue.ToString("0.###", CultureInfo.InvariantCulture);

				case SerializedPropertyType.Boolean:
					return property.boolValue ? "On" : "Off";

				case SerializedPropertyType.Enum:
					string[] names = property.enumDisplayNames;
					bool isKnownValue = property.enumValueIndex >= 0 && property.enumValueIndex < names.Length;
					return isKnownValue ? names[property.enumValueIndex] : property.intValue.ToString();

				case SerializedPropertyType.ObjectReference:
					return property.objectReferenceValue != null ? property.objectReferenceValue.name : "None";

				default:
					return Convert.ToString(property.boxedValue, CultureInfo.InvariantCulture);
			}
		}

		/// <summary>
		/// Pending changes from ended Play Mode sessions, waiting to be applied or discarded.
		/// </summary>
		public static IReadOnlyList<PlayModeChange> PendingChanges => _PendingChanges;

		/// <summary>
		/// A value edited on a live object during the current Play Mode session.
		/// </summary>
		private readonly struct RecordedEdit
		{
			public RecordedEdit(Component liveComponent, string propertyPath, GameObject liveRoot, GameObject sourcePrefab,
				TunableFieldDescriptor descriptor)
			{
				LiveComponent = liveComponent;
				PropertyPath = propertyPath;
				LiveRoot = liveRoot;
				SourcePrefab = sourcePrefab;
				Descriptor = descriptor;
			}

			public Component LiveComponent { get; }

			public string PropertyPath { get; }

			public GameObject LiveRoot { get; }

			public GameObject SourcePrefab { get; }

			public TunableFieldDescriptor Descriptor { get; }
		}
	}
}
