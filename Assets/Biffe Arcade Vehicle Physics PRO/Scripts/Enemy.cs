using UnityEngine;

public class Enemy : MonoBehaviour
{
    public enum PoliceSide { Left, Right }

    [Header("Setup")]
    [SerializeField] PoliceSide side;
    [SerializeField] Transform player;
    [SerializeField] float laneDistance = 3f;

    [Header("Chase")]
    [SerializeField] float approachSmoothTime = 0.8f;
    [Tooltip("Tốc độ xe cảnh sát rút ngắn khoảng cách Z để bắt kịp player.")]
    [SerializeField] float catchUpSpeed = 8f;
    [Tooltip("Thời gian tăng/giảm tốc khi enemy tiến lên ngang player.")]
    [Min(0.05f)] [SerializeField] float catchUpSmoothTime = 0.65f;
    [Tooltip("Khoảng cách xe cảnh sát vượt lên và lùi xuống sau khi bắt kịp.")]
    [SerializeField] float verticalMovement = 2f;
    [Tooltip("Tốc độ thay đổi nhịp nhanh/chậm khi chạy ngang player.")]
    [SerializeField] float verticalFrequency = 1.25f;
    [Tooltip("Thời gian tăng dần biên độ khi chuyển từ đuổi bắt sang tiến/lùi.")]
    [Min(0.01f)] [SerializeField] float rhythmBlendDuration = 1.25f;
    [Tooltip("Độ mượt của chuyển động tiến/lùi. Tăng nếu Luna vẫn thấy rung.")]
    [Min(0.01f)] [SerializeField] float rhythmSmoothTime = 0.1f;
    [SerializeField] float ramDistance = 0.9f;
    [SerializeField] float ramDuration = 0.35f;
    [SerializeField] float impactStrength = 0.65f;

    [Header("Player Escape")]
    [Tooltip("Thời gian chuyển mượt từ nhịp tiến/lùi sang chạy thẳng khi player dùng Nitro.")]
    [Min(0.01f)] [SerializeField] float escapeVelocityBlendDuration = 0.45f;

    [Header("Wheel Visuals")]
    [SerializeField] Transform[] wheels;
    [Min(0.01f)] [SerializeField] float wheelRadius = 0.35f;
    [SerializeField] Vector3 wheelRotationAxis = Vector3.right;

    [Header("Lose road block")]
    [SerializeField] float frontBurstDistance = 11f;
    [SerializeField] float frontBlockDistance = 4.5f;
    [SerializeField] float rearBlockDistance = 4.5f;
    [Min(0.1f)] [SerializeField] float burstDuration = 0.65f;
    [Min(0.1f)] [SerializeField] float driftDuration = 0.8f;
    [SerializeField] float driftCurveWidth = 3f;
    [SerializeField] float driftForwardOvershoot = 2.5f;
    [SerializeField] float driftRotationAngle = -90f;
    [Range(0.1f, 1f)] [SerializeField] float playerStopProgress = 0.65f;

    Vector3 startPosition;
    Quaternion startRotation;
    Vector3 moveVelocity;
    CarController playerCar;
    float ramTimer;
    float phaseOffset;
    float currentZOffset;
    float catchUpVelocity;
    float rhythmStartTime;
    float rhythmOffset;
    float rhythmVelocity;
    bool rhythmStarted;
    bool isChasing;
    bool isHarassing;
    bool isBlocking;
    bool blockInFront;
    bool frontBlockSequenceRunning;
    bool isEscaping;
    float escapeForwardSpeed;
    float escapeBlendElapsed;
    Vector3 currentWorldVelocity;
    Vector3 escapeStartVelocity;
    Vector3 lastWheelPosition;

    public float FrontBlockSequenceDuration => burstDuration + driftDuration;
    public float FrontPlayerStopDelay => FrontBlockSequenceDuration * playerStopProgress;

    public PoliceSide Side => side;

    void Awake()
    {
        startPosition = transform.position;
        startRotation = transform.rotation;
        phaseOffset = side == PoliceSide.Left ? 0f : Mathf.PI;
        ResolvePlayer();
        if (player != null) currentZOffset = transform.position.z - player.position.z;
        lastWheelPosition = transform.position;
    }

    void LateUpdate()
    {
        if (player == null) ResolvePlayer();
        if (player == null) return;

        if (isEscaping) UpdateEscape();
        else if (isBlocking && !frontBlockSequenceRunning) UpdateBlockFormation();
        else if (isChasing) UpdateChase();

        Vector3 frameMovement = transform.position - lastWheelPosition;
        float travelledDistance = frameMovement.magnitude;
        if (Time.deltaTime > 0f && travelledDistance > 0.00001f)
            currentWorldVelocity = frameMovement / Time.deltaTime;
        RotateWheels(travelledDistance);
        lastWheelPosition = transform.position;
    }

