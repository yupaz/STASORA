using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class TimingGateIndicator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FreezeTimingGate timingGate;

    [Header("Colors")]
    [SerializeField] private Color lockedColor = Color.red;
    [SerializeField] private Color openingColor = Color.cyan;
    [SerializeField] private Color unlockedColor = Color.green;

    [Header("Animation")]
    [SerializeField] private float transitionSpeed = 6f;
    [SerializeField] private float emissionIntensity = 2f;
    [SerializeField] private float openingPulseSpeed = 5f;

    private Material indicatorMaterial;
    private Color currentColor;
    private Color currentEmission;

    private void Awake ()
    {
        indicatorMaterial = GetComponent<Renderer>().material;
        indicatorMaterial.EnableKeyword("_EMISSION");

        currentColor = lockedColor;
        currentEmission = lockedColor * emissionIntensity;

        ApplyVisuals();
    }

    private void Update ()
    {
        if ( timingGate == null ) return;

        Color targetColor = lockedColor;
        float targetIntensity = emissionIntensity;

        if ( timingGate.IsOpen )
        {
            targetColor = unlockedColor;
        }
        else if ( timingGate.IsInTarget )
        {
            targetColor = openingColor;
            float pulse = (Mathf.Sin(Time.unscaledTime * openingPulseSpeed) + 1f) * 0.5f;
            targetIntensity = Mathf.Lerp(0.5f, emissionIntensity, pulse);
        }

        float blend = 1f - Mathf.Exp(-transitionSpeed * Time.unscaledDeltaTime);
        currentColor = Color.Lerp(currentColor, targetColor, blend);
        currentEmission = Color.Lerp(currentEmission, targetColor * targetIntensity, blend);

        ApplyVisuals();
    }

    private void ApplyVisuals ()
    {
        if ( indicatorMaterial.HasProperty("_BaseColor") )
            indicatorMaterial.SetColor("_BaseColor", currentColor);

        if ( indicatorMaterial.HasProperty("_EmissionColor") )
            indicatorMaterial.SetColor("_EmissionColor", currentEmission);
    }

    private void OnDestroy ()
    {
        if ( indicatorMaterial != null )
            Destroy(indicatorMaterial);
    }
}
