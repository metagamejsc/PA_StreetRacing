using UnityEngine;

/*  Vùng cầu mở: player GIỮ tay để nitro bay qua khe cầu,
 *  toàn bộ police lao theo và rơi xuống nước → "TOO FAST FOR COPS" → Win.
 *
 *  SETUP:
 *   - Tạo empty object đặt TRƯỚC dốc cầu, thêm BoxCollider (isTrigger = TRUE)
 *     trải rộng mặt đường.
 *   - Kéo 1 empty object đặt ở MÉP cầu (chỗ police bay ra) vào "fallEdge".
 *   - Chỉnh jumpDistance/jumpHeight/jumpDuration cho khớp độ rộng khe cầu.
 *   - Player không thể fail đoạn này: nếu không giữ, sau autoLaunchAfter giây
 *     (thời gian thực) sẽ tự bay — đúng chuẩn playable ad.
 */
[RequireComponent(typeof(Collider))]
public class BridgeZone : MonoBehaviour
{
    [Range(0.02f, 1f)]
    public float slowMoScale = 0.12f;

    [Tooltip("Không giữ thì sau từng này giây (thời gian thực) tự bay")]
    public float autoLaunchAfter = 4f;

    [Header("Jump")]
    public float jumpDistance = 35f;
    public float jumpHeight   = 6f;
    public float jumpDuration = 1.5f;

    [Header("Police fall")]
    [Tooltip("Empty object đặt ở mép cầu — police lao tới đây rồi rơi")]
    public Transform fallEdge;

    private bool triggered;

    public float FallEdgeZ => fallEdge != null ? fallEdge.position.z : transform.position.z + 8f;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        if (triggered) return;
        if (other.GetComponentInParent<PlayerChaseController>() == null) return;

        triggered = true;
        ChaseGameManager.Instance?.EnterBridge(this);
    }

    public void ResetZone() => triggered = false;
}
