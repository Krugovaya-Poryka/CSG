using UnityEngine;

[CreateAssetMenu(fileName = "NewUnitData", menuName = "HOMM3/Unit Data")]
public class UnitData : ScriptableObject
{
    public string unitName;

    [Header("Анімації (необов'язково)")]
    public UnitAnimationSet animations; // Якщо задано, перекриває idleSprite/attackSprite

    [Header("Спрайти")]
    public Sprite idleSprite; // Текстура у спокої (запасний варіант без анімацій)
    public Sprite attackSprite; // Текстура під час атаки (запасний варіант без анімацій)
    public Sprite lossSprite; // Текстура на екрані втрат

    [Header("Базові характеристики")]
    public int attack = 5;
    public int defense = 5;
    public int minDamage = 2;
    public int maxDamage = 4;
    public int maxHealth = 10;
    public int speed = 6; // Швидкість визначає і дальність ходу на гексах, і чергу в бою!

    [Header("Особливості")]
    public bool isRanged = false;       // Стрілець
    public bool isFlyer = false;        // Літає (ігнорує перешкоди)
    public int maxShots = 0;            // Кількість пострілів
    public int retaliationsCount = 1;   // Кількість контратак за раунд
}