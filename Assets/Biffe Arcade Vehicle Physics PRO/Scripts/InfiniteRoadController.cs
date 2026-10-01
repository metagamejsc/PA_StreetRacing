using System.Collections.Generic;
using UnityEngine;

public class InfiniteRoadController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] Transform player;
    [SerializeField] GameObject roadSegmentPrefab;
    [SerializeField] GameObject finishPrefab;

    [Header("Road Pool")]
    [Min(3)] [SerializeField] int segmentCount = 6;
    [Tooltip("Để 0 để tự lấy chiều dài từ Renderer hoặc Collider của prefab.")]
    [Min(0f)] [SerializeField] float segmentLength;
    [Tooltip("Chiều dài dùng trên Luna nếu runtime không đọc được Bounds của prefab.")]
    [Min(1f)] [SerializeField] float fallbackSegmentLength = 100f;
    [Min(0f)] [SerializeField] float recycleDistanceBehind = 15f;
    [SerializeField] Vector3 segmentRotation;

    [Header("Finish")]
    [Tooltip("Khoảng cách cộng thêm tính từ tâm đoạn đường cuối.")]
    [SerializeField] float finishForwardOffset;
    [SerializeField] Vector3 finishLocalOffset;
    [Min(0f)] [SerializeField] float finishPassedDistance = 2f;

    readonly List<Transform> segments = new List<Transform>();
    Transform finishInstance;
    float finishPositionZ;
    bool finishSpawned;
    bool finishPassed;

    public bool FinishSpawned => finishSpawned;
    public bool HasPlayerPassedFinish => finishPassed;
    public float SegmentLength => segmentLength;

    void Awake()
    {
        ResolvePlayer();
        BuildRoadPool();
    }

    void Update()
    {
        if (player == null) ResolvePlayer();
        if (player == null) return;

        RecycleSegments();

        if (finishSpawned && !finishPassed &&
            player.position.z >= finishPositionZ + finishPassedDistance)
        {
            finishPassed = true;
        }
    }

    void ResolvePlayer()
    {
        if (player != null) return;
        CarController car = FindObjectOfType<CarController>();
        if (car != null) player = car.transform;
    }

    void BuildRoadPool()
    {
        if (roadSegmentPrefab == null)
        {
            Debug.LogWarning("[InfiniteRoad] Chưa gán Road Segment Prefab.", this);
            return;
        }

        GameObject firstSegment = Instantiate(
            roadSegmentPrefab,
            transform.position,
            Quaternion.Euler(segmentRotation),
            transform);

        if (segmentLength <= 0f) segmentLength = MeasureSegmentLength(firstSegment);
        if (segmentLength <= 0f)
        {
            segmentLength = fallbackSegmentLength;
            Debug.LogWarning(
                "[InfiniteRoad] Không đọc được Bounds trên runtime. Dùng Fallback Segment Length = "
                + fallbackSegmentLength + ".",
                this);
        }

        float startZ = player != null
            ? Mathf.Floor(player.position.z / segmentLength) * segmentLength
            : transform.position.z;

        firstSegment.transform.SetPositionAndRotation(
            new Vector3(transform.position.x, transform.position.y, startZ),
            Quaternion.Euler(segmentRotation));
        firstSegment.name = roadSegmentPrefab.name + "_0";
        segments.Add(firstSegment.transform);

        for (int index = 1; index < segmentCount; index++)
        {
            GameObject segment = Instantiate(
                roadSegmentPrefab,
                new Vector3(transform.position.x, transform.position.y, startZ + index * segmentLength),
                Quaternion.Euler(segmentRotation),
                transform);
            segment.name = roadSegmentPrefab.name + "_" + index;
            segments.Add(segment.transform);
        }
    }

    float MeasureSegmentLength(GameObject segment)
    {
        Renderer[] renderers = segment.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds bounds = renderers[0].bounds;
            for (int index = 1; index < renderers.Length; index++)
                bounds.Encapsulate(renderers[index].bounds);
            return bounds.size.z;
        }

        Collider[] colliders = segment.GetComponentsInChildren<Collider>();
        if (colliders.Length > 0)
        {
            Bounds bounds = colliders[0].bounds;
            for (int index = 1; index < colliders.Length; index++)
                bounds.Encapsulate(colliders[index].bounds);
            return bounds.size.z;
        }

        return 0f;
    }

    void RecycleSegments()
    {
        if (segments.Count < 2 || segmentLength <= 0f) return;

        float farthestZ = GetFarthestSegmentZ();
        foreach (Transform segment in segments)
        {
            if (segment.position.z + segmentLength * 0.5f <
                player.position.z - recycleDistanceBehind)
            {
                farthestZ += segmentLength;
                Vector3 position = segment.position;
                position.z = farthestZ;
                segment.position = position;
            }
        }
    }

    float GetFarthestSegmentZ()
    {
        float farthestZ = float.MinValue;
        foreach (Transform segment in segments)
            if (segment != null) farthestZ = Mathf.Max(farthestZ, segment.position.z);
        return farthestZ;
    }

    public void SpawnFinish()
    {
        float defaultDistance = segmentLength > 0f
            ? segmentLength * Mathf.Max(1, segmentCount - 1)
            : 40f;
        SpawnFinish(defaultDistance);
    }

    public void SpawnFinish(float distanceAhead)
    {
        if (finishSpawned) return;
        if (finishPrefab == null)
        {
            Debug.LogWarning("[InfiniteRoad] Chưa gán Finish Prefab.", this);
            return;
        }

        float minimumDistance = segmentLength > 0f ? segmentLength * 0.5f : 10f;
        float targetDistance = Mathf.Max(minimumDistance, distanceAhead - finishPassedDistance);
        finishPositionZ = player.position.z + targetDistance + finishForwardOffset;
        Vector3 position = new Vector3(transform.position.x, transform.position.y, finishPositionZ)
            + finishLocalOffset;
        finishInstance = Instantiate(finishPrefab, position, Quaternion.identity, transform).transform;
        finishInstance.name = finishPrefab.name + "_Finish";
        finishSpawned = true;
        finishPassed = false;
    }
}
