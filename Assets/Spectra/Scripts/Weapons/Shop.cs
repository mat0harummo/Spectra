using System;
using System.Collections.Generic;
using UnityEngine;

// Магазин между уборкой и боем: за монетки улучшаем оружие и лечимся.
// Кнопки товаров рисует Menus: навести луч и нажать курок / щипок.
public class Shop : MonoBehaviour
{
    public static Shop Instance { get; private set; }

    public class Item
    {
        public string Name;
        public int Price;
        public bool Once;    // можно купить только один раз
        public bool Bought;
        public Action Apply; // что происходит при покупке
    }

    public IReadOnlyList<Item> Items => items;
    private Item[] items;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        LaserVacuum laser = FindAnyObjectByType<LaserVacuum>();
        items = new[]
        {
            new Item { Name = "Мощный лазер (+1 урон)", Price = 15, Apply = () => laser.AddDamage(1) },
            new Item { Name = "Плазменная метла", Price = 25, Once = true, Apply = laser.EquipBroom },
            new Item { Name = "Аптечка (+30 здоровья)", Price = 10, Apply = () => PlayerHealth.Heal(30) },
        };
    }

    public bool CanBuy(Item item) => !(item.Once && item.Bought) && Wallet.Coins >= item.Price;

    public void Buy(Item item)
    {
        if (!CanBuy(item))
            return;

        Wallet.Spend(item.Price);
        item.Bought = true;
        item.Apply();
        Sfx.Play(Sfx.Coin, Camera.main.transform.position);
        Debug.Log($"[Spectra] Куплено: {item.Name}");
    }

    // Надпись на кнопке товара.
    public static string Label(Item item) =>
        item.Once && item.Bought ? item.Name + " — куплено" : $"{item.Name} — {item.Price} мон.";
}
