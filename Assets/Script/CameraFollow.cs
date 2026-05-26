using UnityEngine;

// Attach to Main Camera. Follows the player car along the Z axis only
// so the road scrolls correctly while X / Y stay fixed.
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    [Tooltip("Z offset from the target (negative = camera behind car)")]
    public float offsetZ = -8f;
    public float smoothSpeed = 8f;

    void LateUpdate()
    {
        if (target == null) return;

        float targetZ   = target.position.z + offsetZ;
        Vector3 desired = new Vector3(transform.position.x, transform.position.y, targetZ);
        transform.position = Vector3.Lerp(transform.position, desired, smoothSpeed * Time.deltaTime);
    }

    // Call this after cars are reset so the camera doesn't slowly drift
    // back from the previous race position — which would leave cars invisible
    // behind the camera for several seconds.
    public void SnapToTarget()
    {
        if (target == null) return;
        float z = target.position.z + offsetZ;
        transform.position = new Vector3(transform.position.x, transform.position.y, z);
    }
}
