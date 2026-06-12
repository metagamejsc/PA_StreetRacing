using System.Collections;
using UnityEngine;

/*  Xe police bám đuôi player. Đặt xe trong scene ở vị trí muốn nó bám
 *  (offset so với player được ghi lại lúc Start — kéo thả ở đâu bám ở đó).
 *
 *  SETUP:
 *   - Gắn vào root xe police (không cần collider/rigidbody).
 *   - Kéo particle nước bắn (child, tắt sẵn) vào "splashVfx" nếu có.
 *   - Gắn thêm PoliceLightFlasher nếu muốn đèn nhấp nháy.
 */
public class PoliceChaser : MonoBehaviour
{
    public enum Mode { Idle, Follow, Catch, Fall, Stopped }

    [Header("Follow")]
    public float followLerp    = 3.5f;
    [Tooltip("Biên độ lượn trái phải cho sống động")]
    public float swayAmplitude = 0.8f;
    public float swaySpeed     = 1.4f;

    [Header("Fall (đoạn cầu mở)")]
    [Tooltip("Tốc độ lao tới mép cầu trước khi rơi")]
    public float chargeSpeed = 26f;
    public float gravity     = 25f;
    [Tooltip("Cao độ mặt nước — rơi tới đây thì dừng + splash")]
    public float waterY      = -4f;
    public GameObject splashVfx;

    private Mode       mode = Mode.Idle;
    private Vector3    followOffset;
    private Vector3    startPos;
    private Quaternion startRot;
    private float      swayPhase;
    private PlayerChaseController player;

    void Start()
    {
        player = ChaseGameManager.Instance != null
            ? ChaseGameManager.Instance.player
            : FindObjectOfType<PlayerChaseController>();

        startPos  = transform.position;
        startRot  = transform.rotation;
        swayPhase = Random.value * 10f;

        if (player != null) followOffset = startPos - player.transform.position;
        if (splashVfx != null) splashVfx.SetActive(false);
    }

    public void StartFollowing() => mode = Mode.Follow;
    public void StopChase()      => mode = Mode.Stopped;

    // Player va chạm → police áp sát thể hiện "bị bắt"
    public void CatchPlayer()
    {
        if (mode == Mode.Follow || mode == Mode.Idle) mode = Mode.Catch;
    }

    void Update()
    {
        if (player == null) return;

        if (mode == Mode.Follow)
        {
            Vector3 target = player.transform.position + followOffset;
            target.x += Mathf.Sin(Time.time * swaySpeed + swayPhase) * swayAmplitude;
            target.y  = startPos.y;
            transform.position = Vector3.Lerp(transform.position, target, followLerp * Time.deltaTime);
        }
        else if (mode == Mode.Catch)
        {
            Vector3 target = player.transform.position + followOffset * 0.35f;
            target.y = startPos.y;
            transform.position = Vector3.Lerp(transform.position, target, followLerp * 1.5f * Time.deltaTime);
        }
    }

    // ── Rơi xuống nước (BridgeZone gọi qua GameManager) ──────────────────

    public void FallIntoWater(float edgeZ)
    {
        if (mode == Mode.Fall) return;
        mode = Mode.Fall;
        StopAllCoroutines();
        StartCoroutine(FallRoutine(edgeZ));
    }

    private IEnumerator FallRoutine(float edgeZ)
    {
        // Lao hết tốc lực tới mép cầu
        while (transform.position.z < edgeZ)
        {
            transform.position += Vector3.forward * chargeSpeed * Time.deltaTime;
            yield return null;
        }

        // Bay khỏi mép → rơi tự do, lộn nhào
        Vector3 vel    = Vector3.forward * chargeSpeed;
        float   tumble = Random.Range(60f, 140f);

        while (transform.position.y > waterY)
        {
            vel.y -= gravity * Time.deltaTime;
            transform.position += vel * Time.deltaTime;
            transform.Rotate(tumble * Time.deltaTime, 0f, 0f, Space.Self);
            yield return null;
        }

        if (splashVfx != null) splashVfx.SetActive(true);
        ChaseGameManager.Instance?.OnPoliceSplash();
        mode = Mode.Stopped;
    }

    public void ResetChaser()
    {
        StopAllCoroutines();
        transform.position = startPos;
        transform.rotation = startRot;
        if (splashVfx != null) splashVfx.SetActive(false);
        mode = Mode.Idle;
    }
}
