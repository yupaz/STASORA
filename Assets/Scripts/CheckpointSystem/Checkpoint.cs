using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class Checkpoint : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform respawnPoint;
    [SerializeField] private Renderer indicatorRenderer;
    [SerializeField] private ParticleSystem activationEffectPrefab;

    [Header("Checkpoint Model")]
    [SerializeField] private Transform checkpointVisual;
    [SerializeField] private Material indicatorSourceMaterial;

    [Header("Colors")]
    [SerializeField] private Color inactiveColor = Color.cyan;
    [SerializeField] private Color activeColor = Color.green;

    [Header("Visual Settings")]
    [SerializeField] private float emissionIntensity = 2f;
    [SerializeField] private float transitionSpeed = 6f;

    private readonly List<Renderer> indicatorRenderers = new List<Renderer>();

    private BoxCollider checkpointTrigger;
    private Vector3 originalTriggerCenter;
    private Material originalIndicatorMaterial;
    private Material runtimeIndicatorMaterial;
    private Color currentColor;
    private bool isTriggerProjected;
    private bool isActive;

    private void Awake ()
    {
        checkpointTrigger = GetComponent<BoxCollider>();
        checkpointTrigger.isTrigger = true;
        originalTriggerCenter = checkpointTrigger.center;

        currentColor = inactiveColor;
        BindIndicator();
        ApplyVisuals();
    }

    private void BindIndicator ()
    {
        if ( checkpointVisual != null && indicatorSourceMaterial != null )
        {
            foreach ( Renderer visualRenderer in checkpointVisual.GetComponentsInChildren<Renderer>(true) )
                BindRenderer(visualRenderer, indicatorSourceMaterial, false);

            if ( runtimeIndicatorMaterial == null )
            {
                Debug.LogWarning(
                    $"{name} : aucun mesh de {checkpointVisual.name} n’utilise {indicatorSourceMaterial.name}.",
                    this
                );
            }

            return;
        }

        if ( indicatorRenderer != null && indicatorRenderer.sharedMaterial != null )
            BindRenderer(indicatorRenderer, indicatorRenderer.sharedMaterial, true);
    }

    private void BindRenderer ( Renderer visualRenderer, Material source, bool firstSlotOnly )
    {
        Material[] materials = visualRenderer.sharedMaterials;
        int slotCount = firstSlotOnly ? Mathf.Min(1, materials.Length) : materials.Length;
        bool changed = false;

        for ( int index = 0; index < slotCount; index++ )
        {
            if ( materials[index] != source ) continue;

            if ( runtimeIndicatorMaterial == null )
            {
                originalIndicatorMaterial = source;

                runtimeIndicatorMaterial = new Material(source)
                {
                    name = source.name + " (Checkpoint)"
                };

                if ( runtimeIndicatorMaterial.HasProperty("_EmissionColor") )
                    runtimeIndicatorMaterial.EnableKeyword("_EMISSION");
            }

            materials[index] = runtimeIndicatorMaterial;
            changed = true;
        }

        if ( !changed ) return;

        visualRenderer.sharedMaterials = materials;
        indicatorRenderers.Add(visualRenderer);
    }

    private void Update ()
    {
        if ( runtimeIndicatorMaterial == null ) return;

        Color targetColor = isActive ? activeColor : inactiveColor;
        float blend = 1f - Mathf.Exp(-transitionSpeed * Time.unscaledDeltaTime);
        currentColor = Color.Lerp(currentColor, targetColor, blend);

        ApplyVisuals();
    }

    private void ApplyVisuals ()
    {
        if ( runtimeIndicatorMaterial == null ) return;

        if ( runtimeIndicatorMaterial.HasProperty("_BaseColor") )
            runtimeIndicatorMaterial.SetColor("_BaseColor", currentColor);
        else if ( runtimeIndicatorMaterial.HasProperty("_Color") )
            runtimeIndicatorMaterial.SetColor("_Color", currentColor);

        if ( runtimeIndicatorMaterial.HasProperty("_EmissionColor") )
            runtimeIndicatorMaterial.SetColor("_EmissionColor", currentColor * emissionIntensity);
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

        Debug.Log($"STASORA: {name} activated!", this);
    }

    public void SetActive ( bool active )
    {
        bool wasActive = isActive;
        isActive = active;

        if ( !active || wasActive || activationEffectPrefab == null || respawnPoint == null )
            return;

        Vector3 effectPosition = respawnPoint.position + Vector3.up * 0.15f;
        DimensionManager dimension = DimensionManager.Instance;

        if ( dimension != null && dimension.Is2D )
            effectPosition.z = dimension.PlaneZ;

        ParticleSystem effect = Instantiate(
            activationEffectPrefab, effectPosition, Quaternion.identity);
        effect.Play();
    }

    private void OnDestroy ()
    {
        if ( runtimeIndicatorMaterial == null ) return;

        foreach ( Renderer visualRenderer in indicatorRenderers )
        {
            if ( visualRenderer == null ) continue;

            Material[] materials = visualRenderer.sharedMaterials;
            bool changed = false;

            for ( int index = 0; index < materials.Length; index++ )
            {
                if ( materials[index] != runtimeIndicatorMaterial ) continue;

                materials[index] = originalIndicatorMaterial;
                changed = true;
            }

            if ( changed )
                visualRenderer.sharedMaterials = materials;
        }

        Destroy(runtimeIndicatorMaterial);
    }
}
