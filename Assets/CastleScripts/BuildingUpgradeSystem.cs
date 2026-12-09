using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// --- БАЗОВИЙ АБСТРАКТНИЙ КЛАС ---
public abstract class BaseBuilding
{
    public string Name { get; set; }
    public int Level { get; set; }
    public int BaseCost { get; set; }

    protected BaseBuilding(string name, int level, int baseCost)
    {
        Name = name;
        Level = level;
        BaseCost = baseCost;
    }

    public virtual void ActivateBuilding()
    {
        Debug.Log($"[Building] Дія базової будівлі: {Name}");
    }
}

// --- ПОХІДНИЙ КЛАС 1: Економічна будівля ---
public class EconomicBuilding : BaseBuilding
{
    public int GoldProduction { get; set; }

    public EconomicBuilding(string name, int level, int baseCost, int goldProduction)
        : base(name, level, baseCost)
    {
        GoldProduction = goldProduction;
    }

    public int GetCurrentIncome() => GoldProduction * Level;

    public override void ActivateBuilding()
    {
        Debug.Log($"[EconomicBuilding] Економічна будівля '{Name}' генерує {GetCurrentIncome()} золота за хід!");
    }
}

// --- ПОХІДНИЙ КЛАС 2: Військова будівля ---
public class MilitaryBuilding : BaseBuilding
{
    public int DefenseBonus { get; set; }

    public MilitaryBuilding(string name, int level, int baseCost, int defenseBonus)
        : base(name, level, baseCost)
    {
        DefenseBonus = defenseBonus;
    }

    public int GetCurrentDefense() => DefenseBonus * Level;

    public override void ActivateBuilding()
    {
        Debug.Log($"[MilitaryBuilding] Військова будівля '{Name}' зміцнює оборону замку: +{GetCurrentDefense()} до захисту!");
    }
}

// =========================================================================
// ПАТЕРН ПРОЄКТУВАННЯ (ЛР№4): СПОСТЕРІГАЧ (Observer)
// Автоматично сповіщає підсистемні модулі про покращення та роботу будівель
// =========================================================================
public interface IBuildingObserver
{
    void OnBuildingUpgraded(BaseBuilding building, int remainingGold);
    void OnBuildingActivated(BaseBuilding building);
}

// Спостерігач 1: Відстежує сумарні показники економіки та оборони замку
public class CastleStatsObserver : IBuildingObserver
{
    public void OnBuildingUpgraded(BaseBuilding building, int remainingGold)
    {
        if (building is EconomicBuilding eco)
        {
            Debug.Log($"[Observer: Статистика] Дохід '{eco.Name}' зріс до {eco.GetCurrentIncome()} золота/хід. Залишок казни: {remainingGold}.");
        }
        else if (building is MilitaryBuilding mil)
        {
            Debug.Log($"[Observer: Статистика] Захист від '{mil.Name}' зріс до +{mil.GetCurrentDefense()}. Залишок казни: {remainingGold}.");
        }
    }

    public void OnBuildingActivated(BaseBuilding building)
    {
        Debug.Log($"[Observer: Статистика] Зафіксовано активність будівлі '{building.Name}' (Рівень {building.Level}).");
    }
}

// Спостерігач 2: Літопис замку (фіксує досягнення при високих рівнях будівель)
public class KingdomChronicleObserver : IBuildingObserver
{
    public void OnBuildingUpgraded(BaseBuilding building, int remainingGold)
    {
        if (building.Level >= 3)
        {
            Debug.Log($"[Observer: Літопис] Видатна подія! '{building.Name}' досягла {building.Level} рівня розвитку!");
        }
    }

    public void OnBuildingActivated(BaseBuilding building) { }
}

// --- ОСНОВНА СИСТЕМА УПРАВЛІННЯ БУДІВЛЯМИ (Завершена бізнес-логіка) ---
public class BuildingUpgradeSystem
{
    public int Gold { get; private set; }

    private List<BaseBuilding> buildings = new List<BaseBuilding>();
    private List<IBuildingObserver> observers = new List<IBuildingObserver>();

    public BuildingUpgradeSystem(int startGold)
    {
        Gold = startGold;
        InitializeBuildings();
    }

    private void InitializeBuildings()
    {
        buildings.Add(new EconomicBuilding("Цитадель", 1, 200, 50));
        buildings.Add(new MilitaryBuilding("Казарми", 1, 150, 20));
        buildings.Add(new EconomicBuilding("Таверна", 1, 100, 35));
        buildings.Add(new MilitaryBuilding("Кузня", 1, 180, 25));
        buildings.Add(new EconomicBuilding("Магічна вежа", 1, 300, 80));
        buildings.Add(new EconomicBuilding("Склад ресурсів", 1, 120, 40));
        buildings.Add(new MilitaryBuilding("Стіни замку", 1, 250, 50));
    }

