using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ScrollShopSystem
{
    public int Gold { get; private set; }

    private List<MagicalScroll> availableScrolls = new List<MagicalScroll>();
    private List<MagicalScroll> purchasedScrolls = new List<MagicalScroll>();

    public ScrollShopSystem(int startGold)
    {
        Gold = startGold;
        InitializeCatalog();
    }

    private void InitializeCatalog()
    {
        availableScrolls.Add(new CombatScroll("Вогняна куля", 150, 3, 75));
        availableScrolls.Add(new SupportScroll("Зцілення", 100, 3, 50));
        availableScrolls.Add(new CombatScroll("Метеоритний дощ", 400, 2, 200));
        availableScrolls.Add(new SupportScroll("Щит магії", 180, 4, 30));
    }

    public void ShowCatalog()
    {
        Debug.Log($"--- КАТАЛОГ СВИТКІВ (Поліморфна ієрархія) | Золото: {Gold} ---");
        for (int i = 0; i < availableScrolls.Count; i++)
        {
            MagicalScroll scroll = availableScrolls[i];
            Debug.Log($"[{i}] {scroll.Name} — Ціна: {scroll.Price} | Залишок: {scroll.Stock} (Тип: {scroll.GetType().Name})");
        }
    }

    public void ShowInventory()
    {
        Debug.Log("--- ІНВЕНТАР КУПЛЕНИХ СВИТКІВ ---");
        if (purchasedScrolls.Count == 0)
        {
            Debug.Log("Інвентар порожній.");
            return;
        }

        for (int i = 0; i < purchasedScrolls.Count; i++)
        {
            Debug.Log($"[{i}] {purchasedScrolls[i].Name} (Цінність: {purchasedScrolls[i].Price})");
        }
    }

    public void TestScrollPolymorphism(int index)
    {
        if (index >= 0 && index < availableScrolls.Count)
        {
            availableScrolls[index].UseEffect();
        }
    }

    public void SearchScrollsByMaxPrice(int maxPrice)
    {
        Debug.Log($"--- ПОШУК СВИТКІВ (дешевші за {maxPrice} золота) ---");
        var results = availableScrolls.Where(s => s.Price <= maxPrice).ToList();

        foreach (var scroll in results)
        {
            Debug.Log($"Знайдено: {scroll.Name} — Ціна: {scroll.Price}");
        }
    }

    public void SortScrollsByPrice()
    {
        availableScrolls = availableScrolls.OrderBy(s => s.Price).ToList();
        Debug.Log("[ScrollShop] Каталог відсортовано за ціною!");
        ShowCatalog();
    }

    public void BuyScroll(int index)
    {
        if (index < 0 || index >= availableScrolls.Count)
        {
            Debug.Log("[ScrollShop] Помилка: Такого свитка немає в каталозі!");
            return;
        }

        MagicalScroll scroll = availableScrolls[index];

        if (Gold < scroll.Price || scroll.Stock <= 0)
        {
            Debug.Log("[ScrollShop] Помилка покупки (немає золота або товару)!");
            return;
        }

        Gold -= scroll.Price;
        scroll.Stock--;
        purchasedScrolls.Add(scroll.CloneSingle());

        Debug.Log($"[ScrollShop] Куплено '{scroll.Name}'. Залишок золота: {Gold}");
    }

    // Застосування патерну Декоратор до купленого свитка в інвентарі
    public void EnchantPurchasedScroll(int inventoryIndex, bool isDoubleCast)
    {
        if (inventoryIndex < 0 || inventoryIndex >= purchasedScrolls.Count)
        {
            Debug.Log("[ScrollShop] Помилка: Невірний індекс свитка в інвентарі!");
            return;
        }

        int enchantCost = isDoubleCast ? 100 : 50;
        if (Gold < enchantCost)
        {
            Debug.Log($"[ScrollShop] Бракує золота для зачарування (потрібно {enchantCost}, є {Gold})!");
            return;
        }

        Gold -= enchantCost;
        MagicalScroll current = purchasedScrolls[inventoryIndex];

        // Обгортаємо існуючий свиток у відповідний Декоратор
        purchasedScrolls[inventoryIndex] = isDoubleCast
            ? new DoubleCastScrollDecorator(current)
            : new EmpoweredScrollDecorator(current);

        Debug.Log($"[ScrollShop] Свиток зачаровано! Тепер це: '{purchasedScrolls[inventoryIndex].Name}'. Залишок золота: {Gold}");
    }

    // Використання купленого свитка з інвентаря
    public void UsePurchasedScroll(int inventoryIndex)
    {
        if (inventoryIndex < 0 || inventoryIndex >= purchasedScrolls.Count)
        {
            Debug.Log("[ScrollShop] Помилка: Немає такого свитка в інвентарі!");
            return;
        }

        MagicalScroll scroll = purchasedScrolls[inventoryIndex];
        Debug.Log($"[ScrollShop] Використання свитка '{scroll.Name}':");
        scroll.UseEffect();
        purchasedScrolls.RemoveAt(inventoryIndex);
    }

    public string SaveShopState()
    {
        string stateData = "";
        foreach (var scroll in availableScrolls)
        {
            stateData += $"{scroll.Name}:{scroll.Stock};";
        }
        Debug.Log($"[ScrollShop] Дані магазину збережено: {stateData}");
        return stateData;
    }

    public void LoadShopState(string stateData)
    {
        if (string.IsNullOrEmpty(stateData)) return;

        foreach (string entry in stateData.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = entry.Split(':');
            if (parts.Length != 2) continue;

            var scroll = availableScrolls.FirstOrDefault(s => s.Name == parts[0]);
            if (scroll != null && int.TryParse(parts[1], out int stock))
            {
                scroll.Stock = stock;
            }
        }
        Debug.Log("[ScrollShop] Залишки магазину відновлено зі збереження!");
    }

    public void CloseShop()
    {
        Debug.Log("[ScrollShop] Магазин свитків закрито.");
    }
}