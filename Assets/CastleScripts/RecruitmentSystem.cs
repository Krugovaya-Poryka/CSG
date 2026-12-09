using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// --- БАЗОВИЙ АБСТРАКТНИЙ КЛАС ---
public abstract class BaseRecruit
{
    public string Name { get; set; }
    public int Price { get; set; }

    protected BaseRecruit(string name, int price)
    {
        Name = name;
        Price = price;
    }

    public virtual void RecruitAction()
    {
        Debug.Log($"[Recruit] Дія базового рекрута: {Name}");
    }
}

// --- ПОХІДНИЙ КЛАС 1: Звичайний загін військ (має кількість) ---
public class TroopUnit : BaseRecruit
{
    public int AvailableCount { get; set; }

    public TroopUnit(string name, int price, int availableCount)
        : base(name, price)
    {
        AvailableCount = availableCount;
    }

    public override void RecruitAction()
    {
        Debug.Log($"[TroopUnit] Загін '{Name}' приєднується до армії! Кількість: {AvailableCount} шт.");
    }
}

// --- ПОХІДНИЙ КЛАС 2: Унікальний Герой (наймається в єдиному екземплярі) ---
public class HeroUnit : BaseRecruit
{
    public bool IsHired { get; set; }
    public string SpecialAbility { get; set; }

    public HeroUnit(string name, int price, string specialAbility)
        : base(name, price)
    {
        IsHired = false;
        SpecialAbility = specialAbility;
    }

    public override void RecruitAction()
    {
        Debug.Log($"[HeroUnit] Герой '{Name}' готовий вести війська в бій! Унікальна здібність: {SpecialAbility}");
    }
}

// =========================================================================
// ПАТЕРН ПРОЄКТУВАННЯ (ЛР№4): АБСТРАКТНА ФАБРИКА (Abstract Factory)
// =========================================================================
public interface IFactionRecruitFactory
{
    string FactionName { get; }
    List<TroopUnit> CreateTroops();
    List<HeroUnit> CreateHeroes();
}

// Конкретна фабрика для фракції Замок
public class CastleRecruitFactory : IFactionRecruitFactory
{
    public string FactionName => "Замок (Castle)";

    public List<TroopUnit> CreateTroops()
    {
        return new List<TroopUnit>
        {
            new TroopUnit("Мечник", 100, 10),
            new TroopUnit("Лучник", 150, 5)
        };
    }

    public List<HeroUnit> CreateHeroes()
    {
        return new List<HeroUnit>
        {
            new HeroUnit("Артур", 1000, "Лютість воїнів (+20% атаки)"),
            new HeroUnit("Моргана", 1200, "Магічний щит (+30% захисту)")
        };
    }
}

// Конкретна фабрика для фракції Інферно (для демонстрації розширюваності)
public class InfernoRecruitFactory : IFactionRecruitFactory
{
    public string FactionName => "Інферно (Inferno)";

    public List<TroopUnit> CreateTroops()
    {
        return new List<TroopUnit>
        {
            new TroopUnit("Біс", 80, 15),
            new TroopUnit("Демон", 250, 4)
        };
    }

    public List<HeroUnit> CreateHeroes()
    {
        return new List<HeroUnit>
        {
            new HeroUnit("Ксерон", 1100, "Пекельне полум'я (+25% шкоди)")
        };
    }
}

// --- ОСНОВНА СИСТЕМА НАЙМУ (Завершена бізнес-логіка) ---
public class RecruitmentSystem
{
    public int Gold { get; private set; }

    private List<BaseRecruit> availableRecruits = new List<BaseRecruit>();
    private List<BaseRecruit> hiredArmy = new List<BaseRecruit>();
    private IFactionRecruitFactory factionFactory;

    // Конструктор за замовчуванням для сумісності з існуючим кодом
    public RecruitmentSystem(int startGold)
        : this(startGold, new CastleRecruitFactory()) { }

    // Конструктор із впровадженням фабрики фракції
    public RecruitmentSystem(int startGold, IFactionRecruitFactory factory)
    {
        Gold = startGold;
        SetFactionFactory(factory);
    }

    public void SetFactionFactory(IFactionRecruitFactory factory)
    {
        factionFactory = factory;
        availableRecruits.Clear();
        availableRecruits.AddRange(factionFactory.CreateTroops());
        availableRecruits.AddRange(factionFactory.CreateHeroes());
        Debug.Log($"[Recruitment] Казарми налаштовано під фракцію: {factionFactory.FactionName}");
    }

    public void ShowCatalog()
    {
        Debug.Log($"--- КАТАЛОГ НАЙМУ ({factionFactory.FactionName}) | Золото: {Gold} ---");
        for (int i = 0; i < availableRecruits.Count; i++)
        {
            BaseRecruit r = availableRecruits[i];
            if (r is TroopUnit troop)
            {
                Debug.Log($"[{i}] Загін: {troop.Name} — Ціна: {troop.Price} золота | Доступно: {troop.AvailableCount} шт.");
            }
            else if (r is HeroUnit hero)
            {
                Debug.Log($"[{i}] Герой: {hero.Name} — Ціна: {hero.Price} золота | Найнятий: {hero.IsHired} | Здібність: {hero.SpecialAbility}");
            }
        }
    }

    public void ShowHiredArmy()
    {
        Debug.Log("--- НАЙНЯТА АРМІЯ ГРАВЦЯ ---");
        if (hiredArmy.Count == 0)
        {
            Debug.Log("Армія порожня.");
            return;
        }

        foreach (var unit in hiredArmy)
        {
            if (unit is TroopUnit troop)
                Debug.Log($"• Загін: {troop.Name} — {troop.AvailableCount} од.");
            else if (unit is HeroUnit hero)
                Debug.Log($"• Герой: {hero.Name} ({hero.SpecialAbility})");
        }
    }

