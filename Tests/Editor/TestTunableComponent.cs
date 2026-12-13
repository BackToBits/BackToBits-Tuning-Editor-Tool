using UnityEngine;

namespace BackToBits.Tuning.Editor.Tests
{
	/// <summary>
	/// Test component with tunable values in two categories and one value that is not tunable.
	/// </summary>
	[AddComponentMenu("")]
	internal sealed class TestTunableComponent : MonoBehaviour
	{
		[Tunable("Movement")]
		[Tooltip("Test speed.")]
		[SerializeField] private float _speed = 5f;

		[Tunable("Jump", Label = "Can Jump At All")]
		[SerializeField] private bool _canJump = true;

		[SerializeField] private int _notTunable = 7;

		/// <summary>
		/// Test speed value.
		/// </summary>
		public float Speed
		{
			get => _speed;
			set => _speed = value;
		}

		/// <summary>
		/// Test toggle value.
		/// </summary>
		public bool CanJump
		{
			get => _canJump;
			set => _canJump = value;
		}

		/// <summary>
		/// Value without [Tunable], which must never be copied or listed.
		/// </summary>
		public int NotTunable
		{
			get => _notTunable;
			set => _notTunable = value;
		}
	}
}
