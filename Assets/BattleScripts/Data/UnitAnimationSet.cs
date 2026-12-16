using UnityEngine;

[CreateAssetMenu(menuName = "Battle/Unit Animation Set", fileName = "NewUnitAnimations")]
public class UnitAnimationSet : ScriptableObject
{
    [Header("Кадри")]
    public Sprite[] idle;
    public Sprite[] walk;
    public Sprite[] hit;
    public Sprite[] death;

    [Header("Атаки за напрямком цілі")]
    public Sprite[] attack;      // ціль на тому ж ряду (юніт боком)
    public Sprite[] attackUp;    // ціль вище на полі (юніт спиною до глядача)
    public Sprite[] attackDown;  // ціль нижче на полі (юніт обличчям до глядача)

    [Header("Кадрів на секунду")]
    public float idleFps = 6f;
    public float walkFps = 10f;
    public float attackFps = 12f;
    public float hitFps = 12f;
    public float deathFps = 10f;

    [Header("Кадр удару (рахуючи з 0), на якому наноситься шкода")]
    public int attackImpactFrame = 2;
    public int attackUpImpactFrame = 2;
    public int attackDownImpactFrame = 2;

    public Sprite[] GetFrames(UnitAnim anim)
    {
        switch (anim)
        {
            case UnitAnim.Walk: return walk;
            case UnitAnim.Attack: return attack;
            case UnitAnim.AttackUp: return attackUp;
            case UnitAnim.AttackDown: return attackDown;
            case UnitAnim.Hit: return hit;
            case UnitAnim.Death: return death;
            default: return idle;
        }
    }

    public float GetFps(UnitAnim anim)
    {
        switch (anim)
        {
            case UnitAnim.Walk: return walkFps;
            case UnitAnim.Attack:
            case UnitAnim.AttackUp:
            case UnitAnim.AttackDown: return attackFps;
            case UnitAnim.Hit: return hitFps;
            case UnitAnim.Death: return deathFps;
            default: return idleFps;
        }
    }

    public int GetImpactFrame(UnitAnim anim)
    {
        switch (anim)
        {
            case UnitAnim.AttackUp: return attackUpImpactFrame;
            case UnitAnim.AttackDown: return attackDownImpactFrame;
            default: return attackImpactFrame;
        }
    }
}