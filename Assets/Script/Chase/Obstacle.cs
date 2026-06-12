using UnityEngine;

/*  Gắn vào mọi chướng ngại: xe traffic, container, xe tải roadblock.
 *
 *  SETUP:
 *   - Thêm Collider thường (KHÔNG tick isTrigger) bao quanh object.
 *   - Xe traffic chạy tới: đặt moveSpeed > 0 (chậm hơn player để player vượt).
 *   - Container / vật cản đứng yên: moveSpeed = 0.
 *   - Xe tải chặn roadblock: chọn type = RoadblockTruck (không bắn popup né,
 *     RoadblockZone sẽ tự xử lý phần thưởng khi luồn qua).
 */
public class Obstacle : MonoBehaviour
{
    public enum ObstacleType { Traffic, Container, RoadblockTruck }

    public ObstacleType type = ObstacleType.Traffic;

    [Tooltip("Tốc độ chạy tới trước (+Z). 0 = đứng yên")]
    public float moveSpeed = 0f;

    [Header("Near-miss")]
    [Tooltip("Vượt qua mà cách dưới khoảng này → CLOSE CALL")]
    public float closeCallDistance = 1.8f;

    private Vector3 startPos;
    private bool    resolved;

    void Awake() => startPos = transform.position;

    void Update()
    {
        ChaseGameManager gm = ChaseGameManager.Instance;
        bool canMove = gm == null
            || gm.State == ChaseState.Running
            || gm.State == ChaseState.Roadblock
            || gm.State == ChaseState.BridgeWait
            || gm.State == ChaseState.BridgeJump;

        if (canMove && moveSpeed != 0f)
            transform.position += Vector3.forward * moveSpeed * Time.deltaTime;

        if (resolved || type == ObstacleType.RoadblockTruck) return;

        if (gm == null || gm.player == null) return;

        // Player đã vượt qua chướng ngại này → chấm điểm né
        if (gm.player.transform.position.z > transform.position.z + 2f)
        {
            resolved = true;
            float lateral = Mathf.Abs(gm.player.transform.position.x - transform.position.x);
            gm.OnObstacleDodged(this, lateral);
        }
    }

    public void ResetObstacle()
    {
        transform.position = startPos;
        resolved = false;
    }
}
