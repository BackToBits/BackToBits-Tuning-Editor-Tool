using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace BackToBits.Tuning.Editor
{
	/// <summary>
	/// Finds every [Tunable] field in the project and answers which ones a given type has.
	/// </summary>
	/// <remarks>
	/// Built lazily from TypeCache once per domain reload. Fields Unity cannot serialize are reported once and skipped.
	/// </remarks>
	internal static class TunableFieldRegistry
	{
		private static readonly Dictionary<Type, TunableFieldDescriptor[]> _FieldsByType = new Dictionary<Type, TunableFieldDescriptor[]>();
		private static Dictionary<Type, TunableFieldDescriptor[]> _DeclaredFieldsCache;

		/// <summary>
		/// Returns the tunable fields of a type, including inherited ones (base class fields first).
		/// </summary>
		/// <param name="objectType">Type of a component or ScriptableObject.</param>
		/// <returns>The fields in declaration order. Empty when the type has none.</returns>
		public static IReadOnlyList<TunableFieldDescriptor> GetFields(Type objectType)
		{
			if (_FieldsByType.TryGetValue(objectType, out TunableFieldDescriptor[] cachedFields)) return cachedFields;

			List<TunableFieldDescriptor> fields = new List<TunableFieldDescriptor>();

			for (Type type = objectType; type != null && type != typeof(UnityEngine.Object); type = type.BaseType)
			{
				// Fields of a generic base are reported on its open definition (Base<>), while BaseType gives the closed type (Base<int>)
				Type declaringType = type.IsGenericType ? type.GetGenericTypeDefinition() : type;

				if (_DeclaredFieldsByType.TryGetValue(declaringType, out TunableFieldDescriptor[] declaredFields)) fields.InsertRange(0, declaredFields);
			}

			TunableFieldDescriptor[] result = fields.ToArray();
			_FieldsByType[objectType] = result;

			return result;
		}

		private static Dictionary<Type, TunableFieldDescriptor[]> BuildDeclaredFields()
		{
			return TypeCache.GetFieldsWithAttribute<TunableAttribute>()
				.Where(IsValidTunableField)
				.GroupBy(field => field.DeclaringType)
				.ToDictionary(group => group.Key, group => group.OrderBy(field => field.MetadataToken).Select(CreateDescriptor).ToArray());
		}

		private static TunableFieldDescriptor CreateDescriptor(FieldInfo field)
		{
			TunableAttribute tunable = field.GetCustomAttribute<TunableAttribute>();
			TooltipAttribute tooltip = field.GetCustomAttribute<TooltipAttribute>();
			string label = string.IsNullOrWhiteSpace(tunable.Label) ? ObjectNames.NicifyVariableName(field.Name) : tunable.Label;

			return new TunableFieldDescriptor(field, tunable.Category, tunable.Order, label, tooltip != null ? tooltip.tooltip : string.Empty);
		}

		/// <summary>
		/// Checks the field lives on a UnityEngine.Object and follows Unity's serialization rules; warns when it doesn't.
		/// </summary>
		private static bool IsValidTunableField(FieldInfo field)
		{
			string problem = null;

			if (!typeof(UnityEngine.Object).IsAssignableFrom(field.DeclaringType)) problem = "it is not declared on a MonoBehaviour or ScriptableObject";
			else if (field.IsStatic || field.IsInitOnly || field.IsLiteral) problem = "static, readonly and const fields are not serialized";
			else if (field.IsDefined(typeof(NonSerializedAttribute))) problem = "it is marked [NonSerialized]";
			else if (!field.IsPublic && !field.IsDefined(typeof(SerializeField))) problem = "private fields need [SerializeField]";

			if (problem == null) return true;

			Debug.LogWarning($"[Tunable] on {field.DeclaringType.Name}.{field.Name} is ignored: {problem}.");

			return false;
		}

		private static Dictionary<Type, TunableFieldDescriptor[]> _DeclaredFieldsByType => _DeclaredFieldsCache ??= BuildDeclaredFields();
	}
}
