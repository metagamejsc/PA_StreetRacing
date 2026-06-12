using System.Collections;
using UnityEngine;

/*  Xe player chạy tới trước theo trục +Z, swipe đổi lane theo trục X.
 *
 *  SETUP:
 *   - Gắn vào root xe player.
 *   - Thêm Rigidbody (isKinematic = TRUE) + BoxCollider (isTrigger = TRUE) bao quanh xe.
 *   - Kéo model xe (child) vào "carModel" để xe nghiêng đẹp khi drift
 *     (nếu để trống sẽ xoay chính root — vẫn chạy được).
 *   - Kéo particle nitro (child, tắt sẵn) vào "nitroVfx" nếu có.
 */
public class PlayerChaseController : MonoBehaviour
{
    [Header("Movement")]
    public float forwardSpeed   = 14f;
    public int   laneCount      = 3;
    [Tooltip("Lane bắt đầu (0 = trái ngoài cùng)")]
    public int   startLane      = 1;
    public float laneWidth      = 2.5f;
    public float laneChangeSpeed = 9f;
    [Tooltip("Góc xoay tối đa khi drift sang lane")]
    public float steerYawAngle  = 25f;

    [Header("Nitro")]
    public float nitroSpeedBonus = 16f;
    public float nitroDuration   = 2.5f;
    public GameObject nitroVfx;

    [Header("Visual (optional)")]
    public Transform carModel;

    private int     currentLane;
    private float   laneCenterX;       // x của tâm đường, suy ra từ vị trí đặt xe
    private bool    isRunning;
    private bool    isJumping;
    private float   nitroEndTime = -1f;
    private float   baseY;
    private Vector3 startPos;
    private Quaternion startRot;
    private Coroutine winDriftRoutine;

    public int   CurrentLane => currentLane;
    public bool  IsNitro     => Time.time < nitroEndTime;
    public bool  IsJumping   => isJumping;
    public bool  IsRunning   => isRunning;
    public float CurrentForwardSpeed =>
        isRunning ? forwardSpeed + (IsNitro ? nitroSpeedBonus : 0f) : 0f;

    void Awake()
    {
        startPos = transform.position;
        startRot = transform.rotation;
        baseY    = startPos.y;

        currentLane = Mathf.Clamp(startLane, 0, laneCount - 1);
        laneCenterX = startPos.x - LaneOffsetX(currentLane);

        if (carModel == null) carModel = transform;
    }

    private float LaneOffsetX(int lane) => (lane - (laneCount - 1) * 0.5f) * laneWidth;
    public  float TargetX               => laneCenterX + LaneOffsetX(currentLane);

    void Update()
    {
        if (!isRunning || isJumping) return;

        if (nitroVfx != null && nitroVfx.activeSelf != IsNitro)
            nitroVfx.SetActive(IsNitro);

        Vector3 pos = transform.position;
        pos.z += CurrentForwardSpeed * Time.deltaTime;

        float targetX = TargetX;
        pos.x = Mathf.Lerp(pos.x, targetX, laneChangeSpeed * Time.deltaTime);

        // Nghiêng xe theo hướng đang lách
        float yaw = Mathf.Clamp((targetX - pos.x) * 18f, -steerYawAngle, steerYawAngle);
        carModel.localRotation = Quaternion.Lerp(
            carModel.localRotation,
            Quaternion.Euler(0f, yaw, -yaw * 0.35f),
            12f * Time.deltaTime);

        transform.position = pos;
    }

    // ── Điều khiển ────────────────────────────────────────────────────────

    public void ChangeLane(int dir)
    {
        if (!isRunning || isJumping) return;

        int next = Mathf.Clamp(currentLane + dir, 0, laneCount - 1);
        if (next == currentLane) return;

        int prev = currentLane;
        currentLane = next;
        ChaseGameManager.Instance?.OnPlayerLaneChanged(prev, next);
    }

