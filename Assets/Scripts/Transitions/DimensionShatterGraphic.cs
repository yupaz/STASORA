using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform), typeof(CanvasRenderer))]
public class DimensionShatterGraphic : MonoBehaviour
{
    private static readonly Vector2 Impact = new Vector2(0.52f, 0.46f);

    private readonly List<Vector2> vertices = new List<Vector2>(180);
    private readonly VertexHelper shardGeometry = new VertexHelper();
    private readonly VertexHelper lineGeometry = new VertexHelper();

    private RectTransform rectTransform;
    private CanvasRenderer shardRenderer;
    private CanvasRenderer lineRenderer;
    private Mesh shardMesh;
    private Mesh lineMesh;
    private bool hasSnapshot;
    private bool flipVertically;

    private void Awake ()
    {
        rectTransform = GetComponent<RectTransform>();
        shardRenderer = GetComponent<CanvasRenderer>();

        GameObject lines = new GameObject(
            "CrackLines", typeof(RectTransform), typeof(CanvasRenderer));
        lines.layer = gameObject.layer;
        lines.transform.SetParent(transform, false);

        lineRenderer = lines.GetComponent<CanvasRenderer>();

        shardMesh = new Mesh { name = "Dimension Shards" };
        lineMesh = new Mesh { name = "Dimension Crack Lines" };
        shardMesh.MarkDynamic();
        lineMesh.MarkDynamic();

        BuildFragments();
    }

    public void Show ( Texture texture, bool flip )
    {
        hasSnapshot = texture != null;
        flipVertically = flip;

        Material material = Graphic.defaultGraphicMaterial;

        if ( hasSnapshot )
        {
            shardRenderer.SetMaterial(material, texture);
            shardRenderer.cull = false;
        }
        else
        {
            shardRenderer.Clear();
        }

        lineRenderer.SetMaterial(material, Texture2D.whiteTexture);
        lineRenderer.cull = false;

        Canvas.ForceUpdateCanvases();
        SetProgress(0f, 0f);
    }

    public void SetProgress ( float crackProgress, float scatterProgress )
    {
        shardGeometry.Clear();
        lineGeometry.Clear();

        Rect rect = rectTransform.rect;

        for ( int i = 0; i < vertices.Count; i += 3 )
        {
            Vector2 a = vertices[i];
            Vector2 b = vertices[i + 1];
            Vector2 c = vertices[i + 2];
            Vector2 center = (a + b + c) / 3f;

            float delay = Mathf.Clamp01(Vector2.Distance(center, Impact) / 0.72f);
            float crack = Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(delay * 0.55f, delay * 0.55f + 0.45f, crackProgress));

            float flight = Mathf.InverseLerp(delay * 0.18f, 1f, scatterProgress);
            float travel = 1f - (1f - flight) * (1f - flight);
            float opacity = 1f - Mathf.SmoothStep(
                0f, 1f, Mathf.InverseLerp(0.2f, 1f, flight));

            int fragmentIndex = i / 3;
            float variation = (fragmentIndex % 7) / 6f;
            float spin = Mathf.Lerp(18f, 65f, variation);

            if ( fragmentIndex % 2 != 0 )
                spin = -spin;

            Vector2 drift = (center - Impact).normalized
                * Mathf.Lerp(0.45f, 0.8f, variation) * travel;
            drift.y -= 0.24f * flight * flight;

            Vector2 centerPosition = ToLocal(center, rect);
            Vector2 destination = centerPosition + Vector2.Scale(drift, rect.size);
            float angle = spin * travel * Mathf.Deg2Rad;
            float scale = 1f - 0.045f * crack;
            float sine = Mathf.Sin(angle) * scale;
            float cosine = Mathf.Cos(angle) * scale;

            Vector2 p0 = PlaceVertex(ToLocal(a, rect) - centerPosition, destination, sine, cosine);
            Vector2 p1 = PlaceVertex(ToLocal(b, rect) - centerPosition, destination, sine, cosine);
            Vector2 p2 = PlaceVertex(ToLocal(c, rect) - centerPosition, destination, sine, cosine);

            if ( hasSnapshot )
            {
                Color32 tint = new Color(1f, 1f, 1f, opacity);
                int first = shardGeometry.currentVertCount;

                shardGeometry.AddVert(p0, tint, GetTextureUV(a));
                shardGeometry.AddVert(p1, tint, GetTextureUV(b));
                shardGeometry.AddVert(p2, tint, GetTextureUV(c));
                shardGeometry.AddTriangle(first, first + 2, first + 1);
            }

            if ( crack > 0f && opacity > 0f )
            {
                Color32 glow = new Color(0.72f, 0.88f, 1f, crack * opacity);
                AddLine(p0, p1, glow);
                AddLine(p1, p2, glow);
                AddLine(p2, p0, glow);
            }
        }

