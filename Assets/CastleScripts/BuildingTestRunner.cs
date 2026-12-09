using UnityEngine;

public class BuildingTestRunner : MonoBehaviour
{
    private void Start()
    {
        Debug.Log("=== ТЕСТУВАННЯ ЛР№4: СИСТЕМА БУДІВЕЛЬ ===");

        // 1. Створюємо систему будівель із 1500 золота та підключаємо спостерігачів (Observer)
        BuildingUpgradeSystem buildingSystem = new BuildingUpgradeSystem(1500);
        CastleStatsObserver statsObserver = new CastleStatsObserver();
        KingdomChronicleObserver chronicleObserver = new KingdomChronicleObserver();

        buildingSystem.Attach(statsObserver);
        buildingSystem.Attach(chronicleObserver);

        // 2. Виводимо початковий стан
        buildingSystem.ShowAllBuildings();

        // 3. ДЕМОНСТРАЦІЯ ПОЛІМОРФІЗМУ
        Debug.Log("\n--- ПЕРЕВІРКА ПОЛІМОРФІЗМУ БУДІВЕЛЬ ---");
        buildingSystem.TestBuildingPolymorphism(0); // Цитадель (EconomicBuilding)
        buildingSystem.TestBuildingPolymorphism(1); // Казарми (MilitaryBuilding)

        // 4. ПОКРАЩЕННЯ БУДІВЕЛЬ ТА РОБОТА СПОСТЕРІГАЧІВ
        Debug.Log("\n--- ПОКРАЩЕННЯ БУДІВЛІ (Спрацьовує Observer) ---");
        buildingSystem.UpgradeBuilding(0); // Цитадель -> 2 рівень
        buildingSystem.UpgradeBuilding(0); // Цитадель -> 3 рівень (спрацює спостерігач літопису)
        buildingSystem.UpgradeBuilding(1); // Казарми -> 2 рівень

        // 5. ЗАВЕРШЕНА БІЗНЕС-ЛОГІКА: ЗБІР ПРИБУТКУ ТА ОБОРОНА
        Debug.Log("\n--- ЗБІР ПРИБУТКУ ТА ПІДРАХУНОК ОБОРОНИ ---");
        buildingSystem.CollectIncomeFromBuildings();
        Debug.Log($"Загальний бонус захисту замку: +{buildingSystem.GetTotalCastleDefense()}");

        // 6. ДЕМОНСТРАЦІЯ СОРТУВАННЯ
        Debug.Log("\n--- ПЕРЕВІРКА СОРТУВАННЯ ---");
        buildingSystem.SortBuildingsByLevel();

        // 7. ДЕМОНСТРАЦІЯ ПОШУКУ
        Debug.Log("\n--- ПЕРЕВІРКА ПОШУКУ ---");
        buildingSystem.SearchBuildingsByName("Магічна");

        // 8. ЗБЕРЕЖЕННЯ ТА ВІДНОВЛЕННЯ ДАНИХ
        Debug.Log("\n--- ПЕРЕВІРКА ЗБЕРЕЖЕННЯ ТА ВІДНОВЛЕННЯ СТАНУ ---");
        string savedState = buildingSystem.SaveBuildingState();
        buildingSystem.LoadBuildingState(savedState);

        // 9. Закриття системи
        buildingSystem.CloseSystem();
        buildingSystem = null;
    }
}