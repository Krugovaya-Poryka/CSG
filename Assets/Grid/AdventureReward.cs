using UnityEngine;

public class AdventureReward : MapObject
{
    public enum RewardKind { TreasureChest, ArtifactPickup, ManaWell, Shrine, Experience, ResourceCache }
    public RewardKind kind;
    public int value = 150;
    public ResourceType resourceType = ResourceType.Mercury;
    [SerializeField] private bool collected;
    [SerializeField] private GridStat tile;
    public bool IsMapPickup => GetComponent<MapObjectiveFootprint>()==null&&(kind==RewardKind.ArtifactPickup||kind==RewardKind.Experience);
    public override bool BlocksMovement => IsMapPickup;
    public void BindPickup(){
        if(!IsMapPickup||collected)return;tile=GetComponentInParent<GridStat>();
        if(tile!=null){tile.pickup=this;tile.blockingObject=this;gridPosition=new Vector2Int(tile.x,tile.y);}
    }
    private void OnEnable(){BindPickup();}
    private void Start(){BindPickup();}
    private void OnDisable(){ReleasePickup();}
    private void ReleasePickup(){if(tile!=null){if(tile.pickup==this)tile.pickup=null;if(tile.blockingObject==this)tile.blockingObject=null;}}
    public override void Interact(HeroController hero)
    {
        if (collected || !CanUse(hero)) return;
        switch (kind)
        {
            case RewardKind.ResourceCache:
                TeamManager.Instance.GetTeam(hero.teamId).AddResource(resourceType,value);
                StrategyHUD.NotifyPickup(hero.teamId,resourceType,value);break;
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
        ReleasePickup();
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
