using UnityEngine;

namespace BackToBits.Tuning.Samples.BasicUsage
{
	/// <summary>
	/// Settings asset shared by several objects. Select it in the Project window (or in the Tuning window's Assets sidebar)
	/// to tune it.
	/// </summary>
	[CreateAssetMenu(fileName = "ExampleSettings", menuName = "BackToBits/Tuning Samples/Example Settings")]
	public sealed class ExampleSettings : ScriptableObject
	{
		[Tunable("Global")]
		[Tooltip("Multiplies the speed of every Example Mover that uses these settings.")]
		[Range(0f, 3f)]
		[SerializeField] private float _speedScale = 1f;

		/// <summary>
		/// Speed multiplier for every Example Mover that uses these settings.
		/// </summary>
		public float SpeedScale => _speedScale;
	}
}
