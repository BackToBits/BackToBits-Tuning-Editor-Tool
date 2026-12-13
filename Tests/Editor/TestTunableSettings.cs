using UnityEngine;

namespace BackToBits.Tuning.Editor.Tests
{
	/// <summary>
	/// ScriptableObject with a tunable value, to check settings assets are supported.
	/// </summary>
	internal sealed class TestTunableSettings : ScriptableObject
	{
		[Tunable("Settings")]
		[SerializeField] private float _gravity = -9.81f;

		/// <summary>
		/// Test gravity value.
		/// </summary>
		public float Gravity
		{
			get => _gravity;
			set => _gravity = value;
		}
	}
}
