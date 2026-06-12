using UnityEngine;

/*  Camera bám sau player. Đặt camera ở vị trí mong muốn so với player
 *  trong scene — offset được ghi lại lúc Start, kéo thả ở đâu bám ở đó.
 *  FOV tự mở rộng khi nitro cho cảm giác tốc độ.
 */
public class ChaseCameraFollow : MonoBehaviour
{
    [Tooltip("Để trống sẽ tự tìm PlayerChaseController")]
    public Transform target;

    public float followLerp = 6f;
    [Range(0f, 1f)]
    [Tooltip("Camera bám theo player ngang (X) bao nhiêu phần — 0 = đứng giữa đường")]
    public float xFollowRatio = 0.4f;
    [Range(0f, 1f)]
    [Tooltip("Camera bám theo player dọc (Y) bao nhiêu phần khi nhảy cầu")]
    public float yFollowRatio = 0.35f;

    [Header("Nitro FOV")]
    public float nitroFovBoost = 10f;
    public float fovLerp = 4f;

    private Vector3 offset;
    private Vector3 baseTargetPos;
    private float   baseFov;
    private Camera  cam;
    private PlayerChaseController player;

    void Start()
    {
        if (target == null)
        {
            player = FindObjectOfType<PlayerChaseController>();
            if (player != null) target = player.transform;
        }
        else
        {
            player = target.GetComponent<PlayerChaseController>();
        }

        cam = GetComponent<Camera>();
        if (cam != null) baseFov = cam.fieldOfView;

        if (target != null)
        {
            baseTargetPos = target.position;
            offset        = transform.position - target.position;
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        transform.position = Vector3.Lerp(transform.position, DesiredPosition(), followLerp * Time.deltaTime);

        if (cam != null)
        {
            float targetFov = baseFov + (player != null && player.IsNitro ? nitroFovBoost : 0f);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, fovLerp * Time.deltaTime);
        }
    }

    private Vector3 DesiredPosition()
    {
        return new Vector3(
            baseTargetPos.x + offset.x + (target.position.x - baseTargetPos.x) * xFollowRatio,
            baseTargetPos.y + offset.y + (target.position.y - baseTargetPos.y) * yFollowRatio,
            target.position.z + offset.z);
    }

    // GameManager gọi khi retry để camera không lerp xuyên cả map
    public void SnapToTarget()
    {
        if (target == null) return;
        transform.position = DesiredPosition();
        if (cam != null) cam.fieldOfView = baseFov;
    }
}
