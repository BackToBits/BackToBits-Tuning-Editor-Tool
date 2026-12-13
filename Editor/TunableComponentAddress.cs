using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// Where a tunable owner sits inside its tuning target: the child path, the component type and its index among
	/// same-type components. Finds the matching component in another copy of the same hierarchy (prefab ↔ live instance).
	/// </summary>
	/// <remarks>
	/// For ScriptableObject targets the path is empty and the index is 0.
	/// </remarks>
	[Serializable]
	internal sealed class TunableComponentAddress
	{
		[SerializeField] private string _path;
		[SerializeField] private string _typeName;
		[SerializeField] private int _index;

		/// <summary>
		/// Describes where an owner sits inside a target.
		/// </summary>
		/// <param name="owner">A component inside the target hierarchy, or the target ScriptableObject itself.</param>
		/// <param name="root">Root of the target hierarchy. Ignored for ScriptableObjects.</param>
		/// <returns>The address.</returns>
		public static TunableComponentAddress Create(Object owner, Transform root)
		{
			Type ownerType = owner.GetType();
			TunableComponentAddress address = new TunableComponentAddress { _typeName = ownerType.AssemblyQualifiedName };

			if (owner is Component component && root != null)
			{
				address._path = AnimationUtility.CalculateTransformPath(component.transform, root);
				address._index = Array.IndexOf(component.GetComponents(ownerType), component);
			}

			return address;
		}

		/// <summary>
		/// Finds the component at this address under a root.
		/// </summary>
		/// <param name="root">Root of the hierarchy to search.</param>
		/// <returns>The component, or null if the hierarchy no longer matches.</returns>
		public Component FindIn(GameObject root)
		{
			Type ownerType = OwnerType;

			if (root == null || ownerType == null) return null;

			Transform owner = string.IsNullOrEmpty(_path) ? root.transform : root.transform.Find(_path);

			if (owner == null) return null;

			Component[] components = owner.GetComponents(ownerType);

			return _index >= 0 && _index < components.Length ? components[_index] : null;
		}

		/// <summary>
		/// Whether both addresses point at the same place.
		/// </summary>
		/// <param name="other">Address to compare with.</param>
		/// <returns>True when path, type and index match.</returns>
		public bool Matches(TunableComponentAddress other)
		{
			return _path == other._path && _typeName == other._typeName && _index == other._index;
		}

		/// <summary>
		/// Type of the owner. Null if the type no longer exists.
		/// </summary>
		public Type OwnerType => Type.GetType(_typeName);

		/// <summary>
		/// Assembly-qualified name of the owner type.
		/// </summary>
		public string TypeName => _typeName;

		/// <summary>
		/// Short name of the owner type, for display even when the type no longer exists.
		/// </summary>
		public string TypeDisplayName => _typeName.Split(',')[0].Split('.')[^1];
	}
}
