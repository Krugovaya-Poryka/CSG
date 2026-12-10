using UnityEngine;

public class NeutralArmy : MapObject
{
    public HeroArmy army;

    [SerializeField]
    private bool defeated;

    public bool Defeated => defeated;

    public override bool BlocksMovement => true;


    public ArmySlot DisplayStack
    {
        get
        {
            if (army == null ||
                army.slots == null)
            {
                return default;
            }

            foreach (ArmySlot slot in army.slots)
            {
                if (slot.unitData != null &&
                    slot.count > 0)
                {
                    return slot;
                }
            }

            return default;
        }
    }


    public string ArmyDescription
    {
        get
        {
            ArmySlot slot =
                DisplayStack;

            if (slot.unitData == null)
                return "Neutral army";

            return slot.unitData.unitName +
                   " x" +
                   slot.count;
        }
    }


    private GridStat Tile =>
        GetComponentInParent<GridStat>();


    private void OnEnable()
    {
        if (Tile != null &&
            !defeated)
        {
            Tile.blockingObject = this;
        }
    }


    private void OnDisable()
    {
        if (Tile != null &&
            Tile.blockingObject == this)
        {
            Tile.blockingObject = null;
        }
    }


    public override void Interact(
        HeroController hero)
    {
        if (defeated)
            return;

        if (hero == null)
            return;

        if (!CanUse(hero))
            return;

        if (hero.movementPoints < 1)
            return;

        if (hero.army == null)
        {
            StrategyHUD.Notify(
                "Hero has no army."
            );
            return;
        }

        if (!HasLivingUnits(hero.army))
        {
            StrategyHUD.Notify(
                "Hero has no creatures."
            );
            return;
        }

        if (army == null ||
            !HasLivingUnits(army))
        {
            MarkDefeated();
            return;
        }

        hero.movementPoints--;

        StrategyHUD.Notify(
            "Battle started: " +
            hero.army.heroName +
            " vs " +
            ArmyDescription
        );

        BattleSession.StartNeutralBattle(
            hero,
            this
        );
    }


    private bool HasLivingUnits(
        HeroArmy targetArmy)
    {
        if (targetArmy == null ||
            targetArmy.slots == null)
        {
            return false;
        }

        foreach (ArmySlot slot in targetArmy.slots)
        {
            if (slot.unitData != null &&
                slot.count > 0)
            {
                return true;
            }
        }

        return false;
    }


    public void MarkDefeated()
    {
        if (defeated)
            return;

        defeated = true;

        GridStat tile =
            Tile;

        if (tile != null &&
            tile.blockingObject == this)
        {
            tile.blockingObject = null;
        }

        StrategyHUD.Notify(
            "Neutral army defeated."
        );

        gameObject.SetActive(false);

        Destroy(gameObject);
    }
}