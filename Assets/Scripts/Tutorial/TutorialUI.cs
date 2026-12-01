using UnityEngine;
using TMPro;

public class TutorialUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CanvasGroup instructionPanel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text controlsText;

    [Header("Transition Settings")]
    [SerializeField] private float fadeSpeed = 5f;

    private TutorialZone currentZone;
    private float targetAlpha;

    private void Awake ()
    {
        instructionPanel.alpha = 0f;
        instructionPanel.interactable = false;
        instructionPanel.blocksRaycasts = false;

        targetAlpha = 0f;
    }

    private void Update ()
    {
        instructionPanel.alpha = Mathf.MoveTowards(
            instructionPanel.alpha,
            targetAlpha,
            fadeSpeed * Time.unscaledDeltaTime
        );
    }

    // Display instructions associated with a tutorial zone.
    public void Show (
        TutorialZone zone,
        string title,
        string description,
        string controls
    )
    {
        currentZone = zone;

        titleText.text = title;
        descriptionText.text = description;
        controlsText.text = controls;

        targetAlpha = 1f;
    }

    // Hide instructions only if the corresponding zone is active.
    public void Hide ( TutorialZone zone )
    {
        if ( currentZone != zone ) return;

        currentZone = null;
        targetAlpha = 0f;
    }
}
