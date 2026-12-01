using UnityEngine;

public class PuzzleDoor : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private Vector3 openOffset = new Vector3(0f, 4f, 0f);
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private bool waitForActiveTimeToOpen;

    [Header("Visual Effects")]
    [SerializeField] private ParticleSystem openingEffectPrefab;

    private Vector3 closedPosition;
    private Vector3 openPosition;
    private bool openRequested;
    private bool wasOpeningOrOpen;

    private void Start ()
    {
        closedPosition = transform.position;
        openPosition = closedPosition + openOffset;
    }

    private void Update ()
    {
        TimeFreezeManager timeManager = TimeFreezeManager.Instance;

        if ( openRequested && waitForActiveTimeToOpen &&
             timeManager != null && timeManager.IsFrozen )
        {
            return;
        }

        if ( openRequested && !wasOpeningOrOpen && openingEffectPrefab != null )
        {
            Vector3 effectPosition = closedPosition + Vector3.up * 0.2f;
            Quaternion effectRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem effect = Instantiate(openingEffectPrefab, effectPosition, effectRotation);
            effect.Play();
        }

        wasOpeningOrOpen = openRequested;

        Vector3 targetPosition = openRequested ? openPosition : closedPosition;
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
    }

    public void SetOpen ( bool open )
    {
        openRequested = open;
    }
}
