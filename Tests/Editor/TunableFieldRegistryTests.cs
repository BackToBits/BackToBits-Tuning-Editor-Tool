using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace BackToBits.Tuning.Editor.Tests
{
	/// <summary>
	/// Checks [Tunable] fields are found in any assembly, with their category, label, tooltip and inherited fields.
	/// </summary>
	internal sealed class TunableFieldRegistryTests
	{
		[Test]
		public void GetFields_ComponentInOtherAssembly_FindsOnlyTunableFieldsInDeclarationOrder()
		{
			IReadOnlyList<TunableFieldDescriptor> fields = TunableFieldRegistry.GetFields(typeof(TestTunableComponent));

			Assert.That(fields.Select(field => field.Field.Name), Is.EqualTo(new[] { "_speed", "_canJump" }));
		}

		[Test]
		public void GetFields_ReadsCategoryLabelAndTooltip()
		{
			IReadOnlyList<TunableFieldDescriptor> fields = TunableFieldRegistry.GetFields(typeof(TestTunableComponent));

			Assert.That(fields[0].Category, Is.EqualTo("Movement"));
			Assert.That(fields[0].Label, Is.EqualTo("Speed"));
			Assert.That(fields[0].Tooltip, Is.EqualTo("Test speed."));
			Assert.That(fields[1].Label, Is.EqualTo("Can Jump At All"));
		}

		[Test]
		public void GetFields_GenericBaseClass_IncludesInheritedFieldsFirst()
		{
			IReadOnlyList<TunableFieldDescriptor> fields = TunableFieldRegistry.GetFields(typeof(TestDerivedTunableComponent));

			Assert.That(fields.Select(field => field.Field.Name), Is.EqualTo(new[] { "_baseValue", "_derivedValue" }));
		}

		[Test]
		public void GetFields_ScriptableObject_FindsTunableFields()
		{
			IReadOnlyList<TunableFieldDescriptor> fields = TunableFieldRegistry.GetFields(typeof(TestTunableSettings));

			Assert.That(fields.Select(field => field.Field.Name), Is.EqualTo(new[] { "_gravity" }));
		}

		[Test]
		public void GetFields_TypeWithoutTunables_ReturnsEmpty()
		{
			Assert.That(TunableFieldRegistry.GetFields(typeof(UnityEngine.Transform)), Is.Empty);
		}
	}
}
