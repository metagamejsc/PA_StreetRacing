using UnityEngine;

public class WheelController : MonoBehaviour
{
	[SerializeField] Transform wheelModel;
	[SerializeField] bool rotateByVehicleSpeed = true;
	[SerializeField] float autoRotateSpeed = 720f;
	[SerializeField] float rotateMultiplier = 1f;

	public WheelCollider wheelCollider { get; private set; }
	public Transform WheelModel => wheelModel;

	Rigidbody rb;
	Car car;
	Vector3 previousCarPosition;
	float rollAngle;

	private void Awake()
	{
		wheelCollider = GetComponent<WheelCollider>();
		rb = GetComponentInParent<Rigidbody>();
		car = GetComponentInParent<Car>();

		if (wheelModel == null)
		{
			wheelModel = transform;
		}

		if (car != null)
		{
			previousCarPosition = car.transform.position;
		}
	}

	private void FixedUpdate()
	{
		UpdateRollAngle();
		UpdateWheelModel();
	}

	private void UpdateRollAngle()
	{
		float rollDelta;
		if (rotateByVehicleSpeed && TryGetForwardDistance(out float distance))
		{
			float radius = wheelCollider != null && wheelCollider.radius > 0f ? wheelCollider.radius : 0.35f;
			rollDelta = distance / radius * Mathf.Rad2Deg;
		}
		else
		{
			rollDelta = autoRotateSpeed * Time.fixedDeltaTime;
		}

		rollAngle += rollDelta * rotateMultiplier;
	}

	private bool TryGetForwardDistance(out float distance)
	{
		distance = 0f;

		if (car != null)
		{
			Vector3 carPosition = car.transform.position;
			Vector3 displacement = carPosition - previousCarPosition;
			previousCarPosition = carPosition;

			distance = Vector3.Dot(displacement, car.transform.forward);
			return true;
		}

		if (rb == null)
		{
			return false;
		}

		float forwardSpeed = Vector3.Dot(rb.linearVelocity, transform.forward);
		distance = forwardSpeed * Time.fixedDeltaTime;
		return true;
	}

	private void UpdateWheelModel()
	{
		if (wheelModel == null)
		{
			return;
		}

		if (wheelCollider != null)
		{
			wheelCollider.GetWorldPose(out Vector3 worldPosition, out Quaternion worldRotation);
			wheelModel.position = worldPosition;
			wheelModel.rotation = worldRotation * Quaternion.Euler(rollAngle, 0f, 0f);
			return;
		}

		wheelModel.localRotation = Quaternion.Euler(rollAngle, 0f, 0f);
	}
}