    public void ActivateNitro(float duration = -1f)
    {
        nitroEndTime = Time.time + (duration > 0f ? duration : nitroDuration);
        if (nitroVfx != null) nitroVfx.SetActive(true);
    }

    public void StartRunning() => isRunning = true;

    public void StopRunning()
    {
        isRunning = false;
        if (nitroVfx != null) nitroVfx.SetActive(false);
    }

    public void DriftToWinPose(float duration = 1.1f, float distance = 9f, float lateralOffset = 3f, float finalYaw = 35f)
    {
        if (winDriftRoutine != null) StopCoroutine(winDriftRoutine);
        winDriftRoutine = StartCoroutine(DriftToWinPoseRoutine(duration, distance, lateralOffset, finalYaw));
    }

    private IEnumerator DriftToWinPoseRoutine(float duration, float distance, float lateralOffset, float finalYaw)
    {
        isRunning = false;
        nitroEndTime = -1f;
        if (nitroVfx != null) nitroVfx.SetActive(false);

        Vector3 start = transform.position;
        Vector3 forward = startRot * Vector3.forward;
        Vector3 right = startRot * Vector3.right;
        Vector3 control = start + forward * (distance * 0.55f) + right * (lateralOffset * 0.15f);
        Vector3 end = start + forward * distance + right * lateralOffset;

        Quaternion from = transform.rotation;
        Quaternion to = startRot * Quaternion.Euler(0f, finalYaw, 0f);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));

            Vector3 a = Vector3.Lerp(start, control, t);
            Vector3 b = Vector3.Lerp(control, end, t);
            transform.position = Vector3.Lerp(a, b, t);
            transform.rotation = Quaternion.Slerp(from, to, t);

            if (carModel != null && carModel != transform)
            {
                float lean = Mathf.Sin(t * Mathf.PI) * 22f;
                carModel.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Sign(lateralOffset) * lean);
            }

            yield return null;
        }

        transform.position = end;
        transform.rotation = to;
        if (carModel != null && carModel != transform)
            carModel.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Sign(lateralOffset) * 8f);
        winDriftRoutine = null;
    }

    // ── Nhảy qua cầu (BridgeZone gọi) ─────────────────────────────────────

    public void LaunchJump(float distance, float height, float duration)
    {
        if (isJumping) return;
        StartCoroutine(JumpRoutine(distance, height, duration));
    }

    private IEnumerator JumpRoutine(float distance, float height, float duration)
    {
        isJumping = true;
        float startZ = transform.position.z;
        float x      = transform.position.x;
        float t      = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float tc = Mathf.Clamp01(t);
            float y  = baseY + 4f * height * tc * (1f - tc);   // parabol
            transform.position = new Vector3(x, y, startZ + distance * tc);

            // Ngóc đầu lúc cất cánh, chúi nhẹ lúc đáp
            float pitch = Mathf.Lerp(-22f, 12f, tc);
            carModel.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            yield return null;
        }

        transform.position     = new Vector3(x, baseY, startZ + distance);
        carModel.localRotation = Quaternion.identity;
        isJumping = false;
    }

    // ── Va chạm ───────────────────────────────────────────────────────────

    void OnTriggerEnter(Collider other)
    {
        if (!isRunning || isJumping) return;

        Obstacle ob = other.GetComponentInParent<Obstacle>();
        if (ob != null)
            ChaseGameManager.Instance?.OnPlayerCrash(ob);
    }

    // ── Reset (retry sau FAILED) ──────────────────────────────────────────

    public void ResetRunner()
    {
        StopAllCoroutines();
        winDriftRoutine = null;
        isJumping    = false;
        isRunning    = false;
        nitroEndTime = -1f;
        currentLane  = Mathf.Clamp(startLane, 0, laneCount - 1);

        transform.position = startPos;
        transform.rotation = startRot;
        if (carModel != transform) carModel.localRotation = Quaternion.identity;
        if (nitroVfx != null) nitroVfx.SetActive(false);
    }
}
