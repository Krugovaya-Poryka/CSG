using UnityEngine;

public abstract class MapObject : MonoBehaviour
{
    public Vector2Int gridPosition;
    public NeutralArmy guard;
    public virtual bool BlocksMovement => false;
    public bool IsGuarded => guard != null && !guard.Defeated;
    public bool InReach(HeroController hero)
    {
        if (hero == null || hero.grid == null || !hero.CanAct) return false;
        GridStat target = hero.grid.GetTile(gridPosition.x, gridPosition.y);
        GridStat from = hero.grid.GetTile(hero.gridX, hero.gridY);
        if (target == null || from == null) return false;
        if(GetComponent<MapObjectiveFootprint>()!=null)return from==target;
        if (from == target) return !BlocksMovement;
        return hero.grid.GetNeighbours(target).Contains(from);
    }
    protected bool CanUse(HeroController hero)
    {
        if (!InReach(hero)) return false;
        if (IsGuarded) { StrategyHUD.Notify("Defeat the nearby guard first."); return false; }
        return true;
    }
    public abstract void Interact(HeroController hero);
}
