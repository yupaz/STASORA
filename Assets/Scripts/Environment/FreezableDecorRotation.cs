using UnityEngine;

public class FreezeableDecorRotation : MonoBehaviour
{
    [SerializeField] private float degreesPerSecond = 35f;

    private void Update ()
    {
        TimeFreezeManager timeManager = TimeFreezeManager.Instance;

        if ( timeManager != null && timeManager.IsFrozen )
            return;

        transform.Rotate(Vector3.up, degreesPerSecond * Time.deltaTime, Space.World);
    }
}