    void ResolvePlayer()
    {
        if (player == null)
        {
            CarController found = FindObjectOfType<CarController>();
            if (found != null) player = found.transform;
        }
        if (player != null) playerCar = player.GetComponent<CarController>();
    }

    void UpdateChase()
    {
        float sideSign = side == PoliceSide.Left ? -1f : 1f;
        currentZOffset = Mathf.SmoothDamp(
            currentZOffset,
            0f,
            ref catchUpVelocity,
            catchUpSmoothTime,
            catchUpSpeed,
            Time.deltaTime);

        if (Mathf.Abs(currentZOffset) < 0.02f && Mathf.Abs(catchUpVelocity) < 0.1f)
        {
            currentZOffset = 0f;
            catchUpVelocity = 0f;
        }

        float forwardOffset = currentZOffset;
        if (isHarassing && currentZOffset == 0f)
        {
            if (!rhythmStarted)
            {
                rhythmStarted = true;
                rhythmStartTime = Time.time;
            }

            float rhythmTime = Time.time - rhythmStartTime;
            float blend = Mathf.SmoothStep(0f, 1f, rhythmTime / rhythmBlendDuration);
            float targetRhythmOffset = Mathf.Sin(rhythmTime * verticalFrequency + phaseOffset)
                * verticalMovement
                * blend;
            rhythmOffset = Mathf.SmoothDamp(
                rhythmOffset,
                targetRhythmOffset,
                ref rhythmVelocity,
                rhythmSmoothTime,
                Mathf.Infinity,
                Time.deltaTime);
            forwardOffset = rhythmOffset;
        }
        else
        {
            rhythmStarted = false;
            rhythmOffset = currentZOffset;
            rhythmVelocity = 0f;
        }

        ramTimer = Mathf.Max(0f, ramTimer - Time.deltaTime);
        float ramOffset = ramTimer > 0f ? -sideSign * ramDistance : 0f;
        Vector3 targetPosition = player.position
            + player.right * (sideSign * laneDistance + ramOffset)
            + player.forward * forwardOffset;

        Vector3 nextPosition = Vector3.SmoothDamp(
            transform.position, targetPosition, ref moveVelocity, approachSmoothTime);

        nextPosition.z = targetPosition.z;
        moveVelocity.z = 0f;

        transform.position = nextPosition;
        transform.rotation = Quaternion.Slerp(transform.rotation, player.rotation, 7f * Time.deltaTime);
    }

