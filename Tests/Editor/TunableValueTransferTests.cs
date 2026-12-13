using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BackToBits.Tuning.Editor.Tests
{
	/// <summary>
	/// Checks values move correctly between copies of a hierarchy: snapshots, component addresses and the clipboard.
	/// </summary>
	internal sealed class TunableValueTransferTests
	{
		private readonly List<Object> _createdObjects = new List<Object>();

		[TearDown]
		public void TearDown()
		{
			foreach (Object createdObject in _createdObjects)
			{
				if (createdObject != null) Object.DestroyImmediate(createdObject);
			}

			_createdObjects.Clear();
		}

		[Test]
		public void Snapshot_AppliedToOtherComponent_CopiesValueAndReportsChange()
		{
			TestTunableComponent source = CreateComponent("Source");
			TestTunableComponent target = CreateComponent("Target");
			source.Speed = 12.5f;

			using SerializedObject sourceObject = new SerializedObject(source);
			TunableValueSnapshot snapshot = TunableValueSnapshot.Capture(sourceObject.FindProperty("_speed"));

			using SerializedObject targetObject = new SerializedObject(target);
			SerializedProperty targetProperty = targetObject.FindProperty("_speed");

			Assert.That(snapshot.TryApplyTo(targetProperty), Is.True);
			Assert.That(target.Speed, Is.EqualTo(12.5f));
			Assert.That(snapshot.TryApplyTo(targetProperty), Is.False, "Applying the same value again changes nothing");
		}

		[Test]
		public void Snapshot_SurvivesJsonRoundTrip()
		{
			TestTunableComponent source = CreateComponent("Source");
			TestTunableComponent target = CreateComponent("Target");
			source.CanJump = false;

			using SerializedObject sourceObject = new SerializedObject(source);
			TunableValueSnapshot snapshot = TunableValueSnapshot.Capture(sourceObject.FindProperty("_canJump"));
			TunableValueSnapshot restoredSnapshot = JsonUtility.FromJson<TunableValueSnapshot>(JsonUtility.ToJson(snapshot));

			using SerializedObject targetObject = new SerializedObject(target);
			restoredSnapshot.TryApplyTo(targetObject.FindProperty("_canJump"));

			Assert.That(target.CanJump, Is.False);
		}

		[Test]
		public void Address_FindsMatchingChildComponentInClone()
		{
			GameObject root = CreateGameObject("Root");
			GameObject child = CreateGameObject("Child");
			child.transform.SetParent(root.transform);
			child.AddComponent<TestTunableComponent>();
			TestTunableComponent secondComponent = child.AddComponent<TestTunableComponent>();

			TunableComponentAddress address = TunableComponentAddress.Create(secondComponent, root.transform);
			GameObject clone = Track(Object.Instantiate(root));
			Component found = address.FindIn(clone);

			Assert.That(found, Is.SameAs(clone.transform.Find("Child").GetComponents<TestTunableComponent>()[1]));
		}

		[Test]
		public void Clipboard_PastesIntoDifferentHierarchyByType_AndSkipsUntunedFields()
		{
			TestTunableComponent source = CreateComponent("Source");
			source.Speed = 8f;
			source.NotTunable = 99;

			GameObject targetRoot = CreateGameObject("TargetRoot");
			GameObject targetChild = CreateGameObject("Elsewhere");
			targetChild.transform.SetParent(targetRoot.transform);
			TestTunableComponent target = targetChild.AddComponent<TestTunableComponent>();

			List<SerializedObject> serializedObjects = new List<SerializedObject>();
			List<TunableEntry> changedEntries = new List<TunableEntry>();

			try
			{
				TunableValueClipboard.Copy(source.gameObject, TunableEntryCollector.Collect(source.gameObject, serializedObjects));
				TunableValueClipboard.Paste(targetRoot, TunableEntryCollector.Collect(targetRoot, serializedObjects), changedEntries);
			}
			finally
			{
				serializedObjects.ForEach(serializedObject => serializedObject.Dispose());
			}

			Assert.That(target.Speed, Is.EqualTo(8f));
			Assert.That(target.NotTunable, Is.EqualTo(7));
			Assert.That(changedEntries, Has.Count.EqualTo(1), "Only the value that differed counts as changed");
		}

		[Test]
		public void Clipboard_ScriptableObjectToScriptableObject()
		{
			TestTunableSettings source = Track(ScriptableObject.CreateInstance<TestTunableSettings>());
			TestTunableSettings target = Track(ScriptableObject.CreateInstance<TestTunableSettings>());
			source.Gravity = -20f;

			List<SerializedObject> serializedObjects = new List<SerializedObject>();

			try
			{
				TunableValueClipboard.Copy(source, TunableEntryCollector.Collect(source, serializedObjects));
				TunableValueClipboard.Paste(target, TunableEntryCollector.Collect(target, serializedObjects), new List<TunableEntry>());
			}
			finally
			{
				serializedObjects.ForEach(serializedObject => serializedObject.Dispose());
			}

			Assert.That(target.Gravity, Is.EqualTo(-20f));
		}

		private TestTunableComponent CreateComponent(string name)
		{
			return CreateGameObject(name).AddComponent<TestTunableComponent>();
		}

		private GameObject CreateGameObject(string name)
		{
			return Track(new GameObject(name));
		}

		private T Track<T>(T createdObject) where T : Object
		{
			_createdObjects.Add(createdObject);

			return createdObject;
		}
	}
}
