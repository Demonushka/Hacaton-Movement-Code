using UnityEngine;

// В сохранениях один бит на каждое зелье. Даже старые профили с 10 ячейками остаются совместимыми.
public static class AlchemyLab
{
    private const int Capacity = 10;
    private const string CollectionKey = "tt_potion_bits";
    private const string ProgressKey = "tt_potion_open";
    private static int owned;

    public static void Load()
    {
        owned = PlayerPrefs.GetInt(CollectionKey, 0);
        // Старые версии записывали также номер следующего открытого рецепта.
        int next = Mathf.Clamp(PlayerPrefs.GetInt(ProgressKey, 1), 1, Capacity + 1);
        for (int slot = 1; slot < next; slot++)
            owned |= Mask(slot);
    }

    private static int Mask(int slot) => 1 << (slot - 1);

    public static bool Has(int slot)
    {
        return slot >= 1 && slot <= Capacity && (owned & Mask(slot)) != 0;
    }

    public static bool Collect(int slot)
    {
        if (slot < 1 || slot > Capacity || Has(slot)) return false;
        owned |= Mask(slot);

        // Рецепты можно проходить в любом порядке. Ищем первый ещё не собранный.
        int next = 1;
        while (Has(next)) next++;

        PlayerPrefs.SetInt(CollectionKey, owned);
        PlayerPrefs.SetInt(ProgressKey, next);
        PlayerPrefs.Save();
        return true;
    }
}
