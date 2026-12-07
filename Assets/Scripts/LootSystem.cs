using System;
using UnityEngine;

public enum BoxType
{
    Common,
    Medical,
    Military,
    Rare
}

public enum LootItemType
{
    PistolAmmo,
    ShotgunAmmo,
    SniperAmmo,
    Medkit,
    Grenade,
    Molotov,
    Scrap,
    Cloth,
    Battery,
    ShotgunUnlockKit
}

[Serializable]
public struct LootDrop
{
    public LootItemType itemType;
    public int amount;

    public LootDrop(LootItemType itemType, int amount)
    {
        this.itemType = itemType;
        this.amount = amount;
    }
}

[Serializable]
public class LootData
{
    public LootItemType itemType;
    public int amount;
    public Sprite itemIcon;
    public string itemName;

    public LootData(LootItemType itemType, int amount, Sprite itemIcon = null)
    {
        this.itemType = itemType;
        this.amount = amount;
        this.itemIcon = itemIcon;
        this.itemName = LootSystem.GetItemName(itemType);
    }

    public LootDrop ToLootDrop()
    {
        return new LootDrop(itemType, amount);
    }
}

public class LootSystem : MonoBehaviour
{
    public static LootSystem Instance { get; private set; }

    public Sprite weaponIcon;
    public Sprite medkitIcon;
    public Sprite ammoIcon;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public static Sprite GetItemIcon(LootItemType itemType)
    {
        if (Instance == null)
        {
            return null;
        }

        switch (itemType)
        {
            case LootItemType.PistolAmmo:
            case LootItemType.ShotgunAmmo:
            case LootItemType.SniperAmmo:
                return Instance.ammoIcon;
            case LootItemType.Medkit:
                return Instance.medkitIcon;
            case LootItemType.ShotgunUnlockKit:
                return Instance.weaponIcon;
            default:
                return null;
        }
    }

    public static string GetItemName(LootItemType itemType)
    {
        switch (itemType)
        {
            case LootItemType.PistolAmmo: return "手枪子弹";
            case LootItemType.ShotgunAmmo: return "霰弹";
            case LootItemType.SniperAmmo: return "狙击弹药";
            case LootItemType.Medkit: return "医疗包";
            case LootItemType.Grenade: return "手雷";
            case LootItemType.Molotov: return "燃烧瓶";
            case LootItemType.Scrap: return "废料";
            case LootItemType.Cloth: return "布料";
            case LootItemType.Battery: return "电池";
            case LootItemType.ShotgunUnlockKit: return "霰弹枪解锁套件";
            default: return itemType.ToString();
        }
    }

    public static int GetRollCount(BoxType boxType)
    {
        switch (boxType)
        {
            case BoxType.Common:
                return UnityEngine.Random.Range(1, 3);
            case BoxType.Medical:
            case BoxType.Rare:
                return UnityEngine.Random.Range(2, 4);
            case BoxType.Military:
                return UnityEngine.Random.Range(3, 5);
            default:
                return UnityEngine.Random.Range(1, 3);
        }
    }

    public static float GetSearchDuration(BoxType boxType)
    {
        switch (boxType)
        {
            case BoxType.Medical:
                return 1.4f;
            case BoxType.Military:
                return 2.2f;
            case BoxType.Rare:
                return 1.6f;
            default:
                return 1f;
        }
    }

    public static LootDrop Roll(BoxType boxType, bool shotgunUnlocked)
    {
        float roll = UnityEngine.Random.Range(0f, 100f);

        switch (boxType)
        {
            case BoxType.Medical:
                if (roll < 55f) return new LootDrop(LootItemType.Medkit, UnityEngine.Random.Range(1, 3));
                if (roll < 80f) return new LootDrop(LootItemType.Molotov, 1);
                return new LootDrop(LootItemType.Grenade, 1);

            case BoxType.Military:
                if (roll < 35f) return new LootDrop(LootItemType.ShotgunAmmo, UnityEngine.Random.Range(4, 9));
                if (roll < 60f) return new LootDrop(LootItemType.SniperAmmo, UnityEngine.Random.Range(1, 3));
                if (roll < 85f) return new LootDrop(LootItemType.PistolAmmo, UnityEngine.Random.Range(8, 17));
                return shotgunUnlocked
                    ? new LootDrop(LootItemType.PistolAmmo, UnityEngine.Random.Range(8, 17))
                    : new LootDrop(LootItemType.ShotgunUnlockKit, 6);

            case BoxType.Rare:
                if (roll < 25f) return new LootDrop(LootItemType.Grenade, 1);
                if (roll < 45f) return new LootDrop(LootItemType.Molotov, 1);
                if (roll < 70f) return new LootDrop(LootItemType.Medkit, 1);
                return new LootDrop(LootItemType.Scrap, UnityEngine.Random.Range(1, 4));

            default:
                if (roll < 40f) return new LootDrop(LootItemType.PistolAmmo, UnityEngine.Random.Range(6, 13));
                if (roll < 65f) return new LootDrop(LootItemType.ShotgunAmmo, UnityEngine.Random.Range(4, 9));
                if (roll < 85f) return new LootDrop(LootItemType.Medkit, 1);
                return new LootDrop(LootItemType.Scrap, UnityEngine.Random.Range(1, 4));
        }
    }
}
