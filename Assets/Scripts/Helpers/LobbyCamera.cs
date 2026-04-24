using UnityEngine;

public class LobbyCamera : MonoBehaviour {
    [Header("Center")]
    [SerializeField] Transform targetTransform;
    [SerializeField] Vector3 centerPoint = Vector3.zero;
    [SerializeField] bool useTargetTransform = true;

    [Header("Orbit")]
    [SerializeField] float rotationSpeed = 20f;
    [SerializeField] float radius = 10f;
    [SerializeField] bool clockwise = false;
    [SerializeField] float heightOffset = 0f;
    [SerializeField] bool maintainStartingHeight = true;

    [Header("Options")]
    [SerializeField] bool autoRotate = true;
    [SerializeField] bool lookAtCenter = true;
    [SerializeField] bool lockPitch = false;
    [SerializeField] bool smoothMovement = true;
    [SerializeField] float smoothTime = 0.1f;

    private float angleRad;
    private float startHeight;
    private float currentRadius;

    void Start() {
        startHeight = transform.position.y;
        Vector3 center = GetCenter();
        Vector3 offset = new Vector3(transform.position.x - center.x, 0, transform.position.z - center.z);
        angleRad = Mathf.Atan2(offset.z, offset.x);
        currentRadius = radius > 0 ? radius : offset.magnitude;
        if (radius <= 0) radius = currentRadius;
    }

    void LateUpdate() {
        if (autoRotate) {
            angleRad += (rotationSpeed * Mathf.Deg2Rad) * (clockwise ? -1 : 1) * Time.deltaTime;
        }

        Vector3 center = GetCenter();
        Vector3 newPos = center + new Vector3(Mathf.Cos(angleRad) * currentRadius, 0f, Mathf.Sin(angleRad) * currentRadius);
        newPos.y = startHeight + heightOffset;

        if (smoothMovement) {
            transform.position = Vector3.Lerp(transform.position, newPos, Mathf.Clamp01(Time.deltaTime / smoothTime));
        } else {
            transform.position = newPos;
        }

        if (lookAtCenter) {
            // Lock pitch if necessary
            if (lockPitch) {
                transform.LookAt(new Vector3(center.x, transform.position.y, center.z));
            } else {
                transform.LookAt(center);
            }
        }
    }

    private Vector3 GetCenter() {
        return targetTransform ? targetTransform.position : centerPoint;
    }
}