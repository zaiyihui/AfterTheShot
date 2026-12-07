using UnityEngine;
using UnityEngine.UI;

public class FogController : MonoBehaviour
{
    private static readonly Color FogTint = new Color(0.8f, 0.8f, 0.85f);
    [SerializeField, Min(0f)] private float transitionSpeed = 2f;

    private Image fogImage;

    private void Awake()
    {
        fogImage = GetComponent<Image>();
        if (fogImage == null)
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                canvas = FindObjectOfType<Canvas>();
            }

            Transform overlay = canvas != null ? canvas.transform.Find("FogOverlay") : null;
            if (overlay != null)
            {
                fogImage = overlay.GetComponent<Image>();
            }
        }

        if (fogImage == null)
        {
            Debug.LogError("FogController could not find the FogOverlay Image under a Canvas.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        if (DayNightCycle.Instance == null)
        {
            return;
        }

        DayNightPhase phase = DayNightCycle.Instance.CurrentPhase;
        float targetAlpha;
        switch (phase)
        {
            case DayNightPhase.Dawn:
                targetAlpha = 0.3f;
                break;
            case DayNightPhase.Noon:
            case DayNightPhase.Night:
            case DayNightPhase.EternalNight:
                targetAlpha = 0f;
                break;
            case DayNightPhase.Evening:
                targetAlpha = 0.3f;
                break;
            default:
                targetAlpha = 0f;
                break;
        }

        Color fogColor = fogImage.color;
        Color targetColor = phase == DayNightPhase.Dawn || phase == DayNightPhase.Evening
            ? FogTint
            : fogColor;
        fogColor.r = targetColor.r;
        fogColor.g = targetColor.g;
        fogColor.b = targetColor.b;
        fogColor.a = transitionSpeed <= 0f
            ? targetAlpha
            : Mathf.Lerp(fogColor.a, targetAlpha, Time.deltaTime * transitionSpeed);
        fogImage.color = fogColor;
    }
}
