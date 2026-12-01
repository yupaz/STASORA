using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class TutorialZone : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private TutorialUI tutorialUI;

    [Header("Instructions")]
    [SerializeField] private string title;

    [TextArea(2, 5)]
    [SerializeField] private string description;

    [TextArea(1, 3)]
    [SerializeField] private string controls;

    [Header("Settings")]
    [SerializeField] private bool showOnlyOnce = false;
    [SerializeField] private bool allow2D = true;

    private BoxCollider tutorialArea;

    private bool wasInside;
    private bool hasBeenShown;

    private void Awake ()
    {
        tutorialArea = GetComponent<BoxCollider>();
        tutorialArea.isTrigger = true;
    }

    private void Update ()
    {
        if ( player == null || tutorialUI == null ) return;

        bool isInside = IsPlayerInArea();

        if ( isInside && ! wasInside )
        {
            if ( ! showOnlyOnce || ! hasBeenShown )
            {
                tutorialUI.Show(
                    this,
                    title,
                    description,
                    controls
                );

                hasBeenShown = true;
            }
        }
        else if ( ! isInside && wasInside )
        {
            tutorialUI.Hide(this);
        }

        wasInside = isInside;
    }

    private bool IsPlayerInArea ()
    {
        Vector3 position = player.position;
        Bounds bounds = tutorialArea.bounds;

        bool is2D = DimensionManager.Instance != null
                    && DimensionManager.Instance.Is2D;

        if ( is2D )
        {
            if ( ! allow2D ) return false;

            return position.x >= bounds.min.x
                && position.x <= bounds.max.x
                && position.y >= bounds.min.y
                && position.y <= bounds.max.y;
        }

        return bounds.Contains(position);
    }

    private void OnDisable ()
    {
        if ( tutorialUI != null )
            tutorialUI.Hide(this);

        wasInside = false;
    }
}
