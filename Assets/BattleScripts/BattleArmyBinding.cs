using UnityEngine;

public class BattleArmyBinding : MonoBehaviour
{
    public HeroArmy sourceArmy;
    public int sourceSlotIndex;

    public void SaveResult(BattleUnit battleUnit)
    {
        if (sourceArmy == null)
        {
            Debug.LogWarning(
                "BattleArmyBinding: sourceArmy is null.",
                this
            );
            return;
        }

        if (sourceArmy.slots == null)
        {
            Debug.LogWarning(
                "BattleArmyBinding: sourceArmy.slots is null.",
                this
            );
            return;
        }

        if (battleUnit == null)
        {
            Debug.LogWarning(
                "BattleArmyBinding: battleUnit is null.",
                this
            );
            return;
        }

        if (sourceSlotIndex < 0 ||
            sourceSlotIndex >= sourceArmy.slots.Length)
        {
            Debug.LogWarning(
                "BattleArmyBinding: invalid sourceSlotIndex: " +
                sourceSlotIndex,
                this
            );
            return;
        }

        ArmySlot slot =
            sourceArmy.slots[sourceSlotIndex];

        slot.count =
            Mathf.Max(
                0,
                battleUnit.stackSize
            );

        sourceArmy.slots[sourceSlotIndex] =
            slot;

        Debug.Log(
            "BattleArmyBinding: saved slot " +
            sourceSlotIndex +
            ", survivors: " +
            slot.count
        );
    }
}