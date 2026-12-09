using UnityEngine;

// БАЗОВИЙ АБСТРАКТНИЙ КЛАС (Наслідування)
public abstract class MagicalScroll
{
    public virtual string Name { get; set; }
    public virtual int Price { get; set; }
    public virtual int Stock { get; set; }

    protected MagicalScroll(string name, int price, int stock)
    {
        Name = name;
        Price = price;
        Stock = stock;
    }

    // Віртуальний поліморфний метод
    public virtual void UseEffect()
    {
        Debug.Log($"[Scroll] Використано базовий магічний свиток: {Name}");
    }

    // Створення одиничної копії свитка при купівлі в інвентар
    public abstract MagicalScroll CloneSingle();
}

// ПОХІДНИЙ КЛАС 1: Бойовий свиток
public class CombatScroll : MagicalScroll
{
    public int Damage { get; set; }

    public CombatScroll(string name, int price, int stock, int damage)
        : base(name, price, stock)
    {
        Damage = damage;
    }

    public override void UseEffect()
    {
        Debug.Log($"[CombatScroll] БУХ! Свиток '{Name}' завдає {Damage} одиниць магічної шкоди ворогу!");
    }

    public override MagicalScroll CloneSingle()
    {
        return new CombatScroll(Name, Price, 1, Damage);
    }
}

// ПОХІДНИЙ КЛАС 2: Свиток підтримки
public class SupportScroll : MagicalScroll
{
    public int PowerBonus { get; set; }

    public SupportScroll(string name, int price, int stock, int powerBonus)
        : base(name, price, stock)
    {
        PowerBonus = powerBonus;
    }

    public override void UseEffect()
    {
        Debug.Log($"[SupportScroll] Сяйво! Свиток '{Name}' відновлює/збільшує параметр на {PowerBonus} од.!");
    }

    public override MagicalScroll CloneSingle()
    {
        return new SupportScroll(Name, Price, 1, PowerBonus);
    }
}

// =========================================================================
// ПАТЕРН ПРОЄКТУВАННЯ (ЛР№4): ДЕКОРАТОР (Decorator)
// Дозволяє динамічно накладати зачарування на будь-який свиток
// =========================================================================
public abstract class ScrollDecorator : MagicalScroll
{
    protected MagicalScroll wrappedScroll;

    protected ScrollDecorator(MagicalScroll scroll)
        : base(scroll.Name, scroll.Price, scroll.Stock)
    {
        wrappedScroll = scroll;
    }

    public override string Name
    {
        get => wrappedScroll.Name;
        set { if (wrappedScroll != null) wrappedScroll.Name = value; }
    }

    public override int Price
    {
        get => wrappedScroll.Price;
        set { if (wrappedScroll != null) wrappedScroll.Price = value; }
    }

    public override int Stock
    {
        get => wrappedScroll.Stock;
        set { if (wrappedScroll != null) wrappedScroll.Stock = value; }
    }

    public override void UseEffect()
    {
        wrappedScroll.UseEffect();
    }
}

// Конкретний декоратор 1: Посилення магії (+50 до ціни та бонусний резонанс)
public class EmpoweredScrollDecorator : ScrollDecorator
{
    public EmpoweredScrollDecorator(MagicalScroll scroll) : base(scroll) { }

    public override string Name => $"{wrappedScroll.Name} [Посилений]";
    public override int Price => wrappedScroll.Price + 50;

    public override void UseEffect()
    {
        wrappedScroll.UseEffect();
        Debug.Log($"[Decorator: Посилення] Магічний резонанс підсилює ефект '{wrappedScroll.Name}' на +50%!");
    }

    public override MagicalScroll CloneSingle()
    {
        return new EmpoweredScrollDecorator(wrappedScroll.CloneSingle());
    }
}

// Конкретний декоратор 2: Подвійне читання (+100 до ціни, спрацьовує двічі)
public class DoubleCastScrollDecorator : ScrollDecorator
{
    public DoubleCastScrollDecorator(MagicalScroll scroll) : base(scroll) { }

    public override string Name => $"{wrappedScroll.Name} [Подвійне читання]";
    public override int Price => wrappedScroll.Price + 100;

    public override void UseEffect()
    {
        Debug.Log("[Decorator: Подвійне читання] Активація першого заряду:");
        wrappedScroll.UseEffect();
        Debug.Log("[Decorator: Подвійне читання] Активація другого заряду:");
        wrappedScroll.UseEffect();
    }

    public override MagicalScroll CloneSingle()
    {
        return new DoubleCastScrollDecorator(wrappedScroll.CloneSingle());
    }
}