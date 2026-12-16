using UnityEngine;

public class BattleSetup : MonoBehaviour
{
    public HexGridManager gridManager;
    public TurnManager turnManager;
    public GameObject unitPrefab;
    public AIManager.AIDifficulty aiDifficulty;

    [Header("Battle armies")]
    public HeroArmy playerHero;
    public HeroArmy enemyHero;


    private void Start()
    {
        Debug.Log("--- BattleSetup Start ---");

        if (BattleSession.Active)
        {
            playerHero =
                BattleSession.AttackerArmy;

            enemyHero =
                BattleSession.DefenderArmy;
        }

        if (playerHero == null ||
            enemyHero == null)
        {
            Debug.LogError(
                "BattleSetup: armies are missing."
            );

            return;
        }

        if (gridManager == null)
        {
            Debug.LogError(
                "BattleSetup: GridManager is missing."
            );

            return;
        }

        if (unitPrefab == null)
        {
            Debug.LogError(
                "BattleSetup: UnitPrefab is missing."
            );

            return;
        }

        InitializeBattle(
            playerHero,
            enemyHero
        );
    }


    public void InitializeBattle(
        HeroArmy attacker,
        HeroArmy defender)
    {
        Debug.Log(
            "BattleSetup: spawning armies."
        );

        SpawnArmy(
            attacker,
            0,
            0
        );

        SpawnArmy(
            defender,
            1,
            gridManager.columns - 1
        );

        if (turnManager != null)
        {
            turnManager.playerHeroName =
                attacker != null
                    ? attacker.heroName
                    : "Hero";

            turnManager.StartBattle();
        }
    }


    private void SpawnArmy(
        HeroArmy army,
        int teamId,
        int targetColumn)
    {
        if (army == null ||
            army.slots == null)
        {
            Debug.LogError(
                "BattleSetup: army or slots are null."
            );

            return;
        }

        int[] startRows =
        {
            10,
            8,
            6,
            5,
            4,
            2,
            0
        };

        Debug.Log(
            "Spawning army for " +
            army.heroName +
            " Team " +
            teamId
        );

        for (int i = 0;
             i < army.slots.Length;
             i++)
        {
            if (i >= startRows.Length)
                break;

            ArmySlot slot =
                army.slots[i];

            if (slot.unitData == null)
                continue;

            if (slot.count <= 0)
                continue;

            int row =
                startRows[i];

            if (gridManager.gridArray == null)
            {
                Debug.LogError(
                    "BattleSetup: gridArray is null."
                );

                return;
            }

            if (targetColumn < 0 ||
                targetColumn >= gridManager.columns)
            {
                continue;
            }

            if (row < 0 ||
                row >= gridManager.rows)
            {
                continue;
            }

            GameObject hex =
                gridManager.gridArray[
                    targetColumn,
                    row
                ];

            if (hex == null)
                continue;

            Vector3 spawnPos =
                hex.transform.position;

            GameObject unitObj =
                Instantiate(
                    unitPrefab,
                    spawnPos,
                    Quaternion.identity
                );

            BattleUnit templateUnit =
                unitObj.GetComponent<BattleUnit>();

            GameObject savedDamageText =
                templateUnit != null
                    ? templateUnit.damageTextPrefab
                    : null;

            SpriteRenderer savedSprite =
                templateUnit != null
                    ? templateUnit.unitSprite
                    : null;

            Transform savedTexture =
                templateUnit != null
                    ? templateUnit.textureChild
                    : null;

            TMPro.TMP_Text savedStackText =
                templateUnit != null
                    ? templateUnit.stackText
                    : null;

            UnityEngine.UI.Image savedStackBg =
                templateUnit != null
                    ? templateUnit.stackBgImage
                    : null;

            Color savedPlayerColor =
                templateUnit != null
                    ? templateUnit.playerColor
                    : new Color(
                        24f / 255f,
                        113f / 255f,
                        202f / 255f,
                        1f
                    );

            Color savedEnemyColor =
                templateUnit != null
                    ? templateUnit.enemyColor
                    : new Color(
                        195f / 255f,
                        19f / 255f,
                        19f / 255f,
                        1f
                    );

            if (templateUnit != null)
            {
                Destroy(templateUnit);
            }

            BattleUnit bUnit;

            if (slot.unitData.isRanged)
            {
                bUnit =
                    unitObj.AddComponent<
                        RangedBattleUnit>();
            }
            else
            {
                bUnit =
                    unitObj.AddComponent<
                        MeleeBattleUnit>();
            }

            bUnit.damageTextPrefab =
                savedDamageText;

            bUnit.unitSprite =
                savedSprite;

            bUnit.textureChild =
                savedTexture;

            bUnit.stackText =
                savedStackText;

            bUnit.stackBgImage =
                savedStackBg;

            bUnit.playerColor =
                savedPlayerColor;

            bUnit.enemyColor =
                savedEnemyColor;

            bUnit.Init(
                slot.unitData,
                slot.count,
                teamId
            );

            bUnit.hexCoords =
                new Vector2Int(
                    targetColumn,
                    row
                );


            BattleArmyBinding binding =
                unitObj.AddComponent<
                    BattleArmyBinding>();

            binding.sourceArmy =
                army;

            binding.sourceSlotIndex =
                i;


            HeroController sourceHero =
                null;

            if (BattleSession.Active)
            {
                if (teamId == 0)
                {
                    sourceHero =
                        BattleSession.AttackerHero;
                }
                else
                {
                    sourceHero =
                        BattleSession.DefenderHero;
                }
            }

            if (sourceHero != null)
            {
                BattleHeroBonus bonus =
                    unitObj.AddComponent<
                        BattleHeroBonus>();

                bonus.attack =
                    sourceHero.Attack;

                bonus.defense =
                    sourceHero.Defense;
            }


            if (teamId == 1)
            {
                bUnit.FaceTarget(bUnit.transform.position + Vector3.left);

                AIUnit ai = unitObj.GetComponent<AIUnit>();
                if (ai == null) ai = unitObj.AddComponent<AIUnit>();

                ai.BindBattleUnit(bUnit);
                ai.Initialize(slot.unitData.unitName, aiDifficulty);
                ai.SetOwner(army.heroName);
            }


            if (turnManager != null)
            {
                turnManager.allUnits.Add(
                    bUnit
                );
            }
        }
    }
}