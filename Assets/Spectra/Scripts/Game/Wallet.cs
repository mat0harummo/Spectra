using System;
using UnityEngine;

// Монетки игрока. Начисляются за стёртую слизь, тратятся в магазине (этап 7).
public static class Wallet
{
    public static int Coins { get; private set; }
    public static event Action<int> Changed;

    public static void Add(int amount)
    {
        Coins += amount;
        Debug.Log($"[Spectra] +{amount} монет, всего: {Coins}");
        Changed?.Invoke(Coins);
    }

    // Потратить монетки. Если не хватает — ничего не списываем и возвращаем false.
    public static bool Spend(int amount)
    {
        if (Coins < amount)
            return false;

        Coins -= amount;
        Debug.Log($"[Spectra] -{amount} монет, осталось: {Coins}");
        Changed?.Invoke(Coins);
        return true;
    }

    // Новая игра из главного меню.
    public static void Clear()
    {
        Coins = 0;
        Changed?.Invoke(Coins);
    }

    // Обнуляем при каждом запуске Play, даже если Unity не перезагружает скрипты.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        Coins = 0;
        Changed = null;
    }
}
