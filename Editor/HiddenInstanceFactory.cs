using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// Creates and destroys hidden, never-saved instances of components and ScriptableObjects, used as scratch objects.
	/// </summary>
	/// <remarks>
	/// Components go on an inactive GameObject, so Awake and OnEnable never run on them.
	/// </remarks>
	internal static class HiddenInstanceFactory
	{
		/// <summary>
		/// Creates a hidden instance of a component or ScriptableObject type.
		/// </summary>
		/// <param name="type">A concrete Component or ScriptableObject type.</param>
		/// <returns>The instance, or null for other types.</returns>
		public static Object Create(Type type)
		{
			if (typeof(ScriptableObject).IsAssignableFrom(type))
			{
				ScriptableObject instance = ScriptableObject.CreateInstance(type);
				instance.hideFlags = HideFlags.HideAndDontSave;

				return instance;
			}

			if (!typeof(Component).IsAssignableFrom(type)) return null;

			GameObject holder = new GameObject($"HiddenTuningInstance_{type.Name}") { hideFlags = HideFlags.HideAndDontSave };
			holder.SetActive(false);

			return holder.AddComponent(type);
		}

		/// <summary>
		/// Destroys an instance made by <see cref="Create"/>, including its holder GameObject.
		/// </summary>
		/// <param name="instance">Instance to destroy. Null is ignored.</param>
		public static void Destroy(Object instance)
		{
			if (instance == null) return;

			Object objectToDestroy = instance is Component component ? component.gameObject : instance;
			Object.DestroyImmediate(objectToDestroy);
		}
	}
}
