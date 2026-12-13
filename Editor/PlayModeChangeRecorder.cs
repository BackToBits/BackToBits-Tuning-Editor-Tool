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
	/// Pending changes are kept by <see cref="PlayModeChangeStore"/>, so they survive script recompiles and Editor restarts.
	/// </remarks>
	[InitializeOnLoad]
	internal static class PlayModeChangeRecorder
	{
		private static readonly Dictionary<(Component, string), RecordedEdit> _RecordedEdits = new Dictionary<(Component, string), RecordedEdit>();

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
			PlayModeChangeStore.instance.Remove(new List<PlayModeChange>(changes));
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
					if (PendingChanges.Count > 0) PendingChangesCaptured?.Invoke();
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

				if (change != null) PlayModeChangeStore.instance.AddOrReplace(change);
			}

			_RecordedEdits.Clear();
		}

		private static PlayModeChange CaptureEdit(RecordedEdit edit)
		{
			if (edit.LiveComponent == null || edit.LiveRoot == null || edit.SourcePrefab == null) return null;

			using SerializedObject liveObject = new SerializedObject(edit.LiveComponent);
			SerializedProperty liveProperty = liveObject.FindProperty(edit.PropertyPath);

			if (liveProperty == null) return null;

			PlayModeChange change = PlayModeChange.Create(edit.LiveComponent, edit.LiveRoot, edit.SourcePrefab, liveProperty, edit.Descriptor);
			Component prefabComponent = change.FindPrefabComponent();

			if (prefabComponent == null) return null;

			using SerializedObject prefabObject = new SerializedObject(prefabComponent);
			SerializedProperty prefabProperty = prefabObject.FindProperty(edit.PropertyPath);

			if (prefabProperty == null || SerializedProperty.DataEquals(liveProperty, prefabProperty)) return null;

			change.SetDisplayTexts(FormatValue(liveProperty), FormatValue(prefabProperty));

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
		public static IReadOnlyList<PlayModeChange> PendingChanges => PlayModeChangeStore.instance.PendingChanges;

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

			/// <summary>
			/// Component the value was edited on.
			/// </summary>
			public Component LiveComponent { get; }

			/// <summary>
			/// Serialized property path of the edited value.
			/// </summary>
			public string PropertyPath { get; }

			/// <summary>
			/// Root of the live prefab instance.
			/// </summary>
			public GameObject LiveRoot { get; }

			/// <summary>
			/// Prefab asset the live root came from.
			/// </summary>
			public GameObject SourcePrefab { get; }

			/// <summary>
			/// Description of the edited field.
			/// </summary>
			public TunableFieldDescriptor Descriptor { get; }
		}
	}
}