    void UpdateBlockFormation()
    {
        float longitudinalOffset = blockInFront ? frontBlockDistance : -rearBlockDistance;
        Vector3 targetPosition = player.position + player.forward * longitudinalOffset;
        transform.position = Vector3.SmoothDamp(
            transform.position, targetPosition, ref moveVelocity, approachSmoothTime * 0.55f);

        Quaternion targetRotation = blockInFront
            ? GetSidewaysBlockRotation()
            : player.rotation;
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 5f * Time.deltaTime);
    }

    void UpdateEscape()
    {
        escapeBlendElapsed += Time.deltaTime;
        float blend = SmootherStep(Mathf.Clamp01(
            escapeBlendElapsed / escapeVelocityBlendDuration));
        Vector3 targetVelocity = player.forward * escapeForwardSpeed;
        Vector3 velocity = Vector3.Lerp(escapeStartVelocity, targetVelocity, blend);
        transform.position += velocity * Time.deltaTime;
        transform.rotation = Quaternion.Slerp(
            transform.rotation, player.rotation, 5f * Time.deltaTime);
    }

    public void BeginApproach()
    {
        if (player != null) currentZOffset = transform.position.z - player.position.z;
        catchUpVelocity = 0f;
        rhythmStarted = false;
        rhythmOffset = currentZOffset;
        rhythmVelocity = 0f;
        isBlocking = false;
        isHarassing = false;
        isChasing = true;
    }

    public void BeginHarassment()
    {
        isHarassing = true;
    }

    public void RamPlayer()
    {
        if (!isHarassing || isBlocking) return;
        ramTimer = ramDuration;
        if (playerCar != null)
        {
            float pushDirection = side == PoliceSide.Left ? 1f : -1f;
            playerCar.ApplyPoliceImpact(pushDirection, impactStrength);
        }
    }

    public void FormRoadBlock(bool inFront)
    {
        StopAllCoroutines();
        isChasing = false;
        isHarassing = false;
        blockInFront = inFront;
        moveVelocity = Vector3.zero;
        isEscaping = false;

        if (inFront)
            StartCoroutine(FrontBlockSequence());
        else
            isBlocking = true;
    }

    public void BeginPlayerEscape(float forwardSpeed)
    {
        StopAllCoroutines();
        isChasing = false;
        isHarassing = false;
        isBlocking = false;
        frontBlockSequenceRunning = false;
        isEscaping = true;
        escapeForwardSpeed = Mathf.Max(0f, forwardSpeed);
        escapeBlendElapsed = 0f;
        Vector3 forwardVelocity = player.forward * escapeForwardSpeed;
        float measuredForwardSpeed = Vector3.Dot(currentWorldVelocity, player.forward);
        Vector3 lateralVelocity = currentWorldVelocity
            - player.forward * measuredForwardSpeed;
        lateralVelocity = Vector3.ClampMagnitude(
            lateralVelocity, Mathf.Max(1f, escapeForwardSpeed * 0.2f));
        escapeStartVelocity = forwardVelocity + lateralVelocity;
        moveVelocity = Vector3.zero;
    }

    System.Collections.IEnumerator FrontBlockSequence()
    {
        frontBlockSequenceRunning = true;
        isBlocking = true;

        Vector3 driftStartLocal = player.InverseTransformPoint(transform.position);
        Quaternion driftStartRotation = transform.rotation;
        float sideSign = side == PoliceSide.Left ? -1f : 1f;
        Vector3 driftEndLocal = new Vector3(0f, driftStartLocal.y, frontBlockDistance);
        Vector3 controlALocal = driftStartLocal
            + Vector3.forward * (frontBurstDistance * 0.65f)
            + Vector3.right * (sideSign * driftCurveWidth * 0.35f);
        Vector3 controlBLocal = driftEndLocal
            + Vector3.forward * (driftForwardOvershoot + frontBurstDistance * 0.25f)
            + Vector3.right * (sideSign * driftCurveWidth);
        float totalDuration = FrontBlockSequenceDuration;
        float elapsed = 0f;
        while (elapsed < totalDuration)
        {
            elapsed += Time.deltaTime;
            float rawProgress = Mathf.Clamp01(elapsed / totalDuration);
            float positionProgress = SmootherStep(rawProgress);
            float rotationProgress = SmootherStep(rawProgress);
            Vector3 localPosition = CubicBezier(
                driftStartLocal,
                controlALocal,
                controlBLocal,
                driftEndLocal,
                positionProgress);
            transform.position = player.TransformPoint(localPosition);

            transform.rotation = Quaternion.Slerp(
                driftStartRotation, GetSidewaysBlockRotation(), rotationProgress);
            yield return null;
        }

        frontBlockSequenceRunning = false;
        moveVelocity = Vector3.zero;
    }

    Quaternion GetSidewaysBlockRotation()
    {
        return player.rotation * Quaternion.Euler(0f, driftRotationAngle, 0f);
    }

    static Vector3 CubicBezier(
        Vector3 start,
        Vector3 controlA,
        Vector3 controlB,
        Vector3 end,
        float progress)
    {
        float inverse = 1f - progress;
        return inverse * inverse * inverse * start
            + 3f * inverse * inverse * progress * controlA
            + 3f * inverse * progress * progress * controlB
            + progress * progress * progress * end;
    }

    static float SmootherStep(float progress)
    {
        return progress * progress * progress
            * (progress * (progress * 6f - 15f) + 10f);
    }

    void RotateWheels(float travelledDistance)
    {
        if (wheels == null || wheels.Length == 0 || wheelRadius <= 0f) return;

        Vector3 axis = wheelRotationAxis.sqrMagnitude > 0f
            ? wheelRotationAxis.normalized
            : Vector3.right;
        float angle = travelledDistance / wheelRadius * Mathf.Rad2Deg;
        foreach (Transform wheel in wheels)
            if (wheel != null) wheel.Rotate(axis, angle, Space.Self);
    }

    public void ResetEnemy()
    {
        StopAllCoroutines();
        transform.SetPositionAndRotation(startPosition, startRotation);
        moveVelocity = Vector3.zero;
        ramTimer = 0f;
        if (player != null) currentZOffset = startPosition.z - player.position.z;
        catchUpVelocity = 0f;
        rhythmStarted = false;
        rhythmOffset = currentZOffset;
        rhythmVelocity = 0f;
        isChasing = false;
        isHarassing = false;
        isBlocking = false;
        frontBlockSequenceRunning = false;
        isEscaping = false;
        escapeForwardSpeed = 0f;
        escapeBlendElapsed = 0f;
        currentWorldVelocity = Vector3.zero;
        escapeStartVelocity = Vector3.zero;
        lastWheelPosition = transform.position;
    }
}
