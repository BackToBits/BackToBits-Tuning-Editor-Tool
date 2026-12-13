using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// Editor window that lists the selected prefab's [Tunable] values grouped by category, with search, reset, copy/paste,
	/// variant overrides and a sidebar of every tunable asset.
	/// </summary>
	/// <remarks>
	/// Only wires the parts together: target resolution, entry collection and row drawing live in their own classes.
	/// </remarks>
	public sealed class TuningWindow : EditorWindow
	{
		private const string STYLE_SHEET_PATH = "Packages/com.backtobits.tuning/Editor/TuningWindow.uss";
		private const string ICON_FOLDER = "Packages/com.backtobits.tuning/Editor/Icons/";
		private const string ICON_FILE_NAME = "TuningWindow.png";
		private const string DARK_SKIN_PREFIX = "d_";
		private const string FALLBACK_ICON_NAME = "Settings";
		private const string WINDOW_TITLE = "Tuning";
		private const long SAVE_DELAY_MS = 400;
		private const float BROWSER_WIDTH = 200f;
		private const string ACTION_CLASS = "tuning-toolbar__action";

		[SerializeField] private Object _target;
		[SerializeField] private bool _isLocked;
		[SerializeField] private bool _isBrowserVisible = true;
		[SerializeField] private bool _showOnlyOverrides;

		private readonly List<SerializedObject> _serializedObjects = new List<SerializedObject>();
		private readonly List<TunableFieldRow> _rows = new List<TunableFieldRow>();
		private readonly Dictionary<Foldout, List<TunableFieldRow>> _rowsByCategory = new Dictionary<Foldout, List<TunableFieldRow>>();
		private readonly Dictionary<Label, List<TunableFieldRow>> _rowsByHeading = new Dictionary<Label, List<TunableFieldRow>>();
		private List<Object> _tunableOwners = new List<Object>();
		private string _lowerCaseSearch = string.Empty;
		private GameObject _sourcePrefab;
		private Label _targetLabel;
		private ToolbarButton _pasteButton;
		private ToolbarToggle _overridesToggle;
		private TwoPaneSplitView _splitView;
		private TuningAssetBrowser _assetBrowser;
		private PlayModeChangesView _playModeChangesView;
		private VisualElement _noticeContainer;
		private ScrollView _content;
		private IVisualElementScheduledItem _pendingSave;

		private void CreateGUI()
		{
			StyleSheet styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(STYLE_SHEET_PATH);

			if (styleSheet != null) rootVisualElement.styleSheets.Add(styleSheet);

			_assetBrowser = new TuningAssetBrowser();
			_assetBrowser.AssetChosen += OnAssetChosen;

			// The split view fills the whole window, so each pane carries its own toolbar
			VisualElement mainPane = new VisualElement();
			mainPane.AddToClassList("tuning-main");
			mainPane.Add(CreateToolbar());

			_playModeChangesView = new PlayModeChangesView();
			mainPane.Add(_playModeChangesView);
			_playModeChangesView.Refresh();

			_noticeContainer = new VisualElement();
			mainPane.Add(_noticeContainer);

			_content = new ScrollView(ScrollViewMode.Vertical);
			_content.AddToClassList("tuning-content");
			mainPane.Add(_content);

			_splitView = new TwoPaneSplitView(0, BROWSER_WIDTH, TwoPaneSplitViewOrientation.Horizontal) { viewDataKey = "tuning-split" };
			_splitView.AddToClassList("tuning-split");
			_splitView.Add(_assetBrowser);
			_splitView.Add(mainPane);
			rootVisualElement.Add(_splitView);
			SetBrowserVisible(_isBrowserVisible);

			SetTarget(_isLocked && _target != null ? _target : TuningTargetResolver.Resolve(Selection.activeObject));
		}

		private void OnEnable()
		{
			titleContent = new GUIContent(WINDOW_TITLE, LoadWindowIcon()); // Also restores the icon after reloads
			EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
			PlayModeChangeRecorder.PendingChangesCaptured += OnPendingChangesCaptured;
			Undo.undoRedoPerformed += OnUndoRedo;
		}

		private void OnDisable()
		{
			EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
			PlayModeChangeRecorder.PendingChangesCaptured -= OnPendingChangesCaptured;
			Undo.undoRedoPerformed -= OnUndoRedo;
			SaveTargetIfDirty();
			ClearContent();
			TunableDefaultValues.Clear();
		}

		private void OnSelectionChange()
		{
			if (_isLocked) return;

			Object resolvedTarget = TuningTargetResolver.Resolve(Selection.activeObject);

			if (resolvedTarget != _target) SetTarget(resolvedTarget);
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
			GetWindow<TuningWindow>();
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

		/// <summary>
		/// Loads the window icon for the current Editor skin, falling back to Unity's gear icon.
		/// </summary>
		private static Texture2D LoadWindowIcon()
		{
			string skinPrefix = EditorGUIUtility.isProSkin ? DARK_SKIN_PREFIX : string.Empty;
			Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(ICON_FOLDER + skinPrefix + ICON_FILE_NAME);

			return icon != null ? icon : EditorGUIUtility.IconContent(skinPrefix + FALLBACK_ICON_NAME).image as Texture2D;
		}

		private void OnAssetChosen(Object asset)
		{
			SetTarget(asset); // Also when locked: picking in the sidebar is an explicit choice
			Selection.activeObject = asset;
		}

		private void OnUndoRedo()
		{
			foreach (TunableFieldRow row in _rows)
			{
				row.RefreshOverrideState();
			}

			ApplySearch(_lowerCaseSearch);
			ScheduleSave();
		}

		/// <summary>
		/// Two rows: what is being tuned (with sidebar, ping and lock), then how to work on it (search, filters, copy/paste).
		/// </summary>
		private VisualElement CreateToolbar()
		{
			VisualElement toolbarContainer = new VisualElement();

			Toolbar targetRow = new Toolbar();
			targetRow.AddToClassList("tuning-toolbar");

			ToolbarToggle browserToggle = new ToolbarToggle { text = "Assets", value = _isBrowserVisible, tooltip = "Show every tunable asset in a sidebar" };
			browserToggle.RegisterValueChangedCallback(changeEvent => SetBrowserVisible(changeEvent.newValue));
			targetRow.Add(browserToggle);

			_targetLabel = new Label();
			_targetLabel.AddToClassList("tuning-toolbar__target");
			targetRow.Add(_targetLabel);

			ToolbarButton pingButton = new ToolbarButton(PingTarget) { text = "Ping", tooltip = "Show the tuned object in the Project or Hierarchy" };
			pingButton.AddToClassList(ACTION_CLASS);
			targetRow.Add(pingButton);

			ToolbarToggle lockToggle = new ToolbarToggle { text = "Lock", value = _isLocked, tooltip = "Keep tuning this object when the selection changes" };
			lockToggle.AddToClassList(ACTION_CLASS);
			lockToggle.RegisterValueChangedCallback(changeEvent => _isLocked = changeEvent.newValue);
			targetRow.Add(lockToggle);

			toolbarContainer.Add(targetRow);

			Toolbar actionsRow = new Toolbar();
			actionsRow.AddToClassList("tuning-toolbar");

			ToolbarSearchField searchField = TuningSearchField.Create("Search values", "Filter values by name, tooltip, category or component");
			searchField.RegisterValueChangedCallback(changeEvent => ApplySearch(changeEvent.newValue));
			actionsRow.Add(searchField);

			_overridesToggle = new ToolbarToggle { text = "Overrides only", value = _showOnlyOverrides, tooltip = "Only list values this variant overrides" };
			_overridesToggle.RegisterValueChangedCallback(changeEvent =>
			{
				_showOnlyOverrides = changeEvent.newValue;
				ApplySearch(_lowerCaseSearch);
			});
			actionsRow.Add(_overridesToggle);

			ToolbarButton copyButton = new ToolbarButton(CopyValues) { text = "Copy", tooltip = "Copy every tunable value of this object" };
			copyButton.AddToClassList(ACTION_CLASS);
			actionsRow.Add(copyButton);

			_pasteButton = new ToolbarButton(PasteValues) { text = "Paste" };
			_pasteButton.AddToClassList(ACTION_CLASS);
			actionsRow.Add(_pasteButton);

			toolbarContainer.Add(actionsRow);

			return toolbarContainer;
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
			_assetBrowser.Highlight(_target);
			_overridesToggle.style.display = IsVariantTarget ? DisplayStyle.Flex : DisplayStyle.None;
			RefreshPasteButton();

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
		/// <remarks>
		/// The component that stores the values is named once: in the category header when the whole category comes from
		/// one component, otherwise as a small heading above each component's values.
		/// </remarks>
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

				// Keeps each component's values together, in the order the components first appear
				IGrouping<string, TunableEntry>[] sources = category.GroupBy(entry => entry.SourceLabel).ToArray();

				if (sources.Length == 1) AddHeaderSource(categoryFoldout, sources[0].Key);

				foreach (IGrouping<string, TunableEntry> source in sources)
				{
					List<TunableFieldRow> sourceRows = new List<TunableFieldRow>();

					if (sources.Length > 1)
					{
						Label heading = CreateSourceHeading(source.Key);
						categoryFoldout.Add(heading);
						_rowsByHeading.Add(heading, sourceRows);
					}

					foreach (TunableEntry entry in source.OrderBy(entry => entry.Descriptor.Order))
					{
						TunableFieldRow row = new TunableFieldRow(entry);
						row.ValueChanged += OnRowValueChanged;
						categoryFoldout.Add(row);
						sourceRows.Add(row);
						categoryRows.Add(row);
						_rows.Add(row);
					}
				}

				_rowsByCategory.Add(categoryFoldout, categoryRows);
				_content.Add(categoryFoldout);
			}
		}

		private static void AddHeaderSource(Foldout categoryFoldout, string sourceLabel)
		{
			VisualElement headerInput = categoryFoldout.Q<Toggle>().Q(className: Toggle.inputUssClassName);
			Label headerSource = new Label(sourceLabel) { tooltip = $"Stored on {sourceLabel}" };
			headerSource.AddToClassList("tuning-category__source");
			headerInput?.Add(headerSource);
		}

		private static Label CreateSourceHeading(string sourceLabel)
		{
			Label heading = new Label(sourceLabel) { tooltip = $"Stored on {sourceLabel}" };
			heading.AddToClassList("tuning-category__heading");

			return heading;
		}

		private void ShowTargetNotices()
		{
			if (IsVariantTarget)
			{
				GameObject basePrefab = PrefabUtility.GetCorrespondingObjectFromSource((GameObject)_target);
				string baseName = basePrefab != null ? basePrefab.name : "its base prefab";
				ShowNotice($"Variant of {baseName}: values with a blue bar override the base. Revert uses the base value again.",
					HelpBoxMessageType.None);
			}
			else if (EditorUtility.IsPersistent(_target) && _target is GameObject)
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
					hasVisibleRow |= row.ApplySearch(_lowerCaseSearch, _showOnlyOverrides && IsVariantTarget);
				}

				category.Key.style.display = hasVisibleRow ? DisplayStyle.Flex : DisplayStyle.None;
			}

			foreach (KeyValuePair<Label, List<TunableFieldRow>> heading in _rowsByHeading)
			{
				bool hasVisibleRow = heading.Value.Any(row => row.style.display != DisplayStyle.None);
				heading.Key.style.display = hasVisibleRow ? DisplayStyle.Flex : DisplayStyle.None;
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

		private void CopyValues()
		{
			if (_rows.Count == 0) return;

			int copiedCount = TunableValueClipboard.Copy(_target, _rows.Select(row => row.Entry));
			ShowNotification(new GUIContent($"Copied {copiedCount} values from {_target.name}"));
			RefreshPasteButton();
		}

		private void PasteValues()
		{
			if (_rows.Count == 0 || !TunableValueClipboard.HasValues) return;

			List<TunableEntry> changedEntries = new List<TunableEntry>();
			TunableValueClipboard.Paste(_target, _rows.Select(row => row.Entry), changedEntries);

			foreach (TunableEntry entry in changedEntries)
			{
				OnRowValueChanged(entry);
			}

			foreach (TunableFieldRow row in _rows)
			{
				row.RefreshOverrideState();
			}

			ApplySearch(_lowerCaseSearch);
			ShowNotification(new GUIContent($"Pasted {changedEntries.Count} changed values from {TunableValueClipboard.SourceName}"));
		}

		private void RefreshPasteButton()
		{
			_pasteButton.SetEnabled(TunableValueClipboard.HasValues && _rows.Count > 0);
			_pasteButton.tooltip = TunableValueClipboard.HasValues
				? $"Paste the values copied from {TunableValueClipboard.SourceName} into matching fields"
				: "Copy values from another object first";
		}

		private void SetBrowserVisible(bool isVisible)
		{
			_isBrowserVisible = isVisible;

			if (!isVisible)
			{
				_splitView.CollapseChild(0);
				return;
			}

			_splitView.UnCollapse();
			_assetBrowser.Refresh();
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
			_rowsByHeading.Clear();
			_serializedObjects.Clear();
			_content?.Clear();
			_noticeContainer?.Clear();
		}

		/// <summary>
		/// Whether the target is a prefab variant: the asset itself, or its contents open in Prefab Mode.
		/// </summary>
		private bool IsVariantTarget
		{
			get
			{
				if (_target is not GameObject targetObject) return false;

				if (EditorUtility.IsPersistent(targetObject)) return PrefabUtility.GetPrefabAssetType(targetObject) == PrefabAssetType.Variant;

				// A variant's contents in Prefab Mode are an instance of its base prefab
				return PrefabStageUtility.GetPrefabStage(targetObject) != null && PrefabUtility.IsPartOfPrefabInstance(targetObject);
			}
		}
	}
}
