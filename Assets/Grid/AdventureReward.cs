using UnityEngine;

public class AdventureReward : MapObject
{
    public enum RewardKind { TreasureChest, ArtifactPickup, ManaWell, Shrine, Experience }
    public RewardKind kind;
    public int value = 150;
    [SerializeField] private bool collected;
    public override void Interact(HeroController hero)
    {
        if (collected || !CanUse(hero)) return;
        switch (kind)
        {
            case RewardKind.TreasureChest:
                TeamManager.Instance.GetTeam(hero.teamId).AddResource(ResourceType.Gold, value);
                StrategyHUD.NotifyPickup(hero.teamId, ResourceType.Gold, value); break;
            case RewardKind.ArtifactPickup:
                hero.inventory.AddItem(new Item { itemName = "Wayfarer's blade", slot = EquipmentSlot.Weapon, attackBonus = value });
                StrategyHUD.Notify("Artifact collected. Press H to equip the blade (+" + value + " attack)."); break;
            case RewardKind.ManaWell:
                if (hero.stats.mana >= hero.stats.MaxMana) return;
                hero.stats.mana = hero.stats.MaxMana; StrategyHUD.Notify("Mana restored."); return;
            case RewardKind.Shrine:
                hero.stats.knowledge++; hero.stats.mana = hero.stats.MaxMana;
                StrategyHUD.Notify("Shrine: +1 knowledge and restored mana."); break;
            default:
                hero.experience += value; StrategyHUD.Notify("+" + value + " experience"); break;
        }
        collected = true;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
