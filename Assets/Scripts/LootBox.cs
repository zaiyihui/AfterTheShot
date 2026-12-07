using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(BoxCollider2D))]
public class LootBox : MonoBehaviour
{
    public GameObject searchPrompt;
    public Sprite openedSprite;
    public List<LootData> currentLoot = new List<LootData>();
    public Image progressFill;

    [SerializeField] private BoxType boxType;

    private BoxCollider2D triggerCollider;
    private SpriteRenderer spriteRenderer;
    private PlayerController player;
    private PlayerController lootCollector;
    private Coroutine searchCoroutine;
    private bool playerInRange;
    private bool hasBeenSearched;
    private bool waitForSearchKeyRelease;
    private bool promptHiddenForCancelledSearch;
    private float nextProgressLogTime;

    private void Awake()
    {
        triggerCollider = GetComponent<BoxCollider2D>();
        triggerCollider.isTrigger = true;
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (searchPrompt != null)
        {
            searchPrompt.SetActive(false);
        }

        SetProgressVisible(false);
    }

    private void Update()
    {
        if (!playerInRange || player == null)
        {
            return;
        }

        if (LootPanelManager.Instance != null && LootPanelManager.Instance.IsOpen)
        {
            return;
        }

        if (hasBeenSearched)
        {
            if (searchPrompt != null && !searchPrompt.activeSelf)
            {
                searchPrompt.SetActive(true);
            }

            if (Input.GetKeyDown(KeyCode.E) && LootPanelManager.Instance != null)
            {
                lootCollector = player;
                if (searchPrompt != null)
                {
                    searchPrompt.SetActive(false);
                }

                LootPanelManager.Instance.ShowPanel(currentLoot, this);
            }

            return;
        }

        if (!Input.GetKey(KeyCode.E))
        {
            waitForSearchKeyRelease = false;
            if (promptHiddenForCancelledSearch && searchPrompt != null)
            {
                searchPrompt.SetActive(true);
                promptHiddenForCancelledSearch = false;
            }

            return;
        }

        if (!waitForSearchKeyRelease && searchCoroutine == null)
        {
            searchCoroutine = StartCoroutine(SearchWhileHeld());
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsPlayer(other))
        {
            return;
        }

        player = other.GetComponent<PlayerController>();
        if (player == null)
        {
            player = other.GetComponentInParent<PlayerController>();
        }

        if (player == null)
        {
            player = other.transform.root.GetComponentInChildren<PlayerController>();
        }

        if (player == null)
        {
            return;
        }

        playerInRange = true;
        waitForSearchKeyRelease = false;
        promptHiddenForCancelledSearch = false;
        if (searchPrompt != null)
        {
            searchPrompt.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!IsPlayer(other))
        {
            return;
        }

        playerInRange = false;
        player = null;
        waitForSearchKeyRelease = false;
        promptHiddenForCancelledSearch = false;
        CancelSearch();
        SetProgressVisible(false);
        if (searchPrompt != null)
        {
            searchPrompt.SetActive(false);
        }
    }

    private IEnumerator SearchWhileHeld()
    {
        float elapsed = 0f;
        float requiredDuration = LootSystem.GetSearchDuration(boxType);
        Vector2 startPosition = player.transform.position;
        int startDamageVersion = player.SearchInterruptionVersion;
        nextProgressLogTime = 0f;
        SetProgressVisible(true);

        while (elapsed < requiredDuration)
        {
            if (!playerInRange || player == null)
            {
                searchCoroutine = null;
                SetProgressVisible(false);
                yield break;
            }

            if (Vector2.Distance(startPosition, player.transform.position) > 0.08f ||
                player.SearchInterruptionVersion != startDamageVersion)
            {
                searchCoroutine = null;
                SetProgressVisible(false);
                waitForSearchKeyRelease = true;
                promptHiddenForCancelledSearch = true;
                if (searchPrompt != null)
                {
                    searchPrompt.SetActive(false);
                }

                yield break;
            }

            if (!Input.GetKey(KeyCode.E))
            {
                searchCoroutine = null;
                SetProgressVisible(false);
                yield break;
            }

            elapsed += Time.deltaTime;
            UpdateSearchProgress(elapsed / requiredDuration);
            yield return null;
        }

        SetProgressVisible(false);
        if (playerInRange && player != null && Input.GetKey(KeyCode.E))
        {
            CompleteSearch();
        }

        searchCoroutine = null;
    }

