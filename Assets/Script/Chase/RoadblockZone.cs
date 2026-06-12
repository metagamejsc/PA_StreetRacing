using UnityEngine;

/*  Vùng roadblock: police chặn đường, player phải swipe đúng timing
 *  để luồn qua khe giữa hai xe tải → tự bật nitro khi thoát.
 *
 *  SETUP:
 *   - Tạo empty object đặt TRƯỚC roadblock một đoạn (chỗ bắt đầu slow-motion),
 *     thêm BoxCollider (isTrigger = TRUE) trải rộng cả mặt đường.
 *   - Hai xe tải chặn đường: đặt thủ công, gắn Obstacle (type = RoadblockTruck)
 *     + collider thường — đâm vào là FAILED.
 *   - gapLane = lane có khe hở (0 = trái ngoài cùng). Tutorial hand sẽ tự chỉ
 *     hướng swipe về lane này.
 *   - passDistance = qua khỏi zone bao xa thì tính là thoát (đặt sau đuôi xe tải).
 */
[RequireComponent(typeof(Collider))]
public class RoadblockZone : MonoBehaviour
{
    [Tooltip("Lane có khe hở để luồn qua (0 = trái ngoài cùng)")]
    public int gapLane = 1;

    [Range(0.05f, 1f)]
    public float slowMoScale = 0.35f;

    [Tooltip("Player vượt qua z của zone + khoảng này → thoát thành công, bật nitro")]
    public float passDistance = 10f;

    private bool triggered;

    public float PassZ => transform.position.z + passDistance;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        if (triggered) return;
        if (other.GetComponentInParent<PlayerChaseController>() == null) return;

        triggered = true;
        ChaseGameManager.Instance?.EnterRoadblock(this);
    }

    public void ResetZone() => triggered = false;
}