    public void TestRecruitPolymorphism(int index)
    {
        if (index >= 0 && index < availableRecruits.Count)
        {
            availableRecruits[index].RecruitAction();
        }
    }

    public void ActivateHiredArmy()
    {
        Debug.Log("--- АКТИВАЦІЯ НАЙНЯТОЇ АРМІЇ ---");
        foreach (var unit in hiredArmy)
        {
            unit.RecruitAction();
        }
    }

    public void HireTroops(int index, int count)
    {
        if (index < 0 || index >= availableRecruits.Count)
        {
            Debug.Log("[Recruitment] Помилка: Такого елемента не існує!");
            return;
        }

        if (availableRecruits[index] is not TroopUnit troop)
        {
            Debug.Log("[Recruitment] Помилка: Це не загін військ, а герой!");
            return;
        }

        if (count <= 0 || count > troop.AvailableCount)
        {
            Debug.Log($"[Recruitment] Помилка: Не можна найняти {count} од. '{troop.Name}', доступно лише {troop.AvailableCount}!");
            return;
        }

        int totalCost = count * troop.Price;
        if (Gold < totalCost)
        {
            Debug.Log($"[Recruitment] Помилка: Бракує золота! Потрібно {totalCost}, а у вас {Gold}.");
            return;
        }

        Gold -= totalCost;
        troop.AvailableCount -= count;

        var existingTroop = hiredArmy.OfType<TroopUnit>().FirstOrDefault(t => t.Name == troop.Name);
        if (existingTroop != null)
            existingTroop.AvailableCount += count;
        else
            hiredArmy.Add(new TroopUnit(troop.Name, troop.Price, count));

        Debug.Log($"[Recruitment] УСПІХ! Найнято {count} од. '{troop.Name}' за {totalCost} золота! Залишок золота: {Gold}.");
    }

    public void HireHero(int index)
    {
        if (index < 0 || index >= availableRecruits.Count)
        {
            Debug.Log("[Recruitment] Помилка: Такого елемента не існує!");
            return;
        }

        if (availableRecruits[index] is not HeroUnit hero)
        {
            Debug.Log("[Recruitment] Помилка: Це не герой, а звичайний загін!");
            return;
        }

        if (hero.IsHired)
        {
            Debug.Log($"[Recruitment] Помилка: Герой '{hero.Name}' уже найнятий!");
            return;
        }

        if (Gold < hero.Price)
        {
            Debug.Log($"[Recruitment] Помилка: Бракує золота для найму героя '{hero.Name}'! Потрібно {hero.Price}, а у вас {Gold}.");
            return;
        }

        Gold -= hero.Price;
        hero.IsHired = true;
        hiredArmy.Add(hero);

        Debug.Log($"[Recruitment] УРА! Герой '{hero.Name}' успішно найнятий за {hero.Price} золота! Залишок золота: {Gold}.");
    }

    public void DismissTroops(string troopName, int count)
    {
        var hiredTroop = hiredArmy.OfType<TroopUnit>().FirstOrDefault(t => t.Name == troopName);
        if (hiredTroop == null || count <= 0 || count > hiredTroop.AvailableCount)
        {
            Debug.Log($"[Recruitment] Помилка розпуску загону '{troopName}'.");
            return;
        }

        hiredTroop.AvailableCount -= count;
        if (hiredTroop.AvailableCount == 0)
            hiredArmy.Remove(hiredTroop);

        var barracksTroop = availableRecruits.OfType<TroopUnit>().FirstOrDefault(t => t.Name == troopName);
        if (barracksTroop != null)
            barracksTroop.AvailableCount += count;

        int refund = (hiredTroop.Price * count) / 2;
        Gold += refund;
        Debug.Log($"[Recruitment] Розпущено {count} од. '{troopName}'. Повернуто {refund} золота. Баланс: {Gold}.");
    }

    public void SearchRecruitsByMaxPrice(int maxPrice)
    {
        Debug.Log($"--- ПОШУК ЮНІТІВ (дешевші або рівні {maxPrice} золота) ---");
        var results = availableRecruits.Where(r => r.Price <= maxPrice).ToList();

        foreach (var r in results)
        {
            Debug.Log($"Знайдено: {r.Name} — Ціна: {r.Price}");
        }
    }

    public void SortRecruitsByPrice()
    {
        availableRecruits = availableRecruits.OrderBy(r => r.Price).ToList();
        Debug.Log("[Recruitment] Каталог найму відсортовано за ціною!");
        ShowCatalog();
    }

    public string SaveRecruitmentState()
    {
        string stateData = "";
        foreach (var r in availableRecruits)
        {
            if (r is TroopUnit troop)
                stateData += $"{troop.Name}:{troop.AvailableCount};";
            else if (r is HeroUnit hero)
                stateData += $"{hero.Name}:{hero.IsHired};";
        }
        Debug.Log($"[Recruitment] Стан системи найму збережено: {stateData}");
        return stateData;
    }

    public void LoadRecruitmentState(string stateData)
    {
        if (string.IsNullOrEmpty(stateData)) return;

        foreach (string entry in stateData.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = entry.Split(':');
            if (parts.Length != 2) continue;

            var recruit = availableRecruits.FirstOrDefault(r => r.Name == parts[0]);
            if (recruit is TroopUnit troop && int.TryParse(parts[1], out int count))
                troop.AvailableCount = count;
            else if (recruit is HeroUnit hero && bool.TryParse(parts[1], out bool isHired))
                hero.IsHired = isHired;
        }
        Debug.Log("[Recruitment] Стан казарм відновлено зі збереження!");
    }

    public void CloseRecruitment()
    {
        Debug.Log("[Recruitment] Меню найму закрито, ресурси очищено.");
    }
}
