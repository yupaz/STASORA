using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public class DimensionTransition : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CanvasGroup fadeOverlay;
    [SerializeField] private Camera transitionCamera;

    [Header("3D to 2D")]
    [SerializeField, Min(0f)] private float crackDuration = 0.35f;
    [SerializeField, Min(0f)] private float scatterDuration = 0.55f;

    [Header("2D to 3D")]
    [SerializeField, Min(0f)] private float reassemblyDuration = 0.45f;
    [SerializeField, Min(0f)] private float sealDuration = 0.16f;

    [Header("Capture")]
    [SerializeField] private bool flipSnapshotVertically;

    [Header("Fallback Fade")]
    [SerializeField, Min(0f)] private float fadeOutDuration = 0.16f;
    [SerializeField, Min(0f)] private float fadeInDuration = 0.24f;

    private DimensionShatterGraphic shatter;
    private RawImage returnBackdrop;
    private Texture2D sourceSnapshot;
    private Texture2D destinationSnapshot;
    private bool isTransitioning;

    public bool IsTransitioning => isTransitioning;
    public static bool InputLocked { get; private set; }

    private void Awake ()
    {
        if ( fadeOverlay == null ) return;

        fadeOverlay.interactable = false;
        ResetOverlay();

        Transform canvas = fadeOverlay.transform.parent;

        if ( canvas == null ) return;

        GameObject backdrop = CreateScreenLayer("DimensionReturnBackdrop", canvas);
        returnBackdrop = backdrop.AddComponent<RawImage>();
        returnBackdrop.raycastTarget = false;
        returnBackdrop.enabled = false;

        GameObject overlay = CreateScreenLayer("DimensionShatterOverlay", canvas);
        shatter = overlay.AddComponent<DimensionShatterGraphic>();
    }

    private GameObject CreateScreenLayer ( string objectName, Transform parent )
    {
        GameObject layer = new GameObject(objectName, typeof(RectTransform));
        layer.layer = fadeOverlay.gameObject.layer;

        RectTransform rect = (RectTransform)layer.transform;
        rect.SetParent(parent, false);
        rect.SetAsLastSibling();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        return layer;
    }

    public void PlayTransition ( Action onMidpoint )
    {
        if ( isTransitioning ) return;

        if ( fadeOverlay == null )
        {
            onMidpoint?.Invoke();
            return;
        }

        DimensionManager dimension = DimensionManager.Instance;
        bool returningTo3D = dimension != null && dimension.Is2D;

        isTransitioning = true;
        InputLocked = true;
        fadeOverlay.blocksRaycasts = true;

        StartCoroutine(TransitionRoutine(onMidpoint, returningTo3D));
    }

    private IEnumerator TransitionRoutine ( Action onMidpoint, bool returningTo3D )
    {
        try
        {
            if ( shatter == null || Application.isBatchMode )
            {
                yield return Animate(fadeOutDuration, progress => fadeOverlay.alpha = progress);
                onMidpoint?.Invoke();
                yield return Animate(fadeInDuration, progress => fadeOverlay.alpha = 1f - progress);
                yield break;
            }

            fadeOverlay.alpha = 0f;
            yield return new WaitForEndOfFrame();

            bool sourceCaptured = TryReadFrame(
                null, Screen.width, Screen.height, ref sourceSnapshot);

            Texture2D source = sourceCaptured ? sourceSnapshot : null;

            if ( returningTo3D )
                yield return Reassemble(onMidpoint, source);
            else
                yield return BreakApart(onMidpoint, source);
        }
        finally
        {
            FinishTransition();
        }
    }

    private IEnumerator BreakApart ( Action onMidpoint, Texture2D source )
    {
        shatter.Show(source, flipSnapshotVertically);

        yield return Animate(crackDuration, progress => shatter.SetProgress(progress, 0f));

        onMidpoint?.Invoke();

        yield return Animate(scatterDuration, progress => shatter.SetProgress(1f, progress));
    }

    private IEnumerator Reassemble ( Action onMidpoint, Texture2D source )
    {
        if ( source != null )
        {
            returnBackdrop.texture = source;
            returnBackdrop.color = Color.white;
            returnBackdrop.uvRect = flipSnapshotVertically
                ? new Rect(0f, 1f, 1f, -1f)
                : new Rect(0f, 0f, 1f, 1f);
            returnBackdrop.enabled = true;
        }

        onMidpoint?.Invoke();

        // Let the 3D camera follow the player before capturing its new view.
        yield return null;
        yield return new WaitForEndOfFrame();

        bool destinationCaptured = TryCapture3DView();

        shatter.Show(destinationCaptured ? destinationSnapshot : null, false);
        shatter.SetProgress(1f, 1f);

        yield return Animate(reassemblyDuration, progress =>
        {
            shatter.SetProgress(1f, 1f - progress);

            if ( !destinationCaptured )
                returnBackdrop.color = new Color(1f, 1f, 1f, 1f - progress);
        });

        yield return Animate(sealDuration, progress => shatter.SetProgress(1f - progress, 0f));
    }

    private bool TryCapture3DView ()
    {
        Camera cameraToCapture = transitionCamera != null ? transitionCamera : Camera.main;

        int width = Screen.width;
        int height = Screen.height;

        if ( cameraToCapture == null || width <= 0 || height <= 0 )
            return false;

        UniversalRenderPipeline.SingleCameraRequest request =
            new UniversalRenderPipeline.SingleCameraRequest();

        if ( !RenderPipeline.SupportsRenderRequest(cameraToCapture, request) )
        {
            Debug.LogWarning("STASORA: la vue 3D ne peut pas être capturée par cette caméra.", this);
            return false;
        }

        RenderTexture target = RenderTexture.GetTemporary(
            width, height, 24, RenderTextureFormat.ARGB32);

        try
        {
            request.destination = target;
            RenderPipeline.SubmitRenderRequest(cameraToCapture, request);

            return TryReadFrame(target, width, height, ref destinationSnapshot);
        }
        catch ( UnityException exception )
        {
            Debug.LogWarning("STASORA: capture de la vue 3D impossible. " + exception.Message, this);
            return false;
        }
        finally
        {
            RenderTexture.ReleaseTemporary(target);
        }
    }

    private bool TryReadFrame ( RenderTexture target, int width, int height, ref Texture2D texture )
    {
        if ( width <= 0 || height <= 0 ) return false;

        if ( texture == null || texture.width != width || texture.height != height )
        {
            if ( texture != null )
                Destroy(texture);

            texture = new Texture2D(width, height, TextureFormat.RGB24, false)
            {
                name = "Dimension Transition Snapshot",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        RenderTexture previousTarget = RenderTexture.active;

        try
        {
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
            texture.Apply(false, false);
            return true;
        }
        catch ( UnityException exception )
        {
            Debug.LogWarning("STASORA: La capture de transition a échoué. " + exception.Message, this);
            return false;
        }
        finally
        {
            RenderTexture.active = previousTarget;
        }
    }

    private IEnumerator Animate ( float duration, Action<float> apply )
    {
        if ( duration <= 0f )
        {
            apply(1f);
            yield break;
        }

        float elapsed = 0f;
        apply(0f);

        while ( elapsed < duration )
        {
            yield return null;
            elapsed += Time.unscaledDeltaTime;
            apply(Mathf.Clamp01(elapsed / duration));
        }
    }

    private void FinishTransition ()
    {
        if ( shatter != null )
            shatter.Hide();

        if ( returnBackdrop != null )
        {
            returnBackdrop.enabled = false;
            returnBackdrop.texture = null;
        }

        ResetOverlay();
        isTransitioning = false;
        InputLocked = false;
    }

    private void ResetOverlay ()
    {
        if ( fadeOverlay == null ) return;

        fadeOverlay.alpha = 0f;
        fadeOverlay.blocksRaycasts = false;
    }

    private void OnDisable ()
    {
        StopAllCoroutines();

        if ( isTransitioning )
            FinishTransition();
    }

    private void OnDestroy ()
    {
        if ( shatter != null )
            Destroy(shatter.gameObject);

        if ( returnBackdrop != null )
            Destroy(returnBackdrop.gameObject);

        if ( sourceSnapshot != null )
            Destroy(sourceSnapshot);

        if ( destinationSnapshot != null )
            Destroy(destinationSnapshot);
    }
}