        if ( hasSnapshot )
        {
            shardGeometry.FillMesh(shardMesh);
            shardRenderer.SetMesh(shardMesh);
        }

        lineGeometry.FillMesh(lineMesh);
        lineRenderer.SetMesh(lineMesh);
    }

    public void Hide ()
    {
        shardRenderer.Clear();
        lineRenderer.Clear();
        hasSnapshot = false;
    }

    private Vector2 GetTextureUV ( Vector2 uv )
    {
        return flipVertically ? new Vector2(uv.x, 1f - uv.y) : uv;
    }

    private static Vector2 ToLocal ( Vector2 uv, Rect rect )
    {
        return rect.min + Vector2.Scale(uv, rect.size);
    }

    private static Vector2 PlaceVertex ( Vector2 point, Vector2 center, float sine, float cosine )
    {
        return center + new Vector2(
            point.x * cosine - point.y * sine,
            point.x * sine + point.y * cosine);
    }

    private void AddLine ( Vector2 from, Vector2 to, Color32 color )
    {
        Vector2 direction = (to - from).normalized;
        Vector2 normal = new Vector2(-direction.y, direction.x) * 0.9f;
        Vector2 uv = new Vector2(0.5f, 0.5f);
        int first = lineGeometry.currentVertCount;

        lineGeometry.AddVert(from + normal, color, uv);
        lineGeometry.AddVert(from - normal, color, uv);
        lineGeometry.AddVert(to - normal, color, uv);
        lineGeometry.AddVert(to + normal, color, uv);

        lineGeometry.AddTriangle(first, first + 2, first + 1);
        lineGeometry.AddTriangle(first, first + 3, first + 2);
    }

    private void BuildFragments ()
    {
        Vector2[] corners = { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
        Vector2[] border = new Vector2[12];
        Vector2[] inner = new Vector2[12];
        Vector2[] middle = new Vector2[12];
        System.Random random = new System.Random(47);

        for ( int side = 0; side < corners.Length; side++ )
        {
            Vector2 from = corners[side];
            Vector2 to = corners[(side + 1) % corners.Length];

            border[side * 3] = from;
            border[side * 3 + 1] = Vector2.Lerp(from, to, 0.31f);
            border[side * 3 + 2] = Vector2.Lerp(from, to, 0.68f);
        }

        for ( int i = 0; i < border.Length; i++ )
        {
            inner[i] = Vector2.Lerp(Impact, border[i], 0.22f + (float)random.NextDouble() * 0.14f);
            middle[i] = Vector2.Lerp(Impact, border[i], 0.56f + (float)random.NextDouble() * 0.22f);
        }

        for ( int i = 0; i < border.Length; i++ )
        {
            int next = (i + 1) % border.Length;

            AddFragment(Impact, inner[i], inner[next]);
            AddFragment(inner[i], middle[i], middle[next]);
            AddFragment(inner[i], middle[next], inner[next]);
            AddFragment(middle[i], border[i], border[next]);
            AddFragment(middle[i], border[next], middle[next]);
        }
    }

    private void AddFragment ( Vector2 a, Vector2 b, Vector2 c )
    {
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
    }

    private void OnDestroy ()
    {
        shardGeometry.Dispose();
        lineGeometry.Dispose();
        Destroy(shardMesh);
        Destroy(lineMesh);
    }
}
