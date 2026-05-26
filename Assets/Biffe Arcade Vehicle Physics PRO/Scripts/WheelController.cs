using UnityEngine;

public class WheelController : MonoBehaviour
{
	public System.Action<float> OnDriftComplete;
	public WheelCollider wheelCollider { get; private set; }
	Vector3 worldPosition;
	Quaternion worldRotation;
	public TrailRenderer skidMark;
	[SerializeField] Transform wheelModel;
	public Transform WheelModel => wheelModel;
	[SerializeField] Collider wheelMeshCollider;
	[SerializeField] Transform ignoreColliderWraper;
	[SerializeField] float skidmarkWidth = 0.5f;
	[SerializeField] float minForceToSkid = 2f;
	[SerializeField] AudioSource skidAudio;
	bool isGrounded = false;
	Rigidbody rb;
	Vector3 velocity;
	Rigidbody wheelRigidbody;
	Vector3 originWheelMeshColliderSize = Vector3.one;
	Car translatedCar;
	Vector3 previousCarPosition;
	float translatedCarRollAngle;


	private void Awake()
	{
		rb = GetComponentInParent<Rigidbody>();
		wheelCollider = GetComponent<WheelCollider>();
		translatedCar = GetComponentInParent<Car>();
		if (translatedCar != null)
		{
			previousCarPosition = translatedCar.transform.position;
		}
		originWheelMeshColliderSize = wheelMeshCollider.transform.localScale;
		wheelMeshCollider.transform.localScale = new Vector3(
			originWheelMeshColliderSize.x * 0.6f,
			originWheelMeshColliderSize.y,
			originWheelMeshColliderSize.z * 0.6f
			);
	}

	private void Start()
	{
		Physics.IgnoreCollision(wheelMeshCollider, wheelCollider, true);
		wheelMeshCollider.enabled = true;
		var ignoreList = ignoreColliderWraper.GetComponentsInChildren<Collider>();
		foreach (Collider c in ignoreList)
		{
			Physics.IgnoreCollision(wheelMeshCollider, c, true);
		}
	}

	Vector3 wheelDirection;
	private void Update()
	{
		if (free) return;
		//wheelModel.transform.position = worldPosition;
		//wheelModel.transform.rotation = worldRotation;

		skidControls();
#if UNITY_EDITOR
		Debug.DrawRay(transform.position, wheelDirection, Color.red);
#endif
	}

	private void FixedUpdate()
	{
		if (free) return;
		wheelCollider.GetWorldPose(out worldPosition, out worldRotation);

		// MovePosition this wheel make car fly away
		//wheelRigidbody.MovePosition(wheelCollider.transform.position);
		//wheelRigidbody.MoveRotation(worldRotation);
		UpdateTranslatedCarRoll();
		wheelModel.position = worldPosition;
		wheelModel.rotation = worldRotation * Quaternion.Euler(translatedCarRollAngle, 0f, 0f);

		isGrounded = Physics.Raycast(transform.position, -transform.up, wheelCollider.radius + 0.1f);
	}

	private void UpdateTranslatedCarRoll()
	{
		if (translatedCar == null)
		{
			return;
		}

		Vector3 carPosition = translatedCar.transform.position;
		Vector3 displacement = carPosition - previousCarPosition;
		previousCarPosition = carPosition;

		if (translatedCar.CurrentSpeed <= 0f || wheelCollider.radius <= 0f)
		{
			return;
		}

		float distance = Vector3.Dot(displacement, translatedCar.transform.forward);
		translatedCarRollAngle += distance / wheelCollider.radius * Mathf.Rad2Deg;
	}

	bool free = false;

	public void Free()
	{
		free = true;
		wheelMeshCollider.transform.localScale = originWheelMeshColliderSize;
		wheelMeshCollider.material = null;
		wheelRigidbody = wheelCollider.gameObject.AddComponent<Rigidbody>();
		wheelRigidbody.isKinematic = false;
		wheelRigidbody.useGravity = true;
		wheelRigidbody.linearVelocity = Vector3.zero;
		wheelRigidbody.linearDamping = 0.5f;
		wheelRigidbody.angularDamping = 0.5f;
		wheelCollider.enabled = false;
		wheelRigidbody.AddForceAtPosition(Vector3.up * 30, wheelRigidbody.transform.position + Random.insideUnitSphere);

		skidMark.emitting = false;
		skidAudio.mute = true;
	}

	public bool IsGrounded => wheelCollider.isGrounded;

	float driftStartTime;
	private void skidControls()
	{
		
		skidMark.startWidth = skidmarkWidth;
		velocity = rb.transform.InverseTransformDirection(rb.linearVelocity);
		if (Mathf.Abs(velocity.x) > minForceToSkid)
		{
			if (isGrounded)
			{
				if(skidMark.emitting != true)
				{
					driftStartTime = Time.realtimeSinceStartup;
				}
				skidMark.emitting = true;
			}
			else
			{
				if (skidMark.emitting != false)
				{
					OnDriftComplete?.Invoke(Time.realtimeSinceStartup - driftStartTime);
					driftStartTime = 0;
				}
				skidMark.emitting = false;

			}
		}
		else
		{
			if (skidMark.emitting != false)
			{
				OnDriftComplete?.Invoke(Time.realtimeSinceStartup - driftStartTime);
				driftStartTime = 0;
			}
			skidMark.emitting = false;

		}
		skidAudio.mute = !skidMark.emitting;
	}
}


