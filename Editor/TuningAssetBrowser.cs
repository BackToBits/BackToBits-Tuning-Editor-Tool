using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// Sidebar listing every prefab and settings asset with [Tunable] values, so designers can pick one without
	/// searching the Project window.
	/// </summary>
	internal sealed class TuningAssetBrowser : VisualElement
	{
		private const string BROWSER_CLASS = "tuning-browser";
		private const string ITEM_CLASS = "tuning-browser__item";
		private const string ICON_CLASS = "tuning-browser__icon";
		private const string NAME_CLASS = "tuning-browser__name";
		private const string EMPTY_CLASS = "tuning-browser__empty";
		private const float ITEM_HEIGHT = 20f;

		private readonly List<string> _visiblePaths = new List<string>();
		private readonly ListView _listView;
		private readonly Label _emptyLabel;
		private string _lowerCaseFilter = string.Empty;
		private string _highlightedPath;

		/// <summary>
		/// Raised when the user picks an asset in the list.
		/// </summary>
		public event Action<Object> AssetChosen;

		/// <summary>
		/// Creates the sidebar and fills it from <see cref="TunableAssetIndex"/>.
		/// </summary>
		public TuningAssetBrowser()
		{
			AddToClassList(BROWSER_CLASS);

			Toolbar toolbar = new Toolbar();
			toolbar.AddToClassList("tuning-toolbar");
			ToolbarSearchField filterField = TuningSearchField.Create("Filter assets", "Filter assets by name");
			filterField.RegisterValueChangedCallback(changeEvent => SetFilter(changeEvent.newValue));
			toolbar.Add(filterField);
			toolbar.Add(new ToolbarButton(TunableAssetIndex.Rescan) { text = "↻", tooltip = "Scan the project again" });
			Add(toolbar);

			_listView = new ListView(_visiblePaths, ITEM_HEIGHT, MakeItem, BindItem)
			{
				selectionType = SelectionType.Single,
				style = { flexGrow = 1 }
			};
			_listView.selectionChanged += OnSelectionChanged;
			Add(_listView);

			_emptyLabel = new Label("No prefab or settings asset has [Tunable] fields yet.");
			_emptyLabel.AddToClassList(EMPTY_CLASS);
			Add(_emptyLabel);

			RegisterCallback<AttachToPanelEvent>(_ => TunableAssetIndex.Changed += Refresh);
			RegisterCallback<DetachFromPanelEvent>(_ => TunableAssetIndex.Changed -= Refresh);
		}

		/// <summary>
		/// Re-reads the asset list, keeping the filter and the highlighted asset.
		/// </summary>
		public void Refresh()
		{
			_visiblePaths.Clear();
			_visiblePaths.AddRange(TunableAssetIndex.AssetPaths.Where(MatchesFilter));
			_listView.RefreshItems();

			bool isEmpty = TunableAssetIndex.AssetPaths.Count == 0;
			_emptyLabel.style.display = isEmpty ? DisplayStyle.Flex : DisplayStyle.None;

			Highlight(_highlightedPath);
		}

		/// <summary>
		/// Highlights the asset being tuned, without raising <see cref="AssetChosen"/>.
		/// </summary>
		/// <param name="target">The window's tuning target. Anything that isn't a listed asset clears the highlight.</param>
		public void Highlight(Object target)
		{
			Highlight(target != null && EditorUtility.IsPersistent(target) ? AssetDatabase.GetAssetPath(target) : null);
		}

		private void Highlight(string path)
		{
			_highlightedPath = path;
			int index = path == null ? -1 : _visiblePaths.IndexOf(path);

			if (index < 0)
			{
				_listView.SetSelectionWithoutNotify(Array.Empty<int>());
				return;
			}

			_listView.SetSelectionWithoutNotify(new[] { index });
			_listView.ScrollToItem(index);
		}

		private void SetFilter(string filter)
		{
			_lowerCaseFilter = string.IsNullOrWhiteSpace(filter) ? string.Empty : filter.Trim().ToLowerInvariant();
			Refresh();
		}

		private bool MatchesFilter(string path)
		{
			return _lowerCaseFilter.Length == 0 || Path.GetFileNameWithoutExtension(path).ToLowerInvariant().Contains(_lowerCaseFilter);
		}

		private void OnSelectionChanged(IEnumerable<object> selectedItems)
		{
			if (selectedItems.FirstOrDefault() is not string path) return;

			_highlightedPath = path;
			Object asset = AssetDatabase.LoadMainAssetAtPath(path);

			if (asset != null) AssetChosen?.Invoke(asset);
		}

		private static VisualElement MakeItem()
		{
			VisualElement item = new VisualElement();
			item.AddToClassList(ITEM_CLASS);

			Image icon = new Image();
			icon.AddToClassList(ICON_CLASS);
			item.Add(icon);

			Label nameLabel = new Label();
			nameLabel.AddToClassList(NAME_CLASS);
			item.Add(nameLabel);

			return item;
		}

		private void BindItem(VisualElement item, int index)
		{
			string path = _visiblePaths[index];

			item.Q<Image>().image = AssetDatabase.GetCachedIcon(path);
			item.Q<Label>().text = Path.GetFileNameWithoutExtension(path);
			item.tooltip = path;
		}
	}
}
