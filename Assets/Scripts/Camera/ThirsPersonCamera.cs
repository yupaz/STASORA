using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(100)]
public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Camera")]
    [SerializeField, Min(0.1f)] private float distance = 2f;
    [SerializeField] private float sensitivity = 0.10f;
    [SerializeField] private float pitch = 15f;

    [Header("Vertical Limits")]
    [SerializeField] private float minPitch = -20f;
    [SerializeField] private float maxPitch = 55f;

    [Header("Vertical Follow")]
    [SerializeField, Min(0.01f)] private float verticalSmoothTime = 0.06f;
    [SerializeField, Min(0f)] private float maxVerticalLag = 0.15f;

    [Header("Camera Collision")]
    [SerializeField] private LayerMask collisionLayers = Physics.DefaultRaycastLayers;
    [SerializeField, Min(0.01f)] private float collisionRadius = 0.22f;
    [SerializeField, Min(0f)] private float collisionPadding = 0.04f;
    [SerializeField, Min(0.01f)] private float zoomOutSmoothTime = 0.18f;
    [SerializeField, Min(0.01f)] private float collisionPitchSmoothTime = 0.18f;

    private readonly RaycastHit[] collisionHits = new RaycastHit[16];

    private Transform playerRoot;
    private float yaw;
    private float cameraHeight;
    private float verticalVelocity;
    private float currentDistance;
    private float zoomVelocity;
    private bool resetFollow;
    private bool cursorLocked = true;
    private float displayedPitch;
    private float collisionPitchVelocity;
    private bool useHighAngle;

    private void Awake ()
    {
        yaw = transform.eulerAngles.y;

        if ( target == null ) return;

        CharacterController playerController = target.GetComponentInParent<CharacterController>();
        playerRoot = playerController != null ? playerController.transform : target;
    }

    private void OnEnable ()
    {
        resetFollow = true;
        SetCursorLocked(cursorLocked);
    }

    private void LateUpdate ()
    {
        if ( !DimensionTransition.InputLocked )
        {
            HandleCursor();

            if ( cursorLocked && Mouse.current != null )
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                yaw += delta.x * sensitivity;
                pitch = Mathf.Clamp(pitch - delta.y * sensitivity, minPitch, maxPitch);
            }
        }

        if ( target == null ) return;

        Vector3 targetPosition = target.position;

        if ( resetFollow )
        {
            cameraHeight = targetPosition.y;
            verticalVelocity = 0f;
            zoomVelocity = 0f;
        }
        else
        {
            cameraHeight = Mathf.SmoothDamp(
                cameraHeight, targetPosition.y, ref verticalVelocity, verticalSmoothTime);

            float clampedHeight = Mathf.Clamp(
                cameraHeight,
                targetPosition.y - maxVerticalLag,
                targetPosition.y + maxVerticalLag);

            if ( clampedHeight != cameraHeight )
                verticalVelocity = 0f;

            cameraHeight = clampedHeight;
        }

        Vector3 focusPoint = new Vector3(targetPosition.x, cameraHeight, targetPosition.z);

        if ( resetFollow )
        {
            displayedPitch = pitch;
            collisionPitchVelocity = 0f;
            useHighAngle = false;
        }

        Physics.SyncTransforms();

        Quaternion normalRotation = Quaternion.Euler(pitch, yaw, 0f);
        float normalDistance = GetClearDistance(focusPoint, normalRotation * Vector3.back);

        const float highPitch = 75f;
        float distanceThreshold = useHighAngle ? 0.70f : 0.55f;

        if ( normalDistance < distanceThreshold )
        {
            Quaternion highRotation = Quaternion.Euler(highPitch, yaw, 0f);
            float highDistance = GetClearDistance(focusPoint, highRotation * Vector3.back);

            float minimumGain = useHighAngle ? 0.08f : 0.15f;
            useHighAngle = highDistance > normalDistance + minimumGain;
        }
        else
        {
            useHighAngle = false;
        }

        float targetPitch = useHighAngle ? highPitch : pitch;

        displayedPitch = Mathf.SmoothDamp(
            displayedPitch, targetPitch, ref collisionPitchVelocity, collisionPitchSmoothTime);

        if ( Mathf.Abs(displayedPitch - targetPitch) < 0.05f )
        {
            displayedPitch = targetPitch;
            collisionPitchVelocity = 0f;
        }

        Quaternion rotation = Quaternion.Euler(displayedPitch, yaw, 0f);
        Vector3 direction = rotation * Vector3.back;
        float allowedDistance = displayedPitch == pitch
            ? normalDistance
            : GetClearDistance(focusPoint, direction);

        if ( resetFollow || allowedDistance <= currentDistance )
        {
            currentDistance = allowedDistance;
            zoomVelocity = 0f;
        }
        else
        {
            currentDistance = Mathf.Min(
                allowedDistance,
                Mathf.SmoothDamp(currentDistance, allowedDistance, ref zoomVelocity, zoomOutSmoothTime));
        }

        resetFollow = false;
        transform.SetPositionAndRotation(focusPoint + direction * currentDistance, rotation);
    }

    private float GetClearDistance ( Vector3 origin, Vector3 direction )
    {
        int count = Physics.SphereCastNonAlloc(
            origin, collisionRadius, direction, collisionHits, distance,
            collisionLayers, QueryTriggerInteraction.Ignore);

        float clearDistance;

        if ( count == collisionHits.Length )
        {
            RaycastHit[] allHits = Physics.SphereCastAll(
                origin, collisionRadius, direction, distance,
                collisionLayers, QueryTriggerInteraction.Ignore);

            clearDistance = GetClosestDistance(allHits, allHits.Length, distance);
        }
        else
        {
            clearDistance = GetClosestDistance(collisionHits, count, distance);
        }

        // A ray also checks walls close enough to overlap the sphere at its origin.
        count = Physics.RaycastNonAlloc(
            origin, direction, collisionHits, clearDistance,
            collisionLayers, QueryTriggerInteraction.Ignore);

        if ( count == collisionHits.Length )
        {
            RaycastHit[] allHits = Physics.RaycastAll(
                origin, direction, clearDistance,
                collisionLayers, QueryTriggerInteraction.Ignore);

            return GetClosestDistance(allHits, allHits.Length, clearDistance);
        }

        return GetClosestDistance(collisionHits, count, clearDistance);
    }

    private float GetClosestDistance ( RaycastHit[] hits, int count, float limit )
    {
        for ( int i = 0; i < count; i++ )
        {
            RaycastHit hit = hits[i];

            if ( hit.collider == null || hit.distance <= 0f ) continue;

            Transform hitTransform = hit.collider.transform;

            if ( hitTransform == playerRoot || hitTransform.IsChildOf(playerRoot) )
                continue;

            limit = Mathf.Min(limit, Mathf.Max(0f, hit.distance - collisionPadding));
        }

        return limit;
    }

    private void HandleCursor ()
    {
        if ( Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame )
            SetCursorLocked(false);

        if ( Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !cursorLocked )
            SetCursorLocked(true);
    }

    private void SetCursorLocked ( bool locked )
    {
        cursorLocked = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private void OnDisable ()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
