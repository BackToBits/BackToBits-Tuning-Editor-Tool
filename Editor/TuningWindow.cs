using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// Editor window that lists the selected prefab's [Tunable] values grouped by category, with search and reset.
	/// </summary>
	/// <remarks>
	/// Only wires the parts together: target resolution, entry collection and row drawing live in their own classes.
	/// </remarks>
	public sealed class TuningWindow : EditorWindow
	{
		private const string STYLE_SHEET_PATH = "Packages/com.backtobits.tuning/Editor/TuningWindow.uss";
		private const long SAVE_DELAY_MS = 400;

		[SerializeField] private Object _target;
		[SerializeField] private bool _isLocked;

		private readonly List<SerializedObject> _serializedObjects = new List<SerializedObject>();
		private readonly List<TunableFieldRow> _rows = new List<TunableFieldRow>();
		private readonly Dictionary<Foldout, List<TunableFieldRow>> _rowsByCategory = new Dictionary<Foldout, List<TunableFieldRow>>();
		private List<Object> _tunableOwners = new List<Object>();
		private string _lowerCaseSearch = string.Empty;
		private GameObject _sourcePrefab;
		private Label _targetLabel;
		private PlayModeChangesView _playModeChangesView;
		private VisualElement _noticeContainer;
		private ScrollView _content;
		private IVisualElementScheduledItem _pendingSave;

		private void CreateGUI()
		{
			StyleSheet styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(STYLE_SHEET_PATH);

			if (styleSheet != null) rootVisualElement.styleSheets.Add(styleSheet);

			rootVisualElement.Add(CreateToolbar());

			_playModeChangesView = new PlayModeChangesView();
			rootVisualElement.Add(_playModeChangesView);
			_playModeChangesView.Refresh();

			_noticeContainer = new VisualElement();
			rootVisualElement.Add(_noticeContainer);

			_content = new ScrollView(ScrollViewMode.Vertical);
			_content.AddToClassList("tuning-content");
			rootVisualElement.Add(_content);

			SetTarget(_isLocked && _target != null ? _target : TuningTargetResolver.Resolve(Selection.activeObject));
		}

		private void OnEnable()
		{
			EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
			PlayModeChangeRecorder.PendingChangesCaptured += OnPendingChangesCaptured;
			Undo.undoRedoPerformed += ScheduleSave;
		}

		private void OnDisable()
		{
			EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
			PlayModeChangeRecorder.PendingChangesCaptured -= OnPendingChangesCaptured;
			Undo.undoRedoPerformed -= ScheduleSave;
			SaveTargetIfDirty();
			ClearContent();
			TunableDefaultValues.Clear();
		}

		private void OnSelectionChange()
		{
			if (_isLocked) return;

			SetTarget(TuningTargetResolver.Resolve(Selection.activeObject));
		}

		private void OnHierarchyChange()
		{
			RefreshIfTargetChanged();
		}

		private void OnProjectChange()
		{
			RefreshIfTargetChanged();
		}

		/// <summary>
		/// Opens the Tuning window, or focuses it if already open.
		/// </summary>
		[MenuItem("Tools/BackToBits/Tuning")]
		public static void Open()
		{
			TuningWindow window = GetWindow<TuningWindow>();
			window.titleContent = new GUIContent("Tuning");
		}

		/// <summary>
		/// Opens the window when a Play Mode session ends with tuned values, so they are never lost silently.
		/// </summary>
		[InitializeOnLoadMethod]
		private static void OpenWhenChangesArePending()
		{
			PlayModeChangeRecorder.PendingChangesCaptured += () =>
			{
				if (!HasOpenInstances<TuningWindow>()) Open();
			};
		}

		/// <summary>
		/// Switches between the prefab asset and its live instance when entering or leaving Play Mode.
		/// </summary>
		private void OnPlayModeStateChanged(PlayModeStateChange stateChange)
		{
			bool hasEnteredMode = stateChange == PlayModeStateChange.EnteredPlayMode || stateChange == PlayModeStateChange.EnteredEditMode;

			if (hasEnteredMode && !_isLocked) SetTarget(TuningTargetResolver.Resolve(Selection.activeObject));
			else RefreshIfTargetChanged();

			_playModeChangesView?.Refresh();
		}

		private void OnPendingChangesCaptured()
		{
			_playModeChangesView?.Refresh();
			Focus();
		}

		private VisualElement CreateToolbar()
		{
			Toolbar toolbar = new Toolbar();

			ToolbarSearchField searchField = new ToolbarSearchField();
			searchField.AddToClassList("tuning-toolbar__search");
			searchField.RegisterValueChangedCallback(changeEvent => ApplySearch(changeEvent.newValue));
			toolbar.Add(searchField);

			_targetLabel = new Label();
			_targetLabel.AddToClassList("tuning-toolbar__target");
			toolbar.Add(_targetLabel);

			ToolbarButton pingButton = new ToolbarButton(PingTarget) { text = "Ping", tooltip = "Show the tuned object in the Project or Hierarchy" };
			toolbar.Add(pingButton);

			ToolbarToggle lockToggle = new ToolbarToggle { text = "Lock", value = _isLocked, tooltip = "Keep tuning this object when the selection changes" };
			lockToggle.RegisterValueChangedCallback(changeEvent => _isLocked = changeEvent.newValue);
			toolbar.Add(lockToggle);

			return toolbar;
		}

		private void SetTarget(Object target)
		{
			if (target != _target) SaveTargetIfDirty();

			_target = target;
			_sourcePrefab = EditorApplication.isPlaying && target is GameObject targetObject && !EditorUtility.IsPersistent(targetObject)
				? TuningPrefabSources.FindSourcePrefab(targetObject)
				: null;

			Rebuild();
		}

		/// <summary>
		/// Rebuilds the list only when the target was destroyed or its tunable components changed, so typing and dragging
		/// sliders never lose focus.
		/// </summary>
		private void RefreshIfTargetChanged()
		{
			if (_content == null) return;

			if (_target == null)
			{
				SetTarget(_isLocked ? null : TuningTargetResolver.Resolve(Selection.activeObject));
				return;
			}

			if (!TunableEntryCollector.GetTunableOwners(_target).SequenceEqual(_tunableOwners)) Rebuild();
		}

		private void Rebuild()
		{
			if (_content == null) return;

			ClearContent();
			_targetLabel.text = TuningTargetResolver.Describe(_target, _sourcePrefab);
			_tunableOwners = TunableEntryCollector.GetTunableOwners(_target);

			if (_target == null)
			{
				ShowNotice("Select a prefab, a GameObject or a settings asset to tune it.", HelpBoxMessageType.Info);
				return;
			}

			List<TunableEntry> entries = TunableEntryCollector.Collect(_target, _serializedObjects);

			if (entries.Count == 0)
			{
				ShowNotice($"{_target.name} has no [Tunable] fields.", HelpBoxMessageType.Info);
				return;
			}

			ShowTargetNotices();
			BuildCategories(entries);
			ApplySearch(_lowerCaseSearch);
		}

		/// <summary>
		/// Groups entries into one foldout per category. Categories sort by their lowest Order, then by name.
		/// </summary>
		private void BuildCategories(List<TunableEntry> entries)
		{
			IEnumerable<IGrouping<string, TunableEntry>> categories = entries
				.GroupBy(entry => entry.Descriptor.Category)
				.OrderBy(category => category.Min(entry => entry.Descriptor.Order))
				.ThenBy(category => category.Key);

			foreach (IGrouping<string, TunableEntry> category in categories)
			{
				Foldout categoryFoldout = new Foldout { text = category.Key, viewDataKey = $"tuning-category-{category.Key}" };
				categoryFoldout.AddToClassList("tuning-category");
				List<TunableFieldRow> categoryRows = new List<TunableFieldRow>();

				foreach (TunableEntry entry in category.OrderBy(entry => entry.Descriptor.Order))
				{
					TunableFieldRow row = new TunableFieldRow(entry);
					row.ValueChanged += OnRowValueChanged;
					categoryFoldout.Add(row);
					categoryRows.Add(row);
					_rows.Add(row);
				}

				_rowsByCategory.Add(categoryFoldout, categoryRows);
				_content.Add(categoryFoldout);
			}
		}

		private void ShowTargetNotices()
		{
			if (EditorUtility.IsPersistent(_target) && _target is GameObject)
			{
				ShowNotice("Editing the prefab asset: changes apply to every instance that doesn't override them.", HelpBoxMessageType.None);
			}

			if (!EditorApplication.isPlaying) return;

			if (_sourcePrefab != null)
			{
				ShowNotice($"Play Mode: tuning the live object. When you stop, you can apply the changes to {_sourcePrefab.name}.",
					HelpBoxMessageType.Info);
			}
			else if (EditorUtility.IsPersistent(_target) && _target is GameObject)
			{
				ShowNotice("Play Mode: objects already spawned keep their values. Select one in the Hierarchy to tune it live.",
					HelpBoxMessageType.Info);
			}
			else if (!EditorUtility.IsPersistent(_target))
			{
				ShowNotice("Play Mode: this object doesn't come from a known prefab, so changes are lost when you stop playing.",
					HelpBoxMessageType.Warning);
			}
		}

		private void ShowNotice(string message, HelpBoxMessageType messageType)
		{
			HelpBox notice = new HelpBox(message, messageType);
			notice.AddToClassList("tuning-notice");
			_noticeContainer.Add(notice);
		}

		private void ApplySearch(string search)
		{
			_lowerCaseSearch = string.IsNullOrWhiteSpace(search) ? string.Empty : search.Trim().ToLowerInvariant();

			foreach (KeyValuePair<Foldout, List<TunableFieldRow>> category in _rowsByCategory)
			{
				bool hasVisibleRow = false;

				foreach (TunableFieldRow row in category.Value)
				{
					hasVisibleRow |= row.ApplySearch(_lowerCaseSearch);
				}

				category.Key.style.display = hasVisibleRow ? DisplayStyle.Flex : DisplayStyle.None;
			}
		}

		private void OnRowValueChanged(TunableEntry entry)
		{
			ScheduleSave();

			if (EditorApplication.isPlaying && _sourcePrefab != null && _target is GameObject liveRoot)
			{
				PlayModeChangeRecorder.Record(entry, liveRoot, _sourcePrefab);
			}
		}

		/// <summary>
		/// Writes prefab and settings assets to disk shortly after the last change, so tuning never waits on a manual save.
		/// </summary>
		private void ScheduleSave()
		{
			if (_target == null || !EditorUtility.IsPersistent(_target)) return;

			_pendingSave?.Pause();
			_pendingSave = rootVisualElement.schedule.Execute(SaveTargetIfDirty).StartingIn(SAVE_DELAY_MS);
		}

		private void SaveTargetIfDirty()
		{
			_pendingSave?.Pause();
			_pendingSave = null;

			if (_target != null && EditorUtility.IsPersistent(_target)) AssetDatabase.SaveAssetIfDirty(_target);
		}

		private void PingTarget()
		{
			if (_target != null) EditorGUIUtility.PingObject(_target);
		}

		private void ClearContent()
		{
			foreach (TunableFieldRow row in _rows)
			{
				row.ValueChanged -= OnRowValueChanged;
			}

			foreach (SerializedObject serializedObject in _serializedObjects)
			{
				serializedObject.Dispose();
			}

			_rows.Clear();
			_rowsByCategory.Clear();
			_serializedObjects.Clear();
			_content?.Clear();
			_noticeContainer?.Clear();
		}
	}
}
