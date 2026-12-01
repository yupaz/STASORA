using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Volume))]
public class TimeFreezeVisuals : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float blendDuration = 0.2f;

    private Volume freezeVolume;
    private float targetWeight;

    private void Awake ()
    {
        freezeVolume = GetComponent<Volume>();
    }

    private void OnEnable ()
    {
        TimeFreezeManager.OnFreezeStateChanged += SetFrozen;

        TimeFreezeManager manager = TimeFreezeManager.Instance;
        SetFrozen(manager != null && manager.IsFrozen);
        freezeVolume.weight = targetWeight;
    }

    private void Update ()
    {
        float step = Time.unscaledDeltaTime / blendDuration;
        freezeVolume.weight = Mathf.MoveTowards(freezeVolume.weight, targetWeight, step);
    }

    private void OnDisable ()
    {
        TimeFreezeManager.OnFreezeStateChanged -= SetFrozen;
        freezeVolume.weight = 0f;
    }

    private void SetFrozen ( bool frozen )
    {
        targetWeight = frozen ? 1f : 0f;
    }
}
