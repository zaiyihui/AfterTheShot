using UnityEngine;
using UnityEngine.UI;

public class PlayerUI : MonoBehaviour
{
    public Text healthText;
    public Image healthBarFill;
    public Text ammoText;
    public Text medkitText;
    public Text suppliesText;
    public Text TimeText;
    public Text CountdownText;
    public Text weaponText;
    public PlayerController player;
    public GameObject backpackPanel;

    private bool showingShelterStatus;
    private string shelterStatus;
    private bool backpackOpen;
    private float previousTimeScale = 1f;
    private bool previousCursorVisible;

    private void Awake()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.GetComponent<PlayerController>();
            }
        }

        if (backpackPanel == null)
        {
            Transform panel = transform.Find("BackpackPanel");
            if (panel != null)
            {
                backpackPanel = panel.gameObject;
            }
        }
    }

    private void Start()
    {
        if (backpackPanel != null)
        {
            backpackPanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            ToggleBackpack();
        }

        if (TimeText != null)
        {
            if (showingShelterStatus)
            {
                TimeText.text = shelterStatus;
            }
            else
            {
                DayNightCycle dayNightCycle = DayNightCycle.Instance;
                string gameTime = dayNightCycle != null ? dayNightCycle.CurrentGameTime : "06:00";
                string phase = dayNightCycle != null ? dayNightCycle.CurrentPhaseDisplayName : "白昼";
                TimeText.text = $"{gameTime} ({phase})";
            }
        }

        if (CountdownText != null)
        {
            float remainingTime = GameManager.Instance != null
                ? GameManager.Instance.RemainingTime
                : GameManager.RunDurationSeconds;
            int remainingSeconds = Mathf.CeilToInt(remainingTime);
            CountdownText.text = $"剩余 {remainingSeconds / 60:00}:{remainingSeconds % 60:00}";
        }

        if (player == null)
        {
            return;
        }

        if (healthText != null)
        {
            healthText.text = "生命: " + player.currentHealth;
        }

        if (healthBarFill != null)
        {
            healthBarFill.fillAmount = player.maxHealth > 0
                ? Mathf.Clamp01((float)player.currentHealth / player.maxHealth)
                : 0f;
        }

        if (ammoText != null)
        {
            ammoText.text = player.CurrentWeaponName + " 弹药: " + player.CurrentAmmoDisplay;
        }

        if (weaponText != null)
        {
            weaponText.text = player.CurrentWeaponName;
        }

        if (medkitText != null)
        {
            medkitText.text = "医疗包: " + player.medkits;
        }

        if (suppliesText != null)
        {
            suppliesText.text = "步枪: " + player.GetTotalAmmo(WeaponType.Rifle) +
                (player.ShotgunUnlocked ? " | 霰弹枪: " + player.GetTotalAmmo(WeaponType.Shotgun) : string.Empty) +
                " | 手枪: " + player.GetTotalAmmo(WeaponType.Pistol) +
                " | 手雷: " + player.GetTotalAmmo(WeaponType.Grenade) +
                " | 燃烧瓶: " + player.GetTotalAmmo(WeaponType.Molotov);
        }
    }

    public void ShowShelterStatus(string message)
    {
        shelterStatus = message;
        showingShelterStatus = true;
    }

    public void HideShelterStatus()
    {
        showingShelterStatus = false;
        shelterStatus = null;
    }

    private void ToggleBackpack()
    {
        if (backpackPanel == null)
        {
            Debug.LogWarning("无法切换背包：BackpackPanel 未配置或未找到。", this);
            return;
        }

        if (backpackOpen)
        {
            CloseBackpack();
            return;
        }

        if (Time.timeScale <= 0f ||
            (GameManager.Instance != null && GameManager.Instance.IsGameOver) ||
            (LootPanelManager.Instance != null && LootPanelManager.Instance.IsOpen))
        {
            return;
        }

        previousTimeScale = Time.timeScale;
        previousCursorVisible = Cursor.visible;
        backpackOpen = true;
        backpackPanel.SetActive(true);
        Time.timeScale = 0f;
        Cursor.visible = true;
    }

    private void CloseBackpack()
    {
        backpackOpen = false;
        backpackPanel.SetActive(false);
        Time.timeScale = previousTimeScale;
        Cursor.visible = previousCursorVisible;
    }

    private void OnDisable()
    {
        if (backpackOpen && backpackPanel != null)
        {
            CloseBackpack();
        }
    }
}