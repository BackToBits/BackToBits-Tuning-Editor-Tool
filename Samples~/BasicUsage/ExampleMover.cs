using UnityEngine;

namespace BackToBits.Tuning.Samples.BasicUsage
{
	/// <summary>
	/// Moves its object back and forth. Its [Tunable] fields show in the Tuning window; the reference to the settings
	/// asset does not, because wiring stays in the regular Inspector.
	/// </summary>
	public sealed class ExampleMover : MonoBehaviour
	{
		[Header("Motion")]
		[Tunable("Movement", Order = 0)]
		[Tooltip("Distance travelled to each side of the start position, in meters.")]
		[Range(0f, 10f)]
		[SerializeField] private float _distance = 2f;

		[Tunable("Movement", Order = 1)]
		[Tooltip("Full back-and-forth trips per second.")]
		[Range(0.1f, 5f)]
		[SerializeField] private float _frequency = 0.5f;

		[Header("Look")]
		[Tunable("Visuals", Label = "Face Movement Direction")]
		[Tooltip("Rotate the object to look where it is going.")]
		[SerializeField] private bool _facesDirection = true;

		[Header("References")]
		[Tooltip("Optional shared settings. Not tunable here: open the asset itself in the Tuning window.")]
		[SerializeField] private ExampleSettings _settings;

		private Vector3 _startPosition;

		private void Awake()
		{
			_startPosition = transform.position;
		}

		private void Update()
		{
			// Tunable values are read every frame, so changes made while playing take effect immediately
			float speedScale = _settings != null ? _settings.SpeedScale : 1f;
			float phase = Time.time * _frequency * speedScale * Mathf.PI * 2f;
			Vector3 offset = Vector3.right * (Mathf.Sin(phase) * _distance);
			Vector3 previousPosition = transform.position;

			transform.position = _startPosition + offset;

			if (_facesDirection) FaceMovement(transform.position - previousPosition);
		}

		private void FaceMovement(Vector3 movement)
		{
			if (movement.sqrMagnitude < Mathf.Epsilon) return;

			transform.rotation = Quaternion.LookRotation(movement.normalized, Vector3.up);
		}
	}
}
