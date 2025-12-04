using UnityEngine;

[ExecuteAlways]
public class CameraController : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("If null the camera will search for a GameObject tagged \"Player\" on Start.")]
    [SerializeField] private Transform target;

    [Header("Dead Zone")]
    [Tooltip("Width and height of the dead zone centered on the camera. The camera does not move while the player stays inside it.")]
    [SerializeField] private Vector2 deadZoneSize = new Vector2(2f, 1.5f);

    [Header("Smoothing")]
    [Tooltip("How fast the camera catches up after the player leaves the dead zone. Smaller = snappier.")]
    [SerializeField] private Vector2 smoothTime = new Vector2(0.12f, 0.12f);

    [Header("Bounds (optional)")]
    [Tooltip("If set, camera position will be clamped to this collider's bounds.")]
    [SerializeField] private BoxCollider2D boundsCollider;
    [SerializeField] private bool useBounds = true;

    private Vector2 velocity; // used by SmoothDamp (x, y)
    private Camera cam;
    private float halfWidth;
    private float halfHeight;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        if (cam == null) cam = Camera.main;
        CacheCameraExtents();

        if (target == null)
        {
            var t = GameObject.FindGameObjectWithTag("Player");
            if (t != null) target = t.transform;
        }
    }

    private void OnValidate()
    {
        // Keep sane values in editor
        deadZoneSize.x = Mathf.Max(0.01f, deadZoneSize.x);
        deadZoneSize.y = Mathf.Max(0.01f, deadZoneSize.y);
        smoothTime.x = Mathf.Max(0.0001f, smoothTime.x);
        smoothTime.y = Mathf.Max(0.0001f, smoothTime.y);

        CacheCameraExtents();
    }

    private void CacheCameraExtents()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        if (cam.orthographic)
        {
            halfHeight = cam.orthographicSize;
            halfWidth = halfHeight * cam.aspect;
        }
        else
        {
            // Fallback values for perspective (not typical for top-down Zelda)
            halfHeight = 5f;
            halfWidth = halfHeight * cam.aspect;
        }
    }

    private void LateUpdate()
    {
        if (target == null) return;

        // recompute extents in case screen size changed
        CacheCameraExtents();

        Vector3 camPos = transform.position;
        Vector2 cameraCenter = new Vector2(camPos.x, camPos.y);
        Vector2 targetPos = new Vector2(target.position.x, target.position.y);

        // Dead zone is centered on camera. If target leaves it we compute the minimal desired camera position
        float halfDeadX = deadZoneSize.x * 0.5f;
        float halfDeadY = deadZoneSize.y * 0.5f;

        float desiredX = camPos.x;
        float desiredY = camPos.y;

        if (targetPos.x > cameraCenter.x + halfDeadX)
            desiredX = targetPos.x - halfDeadX;
        else if (targetPos.x < cameraCenter.x - halfDeadX)
            desiredX = targetPos.x + halfDeadX;

        if (targetPos.y > cameraCenter.y + halfDeadY)
            desiredY = targetPos.y - halfDeadY;
        else if (targetPos.y < cameraCenter.y - halfDeadY)
            desiredY = targetPos.y + halfDeadY;

        // Smoothly move to desired position
        float newX = Mathf.SmoothDamp(camPos.x, desiredX, ref velocity.x, smoothTime.x);
        float newY = Mathf.SmoothDamp(camPos.y, desiredY, ref velocity.y, smoothTime.y);

        Vector3 newPos = new Vector3(newX, newY, camPos.z);

        // Apply bounds if requested
        if (useBounds && boundsCollider != null)
        {
            var bounds = boundsCollider.bounds;
            float minX = bounds.min.x + halfWidth;
            float maxX = bounds.max.x - halfWidth;
            float minY = bounds.min.y + halfHeight;
            float maxY = bounds.max.y - halfHeight;

            // If the world is smaller than the camera, center it
            if (minX > maxX)
                newPos.x = (minX + maxX) * 0.5f;
            else
                newPos.x = Mathf.Clamp(newPos.x, minX, maxX);

            if (minY > maxY)
                newPos.y = (minY + maxY) * 0.5f;
            else
                newPos.y = Mathf.Clamp(newPos.y, minY, maxY);
        }

        transform.position = newPos;
    }
}
