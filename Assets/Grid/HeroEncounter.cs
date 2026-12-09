using UnityEngine;

// Uses the same explicit MapObject interaction as neutral encounters.
public class HeroEncounter : MapObject
{
    private HeroController owner;
    [SerializeField] private GridStat tile;
    public override bool BlocksMovement => true;
    private void Awake() { owner = GetComponent<HeroController>(); }
    public void BindPosition()
    {
        if (owner == null || owner.grid == null) return;
        if (tile != null && tile.blockingObject == this) tile.blockingObject = null;
        gridPosition = new Vector2Int(owner.gridX, owner.gridY);
        tile = owner.grid.GetTile(gridPosition.x, gridPosition.y);
        if (tile != null) tile.blockingObject = this;
    }
    private void OnDisable() { if (tile != null && tile.blockingObject == this) tile.blockingObject = null; }
    private void OnEnable() { if (owner == null) owner = GetComponent<HeroController>(); BindPosition(); }
    public override void Interact(HeroController hero)
    {
        if (owner == null || hero == owner || hero.teamId == owner.teamId || !CanUse(hero) || hero.movementPoints < 1) return;
        hero.movementPoints--;
        bool won = NeutralArmy.HeroStrength(hero) >= NeutralArmy.HeroStrength(owner);
        HeroController loser = won ? owner : hero;
        HeroController winner = won ? hero : owner;
        winner.experience += 100;
        loser.CancelPreview();
        if (HeroSelectionManager.Instance.selectedHero == loser) HeroSelectionManager.Instance.SelectHero(null);
        TeamManager.Instance.UnregisterHero(loser);
        loser.gameObject.SetActive(false);
        Destroy(loser.gameObject);
        StrategyHUD.Notify("Team " + winner.teamId + " won the hero encounter.");
        TeamManager.Instance.CheckVictory();
    }
}
