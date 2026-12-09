using UnityEngine;

public class RecruitmentTestRunner : MonoBehaviour
{
    private void Start()
    {
        Debug.Log("=== ТЕСТУВАННЯ ЛР№4: СИСТЕМА НАЙМУ (ПАТЕРН АБСТРАКТНА ФАБРИКА) ===");

        // 1. Створюємо систему найму із 2500 золота та передаємо фабрику фракції Замок
        RecruitmentSystem recruitment = new RecruitmentSystem(2500, new CastleRecruitFactory());

        // 2. Виводимо початковий каталог Замку
        recruitment.ShowCatalog();

        // 3. ДЕМОНСТРАЦІЯ ПОЛІМОРФІЗМУ
        Debug.Log("\n--- ПЕРЕВІРКА ПОЛІМОРФІЗМУ НАЙМУ ---");
        recruitment.TestRecruitPolymorphism(0); // Мечник (TroopUnit)
        recruitment.TestRecruitPolymorphism(2); // Герой Артур (HeroUnit)

        // 4. ВИКОНАННЯ НАЙМУ ТА ПЕРЕВІРКА АРМІЇ
        Debug.Log("\n--- ВИКОНАННЯ НАЙМУ ---");
        recruitment.HireTroops(0, 3); // Найм 3 мечників (індекс 0)
        recruitment.HireHero(2);      // Найм героя Артура (індекс 2)
        recruitment.ShowHiredArmy();
        recruitment.ActivateHiredArmy();

        // 5. РОЗПУСК ЧАСТИНИ ВІЙСЬК (завершена бізнес-логіка)
        Debug.Log("\n--- РОЗПУСК ВІЙСЬК ---");
        recruitment.DismissTroops("Мечник", 1);
        recruitment.ShowHiredArmy();

        // 6. СОРТУВАННЯ ТА ПОШУК
        Debug.Log("\n--- ПЕРЕВІРКА СОРТУВАННЯ ЗА ЦІНОЮ ---");
        recruitment.SortRecruitsByPrice();

        Debug.Log("\n--- ПЕРЕВІРКА ПОШУКУ (до 200 золота) ---");
        recruitment.SearchRecruitsByMaxPrice(200);

        // 7. ЗБЕРЕЖЕННЯ ТА ВІДНОВЛЕННЯ ДАНИХ
        Debug.Log("\n--- ПЕРЕВІРКА ЗБЕРЕЖЕННЯ ТА ЗАВАНТАЖЕННЯ СТАНУ ---");
        string savedState = recruitment.SaveRecruitmentState();
        recruitment.LoadRecruitmentState(savedState);

        // 8. ДЕМОНСТРАЦІЯ ПАТЕРНУ АБСТРАКТНА ФАБРИКА (підміна фракції на льоту)
        Debug.Log("\n--- ПЕРЕМИКАННЯ ФРАКЦІЇ ЧЕРЕЗ АБСТРАКТНУ ФАБРИКУ ---");
        recruitment.SetFactionFactory(new InfernoRecruitFactory());
        recruitment.ShowCatalog();

        // 9. Закриття системи
        recruitment.CloseRecruitment();
        recruitment = null;
    }
}