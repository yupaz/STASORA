using UnityEngine;

public class FreezeTimingGate : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MovingPlatform movingPlatform;
    [SerializeField] private Transform freezeTarget;
    [SerializeField] private PuzzleDoor targetDoor;

    [Header("Detection")]
    [SerializeField] private float positionTolerance = 0.5f;

    public bool IsOpen { get; private set; }

    public bool IsInTarget =>
        movingPlatform != null && freezeTarget != null &&
        Mathf.Abs(movingPlatform.transform.position.z - freezeTarget.position.z) <= positionTolerance;

    private void Update ()
    {
        if ( targetDoor == null ) return;

        TimeFreezeManager timeManager = TimeFreezeManager.Instance;
        bool isFrozen = timeManager != null && timeManager.IsFrozen;

        IsOpen = isFrozen && IsInTarget;
        targetDoor.SetOpen(IsOpen);
    }
}
