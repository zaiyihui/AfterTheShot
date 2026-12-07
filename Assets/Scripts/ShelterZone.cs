using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(BoxCollider2D))]
public class ShelterZone : MonoBehaviour
{
    public Text extractionText;

    private readonly HashSet<Collider2D> playerColliders = new HashSet<Collider2D>();
    private PlayerController player;
    private PlayerUI playerUI;
    private BoxCollider2D shelterCollider;
    private SpriteRenderer spriteRenderer;
    private float elapsedStayTime;
    private bool completed;
    private bool playerStaying;
    private int lastLoggedSecond = -1;

    public bool IsTemporary { get; private set; }
    public bool IsDestroyed { get; private set; }
    public bool CanCompleteExtraction =>
        completed &&
        !IsDestroyed &&
        playerStaying &&
        player != null &&
        player.currentHealth > 0 &&
        playerColliders.Count > 0 &&
        elapsedStayTime >= GameManager.ShelterStayRequiredSeconds;

    private void Awake()
    {
        shelterCollider = GetComponent<BoxCollider2D>();
        shelterCollider.isTrigger = true;
        spriteRenderer = GetComponent<SpriteRenderer>();
        ResolveExtractionText();
    }

    public void Initialize(bool isTemporary, Sprite sprite)
    {
        IsTemporary = isTemporary;
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (spriteRenderer == null)
        {
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        }

        spriteRenderer.sprite = sprite;
        Color shelterColor = isTemporary
            ? new Color(0.25f, 0.65f, 1f, 1f)
            : new Color(0.25f, 0.85f, 0.3f, 1f);
        spriteRenderer.color = shelterColor;

        if (shelterCollider == null)
        {
            shelterCollider = GetComponent<BoxCollider2D>();
        }

        if (shelterCollider == null)
        {
            shelterCollider = gameObject.AddComponent<BoxCollider2D>();
        }

        shelterCollider.isTrigger = true;
        shelterCollider.size = new Vector2(1.5f, 1.5f);
        transform.localScale = new Vector3(1.5f, 1.5f, 1f);
    }

    public void DestroyShelter()
    {
        if (IsDestroyed)
        {
            return;
        }

        IsDestroyed = true;
        ResetStay();
        if (shelterCollider != null)
        {
            shelterCollider.enabled = false;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.color = new Color(0.8f, 0.2f, 0.2f, 1f);
        }
    }

    private void Update()
    {
        if (completed || IsDestroyed || !playerStaying)
        {
            return;
        }

        GameManager gameManager = GameManager.Instance;
        if (player == null || player.currentHealth <= 0 || gameManager == null)
        {
            ResetStay();
            return;
        }

        if (gameManager.State != GameState.Playing)
        {
            ResetStay();
            return;
        }

        elapsedStayTime += Time.deltaTime;
        UpdateExtractionText();
        if (elapsedStayTime >= GameManager.ShelterStayRequiredSeconds)
        {
            completed = true;
            HideExtractionText();
            if (!gameManager.WinGame(this))
            {
                ResetStay();
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log("触发进入: " + other.name);

        if (IsDestroyed || completed || !IsPlayer(other))
        {
            return;
        }

        PlayerController enteringPlayer = other.GetComponentInParent<PlayerController>();
        if (enteringPlayer == null || (player != null && player != enteringPlayer))
        {
            return;
        }

        player = enteringPlayer;
        playerColliders.Add(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (IsDestroyed || completed || !IsPlayer(other))
        {
            return;
        }

        PlayerController stayingPlayer = other.GetComponentInParent<PlayerController>();
        GameManager gameManager = GameManager.Instance;
        if (stayingPlayer == null || stayingPlayer.currentHealth <= 0 ||
            gameManager == null || gameManager.State != GameState.Playing ||
            (player != null && player != stayingPlayer))
        {
            ResetStay();
            return;
        }

        player = stayingPlayer;
        playerColliders.Add(other);
        playerStaying = true;

        int elapsedSecond = Mathf.FloorToInt(elapsedStayTime);
        if (elapsedSecond > lastLoggedSecond)
        {
            Debug.Log("撤离计时: " + elapsedStayTime);
            lastLoggedSecond = elapsedSecond;
        }

        ResolveExtractionText();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        Debug.Log("触发离开: " + other.name);

        if (!playerColliders.Remove(other))
        {
            return;
        }

        if (playerColliders.Count == 0)
        {
            ResetStay();
        }
    }

    private void UpdateExtractionText()
    {
        string message =
            $"撤离中... {Mathf.Min(Mathf.FloorToInt(elapsedStayTime), Mathf.CeilToInt(GameManager.ShelterStayRequiredSeconds))}/{GameManager.ShelterStayRequiredSeconds:0}秒";
        if (extractionText != null)
        {
            extractionText.text = message;
        }

        if (playerUI != null)
        {
            playerUI.ShowShelterStatus(message);
        }
    }

    private void ResolveExtractionText()
    {
        if (playerUI == null)
        {
            playerUI = FindObjectOfType<PlayerUI>();
        }

        if (extractionText == null && playerUI != null)
        {
            extractionText = playerUI.TimeText;
        }
    }

    private void HideExtractionText()
    {
        if (playerUI != null)
        {
            playerUI.HideShelterStatus();
        }

        if (extractionText != null && (playerUI == null || extractionText != playerUI.TimeText))
        {
            extractionText.text = string.Empty;
        }
    }

    private bool IsPlayer(Collider2D other)
    {
        PlayerController controller = other.GetComponentInParent<PlayerController>();
        return controller != null && controller.gameObject.CompareTag("Player");
    }

    private void ResetStay()
    {
        completed = false;
        playerColliders.Clear();
        player = null;
        elapsedStayTime = 0f;
        playerStaying = false;
        lastLoggedSecond = -1;
        HideExtractionText();
    }
}
