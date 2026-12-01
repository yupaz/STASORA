using UnityEngine;

public class HideIn2D : MonoBehaviour
{
    private Renderer[] renderers;
    private bool[] initialStates;

    private void Awake ()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        initialStates = new bool[renderers.Length];

        for ( int i = 0; i < renderers.Length; i++ )
        {
            initialStates[i] = renderers[i].enabled;
        }
    }

    private void LateUpdate ()
    {
        bool is2D = DimensionManager.Instance != null
                    && DimensionManager.Instance.Is2D;

        for ( int i = 0; i < renderers.Length; i++ )
        {
            renderers[i].enabled = ! is2D && initialStates[i];
        }
    }

    private void OnDisable ()
    {
        if ( renderers == null ) return;

        for ( int i = 0; i < renderers.Length; i++ )
        {
            renderers[i].enabled = initialStates[i];
        }
    }
}
