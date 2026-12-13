using UnityEngine;

namespace BackToBits.Tuning.Editor.Tests
{
	/// <summary>
	/// Component deriving from a generic tunable base, adding its own tunable value.
	/// </summary>
	[AddComponentMenu("")]
	internal sealed class TestDerivedTunableComponent : TestGenericTunableBase<int>
	{
		[Tunable("Derived")]
		[SerializeField] private int _derivedValue = 3;

		/// <summary>
		/// Test value, exposed so the field counts as used.
		/// </summary>
		public int DerivedValue => _derivedValue;
	}
}
