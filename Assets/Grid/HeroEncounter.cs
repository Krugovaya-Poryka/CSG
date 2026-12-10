using UnityEngine;

public class HeroEncounter : MapObject
{
    private HeroController owner;

    [SerializeField]
    private GridStat tile;


    public override bool BlocksMovement =>
        true;


    private void Awake()
    {
        owner =
            GetComponent<HeroController>();
    }


    public void BindPosition()
    {
        if (owner == null ||
            owner.grid == null)
        {
            return;
        }

        if (tile != null &&
            tile.blockingObject == this)
        {
            tile.blockingObject = null;
        }

        gridPosition =
            new Vector2Int(
                owner.gridX,
                owner.gridY
            );

        tile =
            owner.grid.GetTile(
                gridPosition.x,
                gridPosition.y
            );

        if (tile != null)
            tile.blockingObject = this;
    }


    private void OnEnable()
    {
        if (owner == null)
        {
            owner =
                GetComponent<HeroController>();
        }

        BindPosition();
    }


    private void OnDisable()
    {
        if (tile != null &&
            tile.blockingObject == this)
        {
            tile.blockingObject = null;
        }
    }


    public override void Interact(
        HeroController hero)
    {
        if (owner == null ||
            hero == null)
        {
            return;
        }

        if (hero == owner)
            return;

        if (hero.teamId ==
            owner.teamId)
        {
            return;
        }

        if (!CanUse(hero))
            return;

        if (hero.movementPoints < 1)
            return;

        if (hero.army == null ||
            owner.army == null)
        {
            StrategyHUD.Notify(
                "One of the heroes has no army."
            );
            return;
        }

        hero.movementPoints--;

        StrategyHUD.Notify(
            "Battle: Team " +
            hero.teamId +
            " vs Team " +
            owner.teamId
        );

        BattleSession.StartHeroBattle(
            hero,
            owner
        );
    }
}