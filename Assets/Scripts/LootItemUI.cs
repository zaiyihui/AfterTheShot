using UnityEngine;
using UnityEngine.UI;

public class LootItemUI : MonoBehaviour
{
    public Image iconImage;
    public Text countText;
    public Button button;

    private LootData lootData;
    private LootBox ownerBox;
    private LootPanelManager panelManager;

    private void Awake()
    {
        if (countText == null)
        {
            countText = GetComponentInChildren<Text>(true);
        }

        if (button == null)
        {
            button = GetComponent<Button>();
        }
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(CollectItem);
        }
    }

    public void Init(LootData data, LootBox owner, LootPanelManager manager)
    {
        if (data == null || owner == null || manager == null)
        {
            Debug.LogError("LootItemUI 初始化失败：物品、所属箱子或面板管理器为空。", this);
            return;
        }

        if (iconImage == null || countText == null || button == null)
        {
            Debug.LogError("LootItemUI 缺少 Icon、CountText 或 Button 引用。", this);
            return;
        }

        lootData = data;
        ownerBox = owner;
        panelManager = manager;

        if (data.itemIcon != null)
        {
            iconImage.sprite = data.itemIcon;
            iconImage.enabled = true;
        }
        else
        {
            iconImage.sprite = null;
            iconImage.enabled = false;
            Debug.LogWarning("缺少物品图标: " +
                (string.IsNullOrEmpty(data.itemName) ? LootSystem.GetItemName(data.itemType) : data.itemName), this);
        }

        countText.text = $"{(string.IsNullOrEmpty(data.itemName) ? LootSystem.GetItemName(data.itemType) : data.itemName)} x{data.amount}";
        button.onClick.RemoveListener(CollectItem);
        button.onClick.AddListener(CollectItem);
    }

    private void CollectItem()
    {
        if (ownerBox == null || panelManager == null || lootData == null)
        {
            Debug.LogError("无法领取物品：LootItemUI 未正确初始化。", this);
            return;
        }

        if (ownerBox.TryCollectLoot(lootData))
        {
            Destroy(gameObject);
        }
    }

}
