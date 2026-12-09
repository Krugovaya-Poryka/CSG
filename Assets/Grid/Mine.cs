using UnityEngine;

public class Mine : TeamOwnedObject
{
    public ResourceType resourceType = ResourceType.Gold;
    [Min(1)] public int income = 250;
    private void Start()
    {
        TeamManager.EnsureExists();
        if (TeamManager.Instance != null)
            TeamManager.Instance.RegisterMine(this);
    }

    private void OnDestroy()
    {
        if (TeamManager.Instance != null)
            TeamManager.Instance.UnregisterMine(this);
    }

    public override void Interact(HeroController hero)
    {
        if (!CanUse(hero))
            return;

        TeamManager.EnsureExists();
        bool captured = teamId != hero.teamId;
        teamId = hero.teamId;
        if (TeamManager.Instance != null)
            TeamManager.Instance.RegisterMine(this);

        OwnershipMarker.Set(gameObject, teamId);
        if (captured) StrategyHUD.Notify("Captured " + resourceType + " mine: +" + income + " each turn");
        Debug.Log(captured ? "Mine.Interact: Mine captured!" : "Mine.Interact: Visited own mine", this);
    }
}
