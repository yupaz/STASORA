using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(DimensionManager))]
[DefaultExecutionOrder(110)]
public class DepthCameraPreview : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Material markerMaterial;

    [Header("Timing")]
    [SerializeField, Min(0.01f)] private float tiltDuration = 0.24f;
    [SerializeField, Min(0.01f)] private float holdDuration = 0.65f;
    [SerializeField, Min(0.01f)] private float returnDuration = 0.30f;

    [Header("Framing")]
    [SerializeField, Min(0f)] private float framingMargin = 1.4f;

    [Header("Teleport Beam")]
    [SerializeField, Min(0.1f)] private float beamHeight = 2.6f;
    [SerializeField] private Color beamColor = new Color(0.65f, 0.30f, 1f);

    private static readonly Quaternion PreviewRotation = Quaternion.Euler(50f, -25f, 0f);

    private DimensionManager dimension;
    private Transform markerRoot;
    private LineRenderer groundRing;
    private LineRenderer beamHalo;
    private LineRenderer beamCore;

    private Vector3 previewFocus;
    private float halfDepthSpan;
    private float markedDepth;
    private float holdRemaining;
    private float blend;

    private void Awake ()
    {
        dimension = GetComponent<DimensionManager>();

        if ( markerMaterial != null )
            CreateMarker();
    }

    private void OnEnable ()
    {
        dimension.DepthSelectionChanged += BeginPreview;
    }

    private void OnDisable ()
    {
        dimension.DepthSelectionChanged -= BeginPreview;
        ResetPreview();
    }

    private void BeginPreview (
        Projected2DCollider selected,
        IReadOnlyList<Projected2DCollider> supports,
        float playerX )
    {
        if ( mainCamera == null || selected == null || supports.Count < 2 )
            return;

        float nearZ = supports[0].OriginalZ;
        float farZ = supports[supports.Count - 1].OriginalZ;

        BoxCollider box = selected.GetComponent<BoxCollider>();
        Vector3 localTop = box.center + Vector3.up * (box.size.y * 0.5f);
        float surfaceY = box.transform.TransformPoint(localTop).y;

        markedDepth = selected.OriginalZ;
        halfDepthSpan = (farZ - nearZ) * 0.5f;
        previewFocus = new Vector3(
            playerX,
            surfaceY + beamHeight * 0.45f,
            (nearZ + farZ) * 0.5f
        );

        holdRemaining = holdDuration;

        if ( markerRoot != null )
        {
            markerRoot.SetPositionAndRotation(
                new Vector3(playerX, surfaceY + 0.06f, markedDepth),
                Quaternion.identity
            );
        }
    }

    private void LateUpdate ()
    {
        if ( mainCamera == null || !dimension.Is2D || DimensionTransition.InputLocked )
        {
            ResetPreview();
            return;
        }

        if ( dimension.AvailableDepthCount == 0 ||
             Mathf.Abs(dimension.SelectedDepth - markedDepth) > 0.01f )
        {
            holdRemaining = 0f;
        }

        float deltaTime = Time.unscaledDeltaTime;
        bool showing = holdRemaining > 0f;
        float duration = showing ? tiltDuration : returnDuration;

        blend = Mathf.MoveTowards(
            blend, showing ? 1f : 0f, deltaTime / duration);

        if ( showing && blend >= 1f )
            holdRemaining = Mathf.Max(0f, holdRemaining - deltaTime);

        float amount = Mathf.SmoothStep(0f, 1f, blend);

        UpdateMarker(amount);

        if ( blend <= 0f ) return;

        Transform cameraTransform = mainCamera.transform;
        Quaternion normalRotation = cameraTransform.rotation;
        Vector3 normalPosition = cameraTransform.position;

        float normalDistance = Mathf.Max(0.1f, dimension.PlaneZ - normalPosition.z);
        Vector3 normalFocus =
            normalPosition + normalRotation * Vector3.forward * normalDistance;

        Quaternion rotation = Quaternion.Slerp(normalRotation, PreviewRotation, amount);
        Vector3 focus = Vector3.Lerp(normalFocus, previewFocus, amount);
        float previewDistance = Mathf.Max(normalDistance, halfDepthSpan + 2f);
        float distance = Mathf.Lerp(normalDistance, previewDistance, amount);

        Quaternion worldToPreview = Quaternion.Inverse(PreviewRotation);
        Vector3 depthInCameraSpace = worldToPreview * (Vector3.forward * halfDepthSpan);
        Vector3 beamInCameraSpace = worldToPreview * (Vector3.up * beamHeight);

        float aspect = Mathf.Max(0.1f, mainCamera.aspect);
        float requiredHeight =
            Mathf.Abs(depthInCameraSpace.y) + Mathf.Abs(beamInCameraSpace.y) * 0.55f;
        float requiredWidth = (Mathf.Abs(depthInCameraSpace.x) + 0.75f) / aspect;
        float requiredSize = Mathf.Max(requiredHeight, requiredWidth) + framingMargin;

        float normalSize = mainCamera.orthographicSize;
        float previewSize = Mathf.Max(normalSize, requiredSize);

        mainCamera.orthographicSize = Mathf.Lerp(normalSize, previewSize, amount);
        cameraTransform.SetPositionAndRotation(
            focus - rotation * Vector3.forward * distance, rotation);
    }

    private void CreateMarker ()
    {
        markerRoot = new GameObject("Depth Preview Beam").transform;
        markerRoot.SetParent(transform, false);

        groundRing = CreateLine("Ground Ring", 48, 0.11f);
        groundRing.loop = true;

        for ( int index = 0; index < groundRing.positionCount; index++ )
        {
            float angle = 2f * Mathf.PI * index / groundRing.positionCount;
            groundRing.SetPosition(index, new Vector3(
                Mathf.Cos(angle) * 0.65f,
                0f,
                Mathf.Sin(angle) * 0.65f
            ));
        }

        beamHalo = CreateBeam("Beam Halo", 0.65f);
        beamCore = CreateBeam("Beam Core", 0.16f);

        markerRoot.gameObject.SetActive(false);
    }

    private LineRenderer CreateBeam ( string objectName, float width )
    {
        LineRenderer line = CreateLine(objectName, 4, width);

        line.SetPosition(0, Vector3.up * 0.03f);
        line.SetPosition(1, Vector3.up * (beamHeight * 0.15f));
        line.SetPosition(2, Vector3.up * (beamHeight * 0.75f));
        line.SetPosition(3, Vector3.up * beamHeight);

        line.widthCurve = new AnimationCurve(
            new Keyframe(0f, 0.35f),
            new Keyframe(0.15f, 1f),
            new Keyframe(0.75f, 0.65f),
            new Keyframe(1f, 0f)
        );

        return line;
    }

    private LineRenderer CreateLine ( string objectName, int pointCount, float width )
    {
        GameObject lineObject = new GameObject(objectName);
        lineObject.transform.SetParent(markerRoot, false);

        LineRenderer line = lineObject.AddComponent<LineRenderer>();
        line.sharedMaterial = markerMaterial;
        line.useWorldSpace = false;
        line.positionCount = pointCount;
        line.widthMultiplier = width;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;

        return line;
    }

    private void UpdateMarker ( float amount )
    {
        if ( markerRoot == null ) return;

        bool visible = amount > 0.01f;

        if ( markerRoot.gameObject.activeSelf != visible )
            markerRoot.gameObject.SetActive(visible);

        if ( !visible ) return;

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f);
        float opacity = amount * Mathf.Lerp(0.82f, 1f, pulse);
        float ringScale = Mathf.Lerp(0.95f, 1.12f, pulse);

        groundRing.transform.localScale = new Vector3(ringScale, 1f, ringScale);

        Color coreColor = Color.Lerp(beamColor, Color.white, 0.65f);

        SetLineColor(groundRing, beamColor, opacity, opacity);
        SetLineColor(beamHalo, beamColor, opacity * 0.5f, 0f);
        SetLineColor(beamCore, coreColor, opacity, 0f);
    }

    private static void SetLineColor (
        LineRenderer line, Color color, float startAlpha, float endAlpha )
    {
        color.a = startAlpha;
        line.startColor = color;

        color.a = endAlpha;
        line.endColor = color;
    }

    private void ResetPreview ()
    {
        blend = 0f;
        holdRemaining = 0f;

        if ( markerRoot != null )
            markerRoot.gameObject.SetActive(false);
    }
}
