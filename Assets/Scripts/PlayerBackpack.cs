using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerBackpack : MonoBehaviour
{
    public const int DefaultCapacity = 12;

    [Serializable]
    public class MaterialStack
    {
        public LootItemType itemType;
        public int amount;

        public MaterialStack(LootItemType itemType, int amount)
        {
            this.itemType = itemType;
            this.amount = amount;
        }
    }

    [SerializeField] private int capacity = DefaultCapacity;
    [SerializeField] private List<MaterialStack> materials = new List<MaterialStack>();

    public int Capacity => capacity;
    public int RejectedItemCount { get; private set; }
    public IReadOnlyList<MaterialStack> Materials => materials;

    public bool TryAddMaterial(LootItemType itemType, int amount)
    {
        if (!IsMaterial(itemType) || amount <= 0)
        {
            return false;
        }

        for (int i = 0; i < materials.Count; i++)
        {
            if (materials[i].itemType == itemType)
            {
                materials[i].amount += amount;
                return true;
            }
        }

        if (materials.Count >= capacity)
        {
            RejectedItemCount += amount;
            return false;
        }

        materials.Add(new MaterialStack(itemType, amount));
        return true;
    }

    private static bool IsMaterial(LootItemType itemType)
    {
        return itemType == LootItemType.Scrap ||
            itemType == LootItemType.Cloth ||
            itemType == LootItemType.Battery;
    }
}
