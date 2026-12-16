using System.Collections;

public class RangedBattleUnit : BattleUnit
{
    // Стрілець у ближньому бою (атака і контратака) завдає половину шкоди
    protected override bool HasMeleePenalty => true;

    public override bool CanAttackWithoutMoving(BattleUnit target, int distance, bool isBlockedByEnemy)
    {
        // Може атакувати без руху, якщо ворог упритул
        // АБО якщо є патрони і юніт не заблокований ворогом упритул
        if (distance == 1) return true;

        return currentShots > 0 && !isBlockedByEnemy;
    }

    public override void PerformAttack(BattleUnit target, System.Action onComplete)
    {
        bool isAdjacent = HexUtils.GetHexDistance(hexCoords, target.hexCoords) == 1;

        if (currentShots > 0 && !isAdjacent)
        {
            StartCoroutine(RangedAttackRoutine(target, onComplete));
        }
        else
        {
            StartMeleeAttack(target, onComplete);
        }
    }

    // Постріл: без штрафу і без контратаки
    private IEnumerator RangedAttackRoutine(BattleUnit target, System.Action onComplete)
    {
        currentShots--;
        yield return AttackRoutine(target, false, false);
        onComplete?.Invoke();
    }
}