using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class Checkpoint : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform respawnPoint;
    [SerializeField] private Renderer indicatorRenderer;
    [SerializeField] private ParticleSystem activationEffectPrefab;

    [Header("Colors")]
    [SerializeField] private Color inactiveColor = Color.cyan;
    [SerializeField] private Color activeColor = Color.green;

    [Header("Visual Settings")]
    [SerializeField] private float emissionIntensity = 2f;
    [SerializeField] private float transitionSpeed = 6f;

    private BoxCollider checkpointTrigger;
    private Vector3 originalTriggerCenter;
    private bool isTriggerProjected;
    private Material indicatorMaterial;
    private Color currentColor;
    private bool isActive;

    private void Awake ()
    {
        checkpointTrigger = GetComponent<BoxCollider>();
        checkpointTrigger.isTrigger = true;
        originalTriggerCenter = checkpointTrigger.center;

        if ( indicatorRenderer != null )
        {
            indicatorMaterial = indicatorRenderer.material;
            indicatorMaterial.EnableKeyword("_EMISSION");

            currentColor = inactiveColor;
            ApplyVisuals();
        }
    }

    private void Update ()
    {
        if ( indicatorMaterial == null ) return;

        Color targetColor = isActive ? activeColor : inactiveColor;
        float blend = 1f - Mathf.Exp(-transitionSpeed * Time.unscaledDeltaTime);
        currentColor = Color.Lerp(currentColor, targetColor, blend);

        ApplyVisuals();
    }

    private void FixedUpdate ()
    {
        UpdateTriggerProjection(DimensionManager.Instance);
    }

    private void UpdateTriggerProjection ( DimensionManager dimension )
    {
        bool shouldProject = dimension != null && dimension.Is2D;
        if ( shouldProject == isTriggerProjected ) return;

        if ( shouldProject )
        {
            Vector3 worldCenter = transform.TransformPoint(originalTriggerCenter);
            worldCenter.z = dimension.PlaneZ;
            checkpointTrigger.center = transform.InverseTransformPoint(worldCenter);
        }
        else
        {
            checkpointTrigger.center = originalTriggerCenter;
        }

        isTriggerProjected = shouldProject;
    }

    private void OnDisable ()
    {
        UpdateTriggerProjection(null);
    }

    private void OnTriggerEnter ( Collider other )
    {
        if ( CheckpointManager.Instance == null ) return;
        if ( respawnPoint == null ) return;
        if ( other.GetComponent<PlayerMovement>() == null ) return;

        CheckpointManager.Instance.SetCheckpoint(respawnPoint);

        Checkpoint[] checkpoints = FindObjectsByType<Checkpoint>(FindObjectsSortMode.None);

        foreach ( Checkpoint checkpoint in checkpoints )
            checkpoint.SetActive(checkpoint == this);

        Debug.Log("STASORA: Checkpoint activated!");
    }

    public void SetActive ( bool active )
    {
        bool wasActive = isActive;
        isActive = active;

        if ( !active || wasActive || activationEffectPrefab == null || respawnPoint == null ) return;

        Vector3 effectPosition = respawnPoint.position + Vector3.up * 0.15f;
        DimensionManager dimension = DimensionManager.Instance;

        if ( dimension != null && dimension.Is2D )
            effectPosition.z = dimension.PlaneZ;

        ParticleSystem effect = Instantiate(activationEffectPrefab, effectPosition, Quaternion.identity);
        effect.Play();
    }

    private void ApplyVisuals ()
    {
        if ( indicatorMaterial.HasProperty("_BaseColor") )
            indicatorMaterial.SetColor("_BaseColor", currentColor);

        if ( indicatorMaterial.HasProperty("_EmissionColor") )
            indicatorMaterial.SetColor("_EmissionColor", currentColor * emissionIntensity);
    }

    private void OnDestroy ()
    {
        if ( indicatorMaterial != null )
            Destroy(indicatorMaterial);
    }
}
