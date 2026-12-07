using System.Collections.Generic;
using UnityEngine;

public class LootPanelManager : MonoBehaviour
{
    public static LootPanelManager Instance { get; private set; }

    [SerializeField] private GameObject lootPanel;
    [SerializeField] private Transform itemContainer;
    [SerializeField] private LootItemUI lootItemPrefab;

    private float previousTimeScale = 1f;
    private bool previousCursorVisible;

    public bool IsOpen => lootPanel != null && lootPanel.activeSelf;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (lootPanel == null || itemContainer == null || lootItemPrefab == null)
        {
            Debug.LogError("LootPanelManager 缺少 LootPanel、ItemContainer 或 LootItemUI Prefab 引用。", this);
            enabled = false;
            return;
        }

        lootPanel.SetActive(false);
    }

    private void Update()
    {
        if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            ClosePanel();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public bool ShowPanel(List<LootData> items, LootBox owner)
    {
        if (lootPanel == null || itemContainer == null || lootItemPrefab == null)
        {
            Debug.LogError("无法刷新搜刮面板：LootPanelManager 引用未配置。", this);
            return false;
        }

        if (items == null || owner == null)
        {
            Debug.LogError("无法刷新搜刮面板：物品列表或所属箱子为空。", this);
            return false;
        }

        ClearItems();
        for (int i = 0; i < items.Count; i++)
        {
            LootItemUI itemUI = Instantiate(lootItemPrefab, itemContainer);
            itemUI.Init(items[i], owner, this);
        }

        if (!IsOpen)
        {
            previousTimeScale = Time.timeScale;
            previousCursorVisible = Cursor.visible;
        }

        lootPanel.SetActive(true);
        Time.timeScale = 0f;
        Cursor.visible = true;
        return true;
    }

    public void ClosePanel()
    {
        if (!IsOpen)
        {
            return;
        }

        lootPanel.SetActive(false);
        Time.timeScale = previousTimeScale;
        Cursor.visible = previousCursorVisible;
    }

    private void ClearItems()
    {
        for (int i = itemContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(itemContainer.GetChild(i).gameObject);
        }
    }
}
