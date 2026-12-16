public class MeleeBattleUnit : BattleUnit
{
    public override void PerformAttack(BattleUnit target, System.Action onComplete)
    {
        StartMeleeAttack(target, onComplete);
    }
}