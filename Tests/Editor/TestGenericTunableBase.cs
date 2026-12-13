using UnityEngine;

namespace BackToBits.Tuning.Editor.Tests
{
	/// <summary>
	/// Generic base class with a tunable value, to check inherited fields of generic bases are found.
	/// </summary>
	/// <typeparam name="T">Unused type argument.</typeparam>
	internal abstract class TestGenericTunableBase<T> : MonoBehaviour
	{
		[Tunable("Base")]
		[SerializeField] private float _baseValue = 1f;

		/// <summary>
		/// Test value, exposed so the field counts as used.
		/// </summary>
		public float BaseValue => _baseValue;
	}
}