    // --- Керування підписниками патерну Observer ---
    public void Attach(IBuildingObserver observer)
    {
        if (!observers.Contains(observer))
            observers.Add(observer);
    }

    public void Detach(IBuildingObserver observer)
    {
        observers.Remove(observer);
    }

    private void NotifyUpgraded(BaseBuilding building)
    {
        foreach (var observer in observers)
            observer.OnBuildingUpgraded(building, Gold);
    }

    private void NotifyActivated(BaseBuilding building)
    {
        foreach (var observer in observers)
            observer.OnBuildingActivated(building);
    }

    public void ShowAllBuildings()
    {
        Debug.Log($"--- ПОТОЧНИЙ СТАН БУДІВЕЛЬ | Золото: {Gold} ---");
        for (int i = 0; i < buildings.Count; i++)
        {
            BaseBuilding b = buildings[i];
            Debug.Log($"Будівля [{i}] '{b.Name}' — Рівень: {b.Level} | Вартість апгрейду: {b.BaseCost * b.Level} | Тип: {b.GetType().Name}");
        }
    }

    public void TestBuildingPolymorphism(int index)
    {
        if (index >= 0 && index < buildings.Count)
        {
            buildings[index].ActivateBuilding();
            NotifyActivated(buildings[index]);
        }
    }

    public void UpgradeBuilding(int index)
    {
        if (index < 0 || index >= buildings.Count)
        {
            Debug.Log("[BuildingSystem] Помилка: Немає такої будівлі з цим номером!");
            return;
        }

        BaseBuilding building = buildings[index];
        int cost = building.BaseCost * building.Level;

        if (Gold < cost)
        {
            Debug.Log($"[BuildingSystem] Помилка: Бракує золота для покращення '{building.Name}' (Потрібно {cost}, а у вас {Gold}).");
            return;
        }

        Gold -= cost;
        building.Level++;
        Debug.Log($"[BuildingSystem] УСПІХ! Будівлю '{building.Name}' покращено до {building.Level} рівня! Витрачено {cost} золота. Залишок: {Gold}.");

        // Сповіщаємо всіх спостерігачів про покращення
        NotifyUpgraded(building);
    }

    // Завершена бізнес-логіка: збір прибутку з усіх економічних будівель за хід
    public void CollectIncomeFromBuildings()
    {
        int totalEarned = 0;
        foreach (var eco in buildings.OfType<EconomicBuilding>())
        {
            eco.ActivateBuilding();
            totalEarned += eco.GetCurrentIncome();
            NotifyActivated(eco);
        }

        Gold += totalEarned;
        Debug.Log($"[BuildingSystem] Зібрано прибуток з економічних будівель: +{totalEarned} золота. Поточна казна: {Gold}.");
    }

    // Підрахунок загального бонусу захисту замку
    public int GetTotalCastleDefense()
    {
        return buildings.OfType<MilitaryBuilding>().Sum(m => m.GetCurrentDefense());
    }

    public void SearchBuildingsByName(string keyword)
    {
        Debug.Log($"--- ПОШУК БУДІВЕЛЬ ЗА НАЗВОЮ ('{keyword}') ---");
        var results = buildings.Where(b => b.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase)).ToList();

        foreach (var b in results)
        {
            Debug.Log($"Знайдено: {b.Name} (Рівень: {b.Level})");
        }
    }

    public void SortBuildingsByLevel()
    {
        buildings = buildings.OrderByDescending(b => b.Level).ThenBy(b => b.Name).ToList();
        Debug.Log("[BuildingSystem] Будівлі відсортовано за рівнем (від найвищого)!");
        ShowAllBuildings();
    }

    public string SaveBuildingState()
    {
        string stateData = "";
        foreach (var b in buildings)
        {
            stateData += $"{b.Name}:{b.Level};";
        }
        Debug.Log($"[BuildingSystem] Стан будівель успішно збережено: {stateData}");
        return stateData;
    }

    public void LoadBuildingState(string stateData)
    {
        if (string.IsNullOrEmpty(stateData)) return;

        foreach (string entry in stateData.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = entry.Split(':');
            if (parts.Length != 2) continue;

            var building = buildings.FirstOrDefault(b => b.Name == parts[0]);
            if (building != null && int.TryParse(parts[1], out int level))
            {
                building.Level = level;
            }
        }
        Debug.Log("[BuildingSystem] Рівні будівель успішно відновлено зі збереження!");
    }

    public void CloseSystem()
    {
        observers.Clear();
        Debug.Log("[BuildingSystem] Меню управління будівлями закрито, ресурси звільнено.");
    }
}