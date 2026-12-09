using UnityEngine;

// Isolated overworld fallback: BattleSetup currently has no return/result handoff.
public class NeutralArmy : MapObject
{
    public HeroArmy army;
    public ArmySlot DisplayStack {
        get {
            if(army!=null&&army.slots!=null)foreach(var slot in army.slots)if(slot.unitData!=null&&slot.count>0)return slot;
            return default;
        }
    }
    public string ArmyDescription => DisplayStack.unitData!=null ? DisplayStack.unitData.unitName+" x"+DisplayStack.count : "Neutral army";
    [Min(1)] public int strength = 8;
    [SerializeField] private bool defeated;
    public bool Defeated => defeated;
    public override bool BlocksMovement => true;
    private GridStat Tile => GetComponentInParent<GridStat>();
    private void OnEnable() { if (Tile != null && !defeated) Tile.blockingObject = this; }
    private void OnDisable() { if (Tile != null && Tile.blockingObject == this) Tile.blockingObject = null; }
    public static int HeroStrength(HeroController hero)
    {
        int units = 0;
        if (hero.army != null && hero.army.slots != null)
            foreach (ArmySlot slot in hero.army.slots)
                if (slot.unitData != null) units += Mathf.Max(0, slot.count);
        return units + hero.Attack * 3 + hero.Defense * 2 + hero.experience / 50;
    }
    public override void Interact(HeroController hero)
    {
        if (defeated || !CanUse(hero) || hero.movementPoints < 1) return;
        hero.movementPoints--;
        if (HeroStrength(hero) < strength)
        {
            hero.movementPoints = 0;
            StrategyHUD.Notify("Retreated: strength " + HeroStrength(hero) + " / guard " + strength + ". Equip artifacts or gain experience.");
            return;
        }
        defeated = true;
        hero.experience += strength * 10;
        if (Tile != null && Tile.blockingObject == this) Tile.blockingObject = null;
        StrategyHUD.Notify("Neutral army defeated! +" + strength * 10 + " experience");
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