    private void UpdateSearchProgress(float progress)
    {
        float normalizedProgress = Mathf.Clamp01(progress);
        if (progressFill != null)
        {
            progressFill.fillAmount = normalizedProgress;
            return;
        }

        if (Time.unscaledTime >= nextProgressLogTime)
        {
            Debug.Log($"搜刮进度：{normalizedProgress:P0}", this);
            nextProgressLogTime = Time.unscaledTime + 0.25f;
        }
    }

    private void SetProgressVisible(bool visible)
    {
        if (progressFill == null)
        {
            return;
        }

        progressFill.fillAmount = 0f;
        progressFill.gameObject.SetActive(visible);
    }

    private void CancelSearch()
    {
        if (searchCoroutine == null)
        {
            return;
        }

        StopCoroutine(searchCoroutine);
        searchCoroutine = null;
    }

    private bool IsPlayer(Collider2D other)
    {
        return other.CompareTag("Player") || other.transform.root.CompareTag("Player");
    }

    private void CompleteSearch()
    {
        if (hasBeenSearched || player == null)
        {
            return;
        }

        LootPanelManager manager = LootPanelManager.Instance;
        if (manager == null)
        {
            Debug.LogError("无法显示搜刮面板：场景中没有 LootPanelManager。", this);
            return;
        }

        InitializeLoot();
        LootData firstSearchKit = null;
        if (!player.HasSearchedAnyBox &&
            !player.ShotgunUnlocked &&
            !ContainsShotgunUnlockKit())
        {
            firstSearchKit = new LootData(
                LootItemType.ShotgunUnlockKit,
                6,
                LootSystem.GetItemIcon(LootItemType.ShotgunUnlockKit));
            currentLoot.Add(firstSearchKit);
        }

        lootCollector = player;
        if (!manager.ShowPanel(currentLoot, this))
        {
            if (firstSearchKit != null)
            {
                currentLoot.Remove(firstSearchKit);
            }

            lootCollector = null;
            return;
        }

        hasBeenSearched = true;
        player.MarkBoxSearched();

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySound(AudioManager.Instance.lootSound);
        }

        if (spriteRenderer != null && openedSprite != null)
        {
            spriteRenderer.sprite = openedSprite;
        }

        if (searchPrompt != null)
        {
            searchPrompt.SetActive(false);
        }

        waitForSearchKeyRelease = true;
    }

    public bool TryCollectLoot(LootData loot)
    {
        if (loot == null || lootCollector == null || !currentLoot.Contains(loot))
        {
            return false;
        }

        if (!lootCollector.ApplyLoot(loot.ToLootDrop()))
        {
            return false;
        }

        currentLoot.Remove(loot);
        return true;
    }

    private void InitializeLoot()
    {
        if (currentLoot == null)
        {
            currentLoot = new List<LootData>();
        }

        if (currentLoot.Count > 0)
        {
            return;
        }

        int lootCount = LootSystem.GetRollCount(boxType);
        PlayerController lootPlayer = player;
        bool shotgunUnlocked = lootPlayer != null && lootPlayer.ShotgunUnlocked;

        for (int i = 0; i < lootCount; i++)
        {
            LootDrop drop = LootSystem.Roll(boxType, shotgunUnlocked);
            AddLoot(drop.itemType, drop.amount);
        }
    }

    private bool ContainsShotgunUnlockKit()
    {
        for (int i = 0; i < currentLoot.Count; i++)
        {
            if (currentLoot[i] != null &&
                currentLoot[i].itemType == LootItemType.ShotgunUnlockKit)
            {
                return true;
            }
        }

        return false;
    }

    private void AddLoot(LootItemType itemType, int amount)
    {
        currentLoot.Add(new LootData(itemType, amount, LootSystem.GetItemIcon(itemType)));
    }
}
