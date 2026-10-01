using System.Collections;
using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Target")] [SerializeField] Transform target;
    [SerializeField] Vector3 targetCenterOffset = Vector3.zero;

    [Header("Top-down follow")] [SerializeField]
    Vector3 followOffset = new Vector3(0f, 18f, -4f);

    [SerializeField] Vector3 lookOffset = new Vector3(0f, 0f, 5f);
    [SerializeField] float followSmoothTime = 0.12f;
    [SerializeField] bool lockHorizontalPosition = true;

    [Header("Intro overview (optional)")] [SerializeField]
    Transform overviewPoint;

    [SerializeField] float overviewDuration = 1.5f;
    [SerializeField] float moveToPlayerDuration = 1f;

    Vector3 smoothedAnchor;
    Vector3 anchorVelocity;
    float lockedX;
    bool isFollowing;

    void Start()
    {
        if (target == null) return;
        lockedX = target.position.x;
        smoothedAnchor = GetTargetAnchor();

        if (overviewPoint != null)
            StartCoroutine(PlayIntro());
        else
        {
            isFollowing = true;
            SnapToTarget();
        }
    }

    void LateUpdate()
    {
        if (target == null || !isFollowing) return;

        smoothedAnchor = Vector3.SmoothDamp(
            smoothedAnchor,
            GetTargetAnchor(),
            ref anchorVelocity,
            followSmoothTime,
            Mathf.Infinity,
            Time.deltaTime);

        transform.position = smoothedAnchor + followOffset;
        LookAtRoad();
    }

    public void SnapToTarget()
    {
        if (target == null) return;
        anchorVelocity = Vector3.zero;
        smoothedAnchor = GetTargetAnchor();
        transform.position = smoothedAnchor + followOffset;
        LookAtRoad();
    }

    IEnumerator PlayIntro()
    {
        transform.SetPositionAndRotation(overviewPoint.position, overviewPoint.rotation);
        if (overviewDuration > 0f) yield return new WaitForSeconds(overviewDuration);

        Vector3 startPosition = transform.position;
        Quaternion startRotation = transform.rotation;
        float elapsed = 0f;
        while (elapsed < moveToPlayerDuration)
        {
            elapsed += Time.deltaTime;
            float progress = moveToPlayerDuration <= 0f
                ? 1f
                : Mathf.SmoothStep(0f, 1f, elapsed / moveToPlayerDuration);
            smoothedAnchor = GetTargetAnchor();
            Vector3 desiredPosition = smoothedAnchor + followOffset;
            transform.position = Vector3.Lerp(startPosition, desiredPosition, progress);
            Quaternion desiredRotation = Quaternion.LookRotation(
                smoothedAnchor + lookOffset - desiredPosition);
            transform.rotation = Quaternion.Slerp(startRotation, desiredRotation, progress);
            yield return null;
        }

        isFollowing = true;
        SnapToTarget();
    }

    Vector3 GetTargetAnchor()
    {
        Vector3 anchor = target.position + targetCenterOffset;
        if (lockHorizontalPosition) anchor.x = lockedX + targetCenterOffset.x;
        return anchor;
    }

    void LookAtRoad()
    {
        Vector3 direction = smoothedAnchor + lookOffset - transform.position;
        if (direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
    }
}