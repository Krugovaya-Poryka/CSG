public class MeleeBattleUnit : BattleUnit
{
    public override void PerformAttack(BattleUnit target, System.Action onComplete)
    {
        StartMeleeAttack(target, onComplete);
    }

    public override void PerformAttackAfterCharge(BattleUnit target, System.Action onComplete)
    {
        // Під час підходу вже програвалася атакувальна анімація, тому повторно її не запускаємо.
        StartMeleeAttack(target, onComplete, true);
    }
}
