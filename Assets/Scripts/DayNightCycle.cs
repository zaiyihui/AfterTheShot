using UnityEngine;
using UnityEngine.Rendering.Universal;

public enum DayNightPhase
{
    Dawn,
    Noon,
    Evening,
    Night,
    EternalNight
}

[RequireComponent(typeof(Light2D))]
public class DayNightCycle : MonoBehaviour
{
    private const float DefaultTotalDuration = 900f;
    private const float DawnEndAtDefaultDuration = 180f;
    private const float NoonEndAtDefaultDuration = 360f;
    private const float EveningEndAtDefaultDuration = 540f;
    private const float NightEndAtDefaultDuration = 675f;

    private static readonly Color DawnColor = new Color(0.55f, 0.7f, 1f);
    private static readonly Color NoonColor = Color.white;
    private static readonly Color EveningColor = new Color(1f, 0.35f, 0.15f);
    private static readonly Color NightColor = new Color(0.08f, 0.12f, 0.35f);
    private static readonly Color EternalNightColor = new Color(0.25f, 0.04f, 0.06f);

    public static DayNightCycle Instance { get; private set; }

    public DayNightPhase CurrentPhase
    {
        get
        {
            float currentElapsedTime = GetCurrentElapsedTime();
            float duration = GameManager.RunDurationSeconds;
            if (currentElapsedTime < duration * DawnEndAtDefaultDuration / DefaultTotalDuration)
            {
                return DayNightPhase.Dawn;
            }

            if (currentElapsedTime < duration * NoonEndAtDefaultDuration / DefaultTotalDuration)
            {
                return DayNightPhase.Noon;
            }

            if (currentElapsedTime < duration * EveningEndAtDefaultDuration / DefaultTotalDuration)
            {
                return DayNightPhase.Evening;
            }

            if (currentElapsedTime < duration * NightEndAtDefaultDuration / DefaultTotalDuration)
            {
                return DayNightPhase.Night;
            }

            return DayNightPhase.EternalNight;
        }
    }

    public bool IsNight => CurrentPhase == DayNightPhase.Night || CurrentPhase == DayNightPhase.EternalNight;
    public string CurrentGameTime
    {
        get
        {
            int elapsedGameMinutes = Mathf.FloorToInt(
                GetCurrentElapsedTime() * 1200f / GameManager.RunDurationSeconds);
            int minutesOfDay = (360 + elapsedGameMinutes) % (24 * 60);
            return $"{minutesOfDay / 60:00}:{minutesOfDay % 60:00}";
        }
    }

    public string CurrentPhaseDisplayName
    {
        get
        {
            switch (CurrentPhase)
            {
                case DayNightPhase.Dawn:
                    return "黎明";
                case DayNightPhase.Noon:
                    return "正午";
                case DayNightPhase.Evening:
                    return "黄昏";
                case DayNightPhase.Night:
                    return "入夜";
                default:
                    return "血月";
            }
        }
    }

    private Light2D globalLight;
    private float elapsedTime;
    private int lastLoggedSecond;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        globalLight = GetComponent<Light2D>();
        if (globalLight == null)
        {
            Debug.LogError("DayNightCycle requires a Light2D component.", this);
            enabled = false;
            return;
        }

        UpdateLighting();
    }

    private void Update()
    {
        elapsedTime = GameManager.Instance != null
            ? GameManager.Instance.ElapsedTime
            : Mathf.Min(elapsedTime + Time.deltaTime, GameManager.RunDurationSeconds);
        UpdateLighting();
        LogProgressOncePerSecond();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private float GetTotalDuration()
    {
        return GameManager.RunDurationSeconds;
    }

    private float GetCurrentElapsedTime()
    {
        return GameManager.Instance != null ? GameManager.Instance.ElapsedTime : elapsedTime;
    }

    private void UpdateLighting()
    {
        float duration = GetTotalDuration();
        float noonEnd = duration * NoonEndAtDefaultDuration / DefaultTotalDuration;
        float eveningEnd = duration * EveningEndAtDefaultDuration / DefaultTotalDuration;

        switch (CurrentPhase)
        {
            case DayNightPhase.Dawn:
                globalLight.intensity = 0.7f;
                globalLight.color = DawnColor;
                break;
            case DayNightPhase.Noon:
                globalLight.intensity = 1f;
                globalLight.color = NoonColor;
                break;
            case DayNightPhase.Evening:
                float eveningProgress = Mathf.InverseLerp(noonEnd, eveningEnd, elapsedTime);
                globalLight.intensity = Mathf.Lerp(0.8f, 0.4f, eveningProgress);
                globalLight.color = Color.Lerp(NoonColor, EveningColor, eveningProgress);
                break;
            case DayNightPhase.Night:
                globalLight.intensity = 0.2f;
                globalLight.color = NightColor;
                break;
            case DayNightPhase.EternalNight:
                globalLight.intensity = 0.05f;
                globalLight.color = EternalNightColor;
                break;
        }
    }

    private void LogProgressOncePerSecond()
    {
        int currentSecond = Mathf.FloorToInt(elapsedTime);
        if (currentSecond <= lastLoggedSecond)
        {
            return;
        }

        lastLoggedSecond = currentSecond;
        Debug.Log($"DayNightCycle: {currentSecond}/{GetTotalDuration():F0}s, intensity={globalLight.intensity:F2}", this);
    }
}
