using UnityEngine;

public class ScrollTestRunner : MonoBehaviour
{
    private void Start()
    {
        Debug.Log("=== ТЕСТУВАННЯ ЛР№4: МАГАЗИН СВИТКІВ (ПАТЕРН ДЕКОРАТОР) ===");

        // 1. Створюємо магазин із поліморфною колекцією List<MagicalScroll> та 1000 золота
        ScrollShopSystem scrollShop = new ScrollShopSystem(1000);

        // 2. Виводимо початковий каталог (з урахуванням спадкування класів)
        scrollShop.ShowCatalog();

        // 3. ДЕМОНСТРАЦІЯ ПОЛІМОРФІЗМУ
        Debug.Log("\n--- ПЕРЕВІРКА ПОЛІМОРФІЗМУ ---");
        scrollShop.TestScrollPolymorphism(0); // Бойовий свиток ("Вогняна куля")
        scrollShop.TestScrollPolymorphism(1); // Свиток підтримки ("Зцілення")

        // 4. ДЕМОНСТРАЦІЯ СОРТУВАННЯ
        Debug.Log("\n--- ПЕРЕВІРКА СОРТУВАННЯ ЗА ЦІНОЮ ---");
        scrollShop.SortScrollsByPrice();

        // 5. ДЕМОНСТРАЦІЯ ПОШУКУ
        Debug.Log("\n--- ПЕРЕВІРКА ПОШУКУ (дешевші за 200 золота) ---");
        scrollShop.SearchScrollsByMaxPrice(200);

        // 6. КУПІВЛЯ СВИТКІВ В ІНВЕНТАР
        Debug.Log("\n--- КУПІВЛЯ СВИТКІВ ---");
        scrollShop.BuyScroll(0); // Купуємо "Зцілення" (100 золота)
        scrollShop.BuyScroll(1); // Купуємо "Вогняна куля" (150 золота)
        scrollShop.ShowInventory();

        // 7. ДЕМОНСТРАЦІЯ ПАТЕРНУ ДЕКОРАТОР (зачарування купленого свитка)
        Debug.Log("\n--- ЗАЧАРУВАННЯ СВИТКА (ПАТЕРН ДЕКОРАТОР) ---");
        scrollShop.EnchantPurchasedScroll(1, false); // Накладаємо [Посилений] (+50 золота)
        scrollShop.EnchantPurchasedScroll(1, true);  // Накладаємо [Подвійне читання] (+100 золота)
        scrollShop.ShowInventory();

        // 8. ВИКОРИСТАННЯ ЗАЧАРОВАНОГО СВИТКА З ІНВЕНТАРЯ
        Debug.Log("\n--- ВИКОРИСТАННЯ ЗАЧАРОВАНОГО СВИТКА ---");
        scrollShop.UsePurchasedScroll(1);
        scrollShop.ShowInventory();

        // 9. ЗБЕРЕЖЕННЯ ТА ВІДНОВЛЕННЯ ДАНИХ
        Debug.Log("\n--- ПЕРЕВІРКА ЗБЕРЕЖЕННЯ ТА ВІДНОВЛЕННЯ СТАНУ ---");
        string savedState = scrollShop.SaveShopState();
        scrollShop.LoadShopState(savedState);

        // 10. Завершення роботи
        scrollShop.CloseShop();
        scrollShop = null;
    }
}