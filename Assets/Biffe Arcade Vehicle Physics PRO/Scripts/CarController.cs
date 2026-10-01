using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    [Header("Movement")] [SerializeField] float cruiseSpeed = 18f;
    [SerializeField] float acceleration = 8f;
    [SerializeField] float nitroSpeed = 42f;
    [SerializeField] float nitroAcceleration = 28f;

    [Header("Police impact")] [Tooltip("Bật nếu muốn cảnh sát có thể đẩy player lệch khỏi giữa làn.")] [SerializeField]
    bool enablePoliceLateralImpact;

    [SerializeField] float impactReturnSpeed = 5f;

    [Tooltip("Bật nếu muốn model xe nghiêng khi bị cảnh sát đâm.")] [SerializeField]
    bool enableImpactTilt;

    [SerializeField] float impactTilt = 10f;
    [SerializeField] Transform carVisual;

    [Header("Effects (optional)")] [SerializeField]
    GameObject nitroEffect;

    [Header("Nitro Trail Density")]
    [SerializeField] ParticleSystem[] nitroTrails;
    [Min(0f)] [SerializeField] float nitroTrailRateOverTime = 180f;
    [Min(0f)] [SerializeField] float nitroTrailRateOverDistance = 30f;
    [Min(1)] [SerializeField] int nitroTrailMaxParticles = 600;

    [Header("Wheel Visuals")]
    [SerializeField] Transform[] wheels;
    [Min(0.01f)] [SerializeField] float wheelRadius = 0.35f;
    [SerializeField] Vector3 wheelRotationAxis = Vector3.right;

    Rigidbody body;
    float centerX;
    float currentSpeed;
    float lateralOffset;
    bool isRunning;
    bool isNitro;
    bool isStoppingSmoothly;
    float smoothStopDeceleration;

    public float CurrentSpeed => currentSpeed;
    public bool IsNitro => isNitro;
    public bool IsRunning => isRunning;

    public float GetNitroTravelDistance(float duration)
    {
        duration = Mathf.Max(0f, duration);
        float startSpeed = Mathf.Min(currentSpeed, nitroSpeed);
        if (nitroAcceleration <= 0f) return startSpeed * duration;

        float accelerationTime = Mathf.Max(0f, nitroSpeed - startSpeed) / nitroAcceleration;
        float acceleratingDuration = Mathf.Min(duration, accelerationTime);
        float distance = startSpeed * acceleratingDuration
            + 0.5f * nitroAcceleration * acceleratingDuration * acceleratingDuration;
        distance += nitroSpeed * Mathf.Max(0f, duration - acceleratingDuration);
        return distance;
    }

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.None;
        centerX = transform.position.x;
        if (carVisual == null) carVisual = transform;
        if ((nitroTrails == null || nitroTrails.Length == 0) && nitroEffect != null)
            nitroTrails = nitroEffect.GetComponentsInChildren<ParticleSystem>(true);
        ConfigureNitroTrails();
        SetNitroEffect(false);
    }

    void Update()
    {
        float deltaTime = Time.deltaTime;
        float targetSpeed = isRunning ? (isNitro ? nitroSpeed : cruiseSpeed) : 0f;
        float speedChange = isStoppingSmoothly
            ? smoothStopDeceleration
            : isNitro ? nitroAcceleration : acceleration;
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, speedChange * deltaTime);

        if (isStoppingSmoothly && Mathf.Approximately(currentSpeed, 0f))
        {
            isStoppingSmoothly = false;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        lateralOffset = Mathf.MoveTowards(lateralOffset, 0f, impactReturnSpeed * deltaTime);
        Vector3 nextPosition = transform.position;
        nextPosition.x = centerX + lateralOffset;
        nextPosition += transform.forward * (currentSpeed * deltaTime);
        transform.position = nextPosition;
        RotateWheels(currentSpeed, deltaTime);

        if (carVisual != transform && enableImpactTilt)
        {
            float normalizedOffset = Mathf.Clamp(lateralOffset, -1f, 1f);
            carVisual.localRotation = Quaternion.Lerp(
                carVisual.localRotation,
                Quaternion.Euler(0f, normalizedOffset * impactTilt, -normalizedOffset * impactTilt),
                10f * deltaTime);
        }
        else if (carVisual != transform && carVisual.localRotation != Quaternion.identity)
        {
            carVisual.localRotation = Quaternion.Slerp(
                carVisual.localRotation, Quaternion.identity, 12f * deltaTime);
        }
    }

    public void StartDriving()
    {
        isStoppingSmoothly = false;
        isRunning = true;
    }

    public void ActivateNitro()
    {
        if (!isRunning) return;
        isNitro = true;
        SetNitroEffect(true);
    }

    public void ApplyPoliceImpact(float direction, float strength)
    {
        if (!enablePoliceLateralImpact || !isRunning || isNitro) return;
        lateralOffset += Mathf.Sign(direction) * Mathf.Abs(strength);
    }

    public void StopCar()
    {
        isRunning = false;
        isNitro = false;
        isStoppingSmoothly = false;
        currentSpeed = 0f;
        lateralOffset = 0f;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        SetNitroEffect(false);
    }

    public void StopCarSmoothly(float duration)
    {
        if (duration <= 0f)
        {
            StopCar();
            return;
        }

        isRunning = false;
        isNitro = false;
        isStoppingSmoothly = currentSpeed > 0f;
        smoothStopDeceleration = Mathf.Max(0.01f, currentSpeed / duration);
        lateralOffset = 0f;
        SetNitroEffect(false);
    }

    void SetNitroEffect(bool active)
    {
        if (active) ConfigureNitroTrails();
        if (nitroEffect != null) nitroEffect.SetActive(active);
    }

    void ConfigureNitroTrails()
    {
        if (nitroTrails == null) return;

        foreach (ParticleSystem trail in nitroTrails)
        {
            if (trail == null) continue;

            ParticleSystem.EmissionModule emission = trail.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(nitroTrailRateOverTime);
            emission.rateOverDistance = new ParticleSystem.MinMaxCurve(nitroTrailRateOverDistance);

            ParticleSystem.MainModule main = trail.main;
            main.maxParticles = nitroTrailMaxParticles;
        }
    }

    void RotateWheels(float speed, float deltaTime)
    {
        if (wheels == null || wheels.Length == 0 || wheelRadius <= 0f) return;

        Vector3 axis = wheelRotationAxis.sqrMagnitude > 0f
            ? wheelRotationAxis.normalized
            : Vector3.right;
        float angle = speed / wheelRadius * Mathf.Rad2Deg * deltaTime;
        foreach (Transform wheel in wheels)
            if (wheel != null) wheel.Rotate(axis, angle, Space.Self);
    }
}
