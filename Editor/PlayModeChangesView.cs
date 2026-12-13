using System.Linq;
using UnityEngine.UIElements;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// Lists the pending Play Mode changes with a checkbox each, and applies or discards them.
	/// </summary>
	/// <remarks>
	/// Hidden while there is nothing pending or while the Editor is playing.
	/// </remarks>
	internal sealed class PlayModeChangesView : VisualElement
	{
		private const string VIEW_CLASS = "tuning-playmode";
		private const string HEADER_CLASS = "tuning-playmode__header";
		private const string LIST_CLASS = "tuning-playmode__list";
		private const string CHANGE_CLASS = "tuning-playmode__change";
		private const string BUTTONS_CLASS = "tuning-playmode__buttons";

		private readonly Label _headerLabel;
		private readonly VisualElement _changeList;

		/// <summary>
		/// Creates the view. Call <see cref="Refresh"/> to fill it.
		/// </summary>
		public PlayModeChangesView()
		{
			AddToClassList(VIEW_CLASS);

			_headerLabel = new Label();
			_headerLabel.AddToClassList(HEADER_CLASS);
			Add(_headerLabel);

			_changeList = new VisualElement();
			_changeList.AddToClassList(LIST_CLASS);
			Add(_changeList);

			VisualElement buttons = new VisualElement();
			buttons.AddToClassList(BUTTONS_CLASS);
			buttons.Add(new Button(ApplySelected) { text = "Apply selected", tooltip = "Write the ticked values into their prefabs and discard the rest" });
			buttons.Add(new Button(DiscardAll) { text = "Discard", tooltip = "Forget all these changes" });
			Add(buttons);
		}

		/// <summary>
		/// Rebuilds the list from the recorder's pending changes and shows or hides the view.
		/// </summary>
		public void Refresh()
		{
			_changeList.Clear();

			int pendingCount = PlayModeChangeRecorder.PendingChanges.Count;
			bool isVisible = pendingCount > 0 && !UnityEditor.EditorApplication.isPlaying;
			style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;

			if (!isVisible) return;

			_headerLabel.text = pendingCount == 1 ? "1 value was tuned during Play Mode" : $"{pendingCount} values were tuned during Play Mode";

			foreach (PlayModeChange change in PlayModeChangeRecorder.PendingChanges)
			{
				_changeList.Add(CreateChangeToggle(change));
			}
		}

		private Toggle CreateChangeToggle(PlayModeChange change)
		{
			string prefabName = change.SourcePrefab != null ? change.SourcePrefab.name : "(deleted prefab)";
			Toggle changeToggle = new Toggle
			{
				text = $"{prefabName} › {change.Label}:  {change.PrefabValueText}  →  {change.ValueText}",
				tooltip = $"{change.Category} · {change.ComponentTypeDisplayName}",
				value = change.IsSelected
			};

			changeToggle.AddToClassList(CHANGE_CLASS);
			changeToggle.RegisterValueChangedCallback(changeEvent =>
			{
				change.IsSelected = changeEvent.newValue;
				PlayModeChangeStore.instance.SaveChanges();
			});

			return changeToggle;
		}

		private void ApplySelected()
		{
			PlayModeChange[] selectedChanges = PlayModeChangeRecorder.PendingChanges.Where(change => change.IsSelected).ToArray();

			PlayModeChangeApplier.Apply(selectedChanges);
			PlayModeChangeRecorder.RemovePending(PlayModeChangeRecorder.PendingChanges); // Unticked changes are discarded
			Refresh();
		}

		private void DiscardAll()
		{
			PlayModeChangeRecorder.RemovePending(PlayModeChangeRecorder.PendingChanges);
			Refresh();
		}
	}
}
