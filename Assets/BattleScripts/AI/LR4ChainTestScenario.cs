using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ЛР4: автоматизований тест патерну Chain of Responsibility
/// (усі 4 ланки, динамічна перебудова ланцюжка, ізоляція журналів гравців).
/// </summary>
public class LR4ChainTestScenario : MonoBehaviour
{
    private int passed = 0;
    private int failed = 0;

    private void Start()
    {
        Debug.Log("=== LR4: Chain of Responsibility Test Start ===");

        AIManager manager = AIManager.Instance;
        AIPlayer bot = manager.CreatePlayer("Bot_LR4", AIManager.AIDifficulty.Normal, new FocusFireStrategy());
        AIUnit hero = bot.CreateUnit("Knight_AI", Vector3.zero);

        var enemies = new List<TargetCandidate>
        {
            new TargetCandidate(null, "Skeleton", distance: 2, power: 40, isRanged: false),
            new TargetCandidate(null, "Marksman", distance: 5, power: 25, isRanged: true)
        };

        // Кейс 1: Відступ (ratio = 0.1)
        var ctxCritical = new AIDecisionContext(
            bot.Name, hero.UnitName, hero.Difficulty, hero.Strategy,
            myPower: 10, enemyPower: 100,
            canRecruit: true, availableGold: 500, unitCost: 100,
            targets: enemies
        );
        var res1 = manager.EvaluateDecision(1, ctxCritical);
        Check("Case 1 (Retreat)", res1 != null && res1.ActionType == AIActionType.Retreat);

        // Кейс 2: Найм (ratio = 0.86, є золото -> 450 / 100 = 4 юніти)
        var res2 = manager.EvaluateDecision(2, new AIDecisionContext(
            bot.Name, hero.UnitName, hero.Difficulty, hero.Strategy,
            myPower: 60, enemyPower: 70,
            canRecruit: true, availableGold: 450, unitCost: 100,
            targets: enemies
        ));
        Check("Case 2 (Recruit 4 units)", res2 != null && res2.ActionType == AIActionType.Recruit && res2.RecruitCount == 4);

        // Кейс 3: Бій (FocusFireStrategy має обрати стрільця Marksman)
        var res3 = manager.EvaluateDecision(3, new AIDecisionContext(
            bot.Name, hero.UnitName, hero.Difficulty, hero.Strategy,
            myPower: 120, enemyPower: 65,
            canRecruit: false, availableGold: 0, unitCost: 100,
            targets: enemies
        ));
        Check("Case 3 (Combat -> Marksman)", res3 != null && res3.ActionType == AIActionType.Attack && res3.SelectedTarget?.Name == "Marksman");

        // Кейс 4: Дослідження / очікування (немає ворогів і найму)
        var res4 = manager.EvaluateDecision(4, new AIDecisionContext(
            bot.Name, hero.UnitName, hero.Difficulty, hero.Strategy,
            myPower: 120, enemyPower: 0,
            canRecruit: false, availableGold: 50, unitCost: 100,
            targets: new List<TargetCandidate>()
        ));
        Check("Case 4 (ExploreOrWait)", res4 != null && res4.ActionType == AIActionType.ExploreOrWait);

        // Кейс 5: Динамічна зміна ланцюжка (режим «Берсерк» без відступу та найму)
        var berserkChain = new CombatDecisionHandler();
        berserkChain.SetNext(new ExploreOrWaitHandler());
        manager.SetDecisionChain(berserkChain);

        var res5 = manager.EvaluateDecision(5, ctxCritical);
        Check("Case 5 (Dynamic chain: Berserk attacks instead of Retreat)",
            res5 != null && res5.ActionType == AIActionType.Attack && res5.SelectedTarget?.Name == "Marksman");

        manager.SetDecisionChain(null);

        // Кейс 6: Колізія однакових імен юнітів у різних гравців
        AIPlayer enemyBot = manager.CreatePlayer("Bot_LR4_Enemy", AIManager.AIDifficulty.Hard, new AggressiveStrategy());
        AIUnit enemyHero = enemyBot.CreateUnit("Knight_AI", Vector3.one);

        manager.EvaluateDecision(1, new AIDecisionContext(
            enemyBot.Name, enemyHero.UnitName, enemyHero.Difficulty, enemyHero.Strategy,
            myPower: 100, enemyPower: 0,
            canRecruit: false, availableGold: 0, unitCost: 100,
            targets: new List<TargetCandidate>()
        ));
        Check("Case 6 (No name collision between players)", bot.HistoryCount == 5 && enemyBot.HistoryCount == 1);

        foreach (var rec in bot.GetHistory())
        {
            Debug.Log(rec.Describe());
        }

        manager.DestroyPlayer("Bot_LR4");
        manager.DestroyPlayer("Bot_LR4_Enemy");

        Debug.Log($"=== LR4 Test Complete: {passed} PASSED, {failed} FAILED ===");
    }

    private void Check(string testName, bool condition)
    {
        if (condition)
        {
            passed++;
            Debug.Log($"[PASS] {testName}");
        }
        else
        {
            failed++;
            Debug.LogError($"[FAIL] {testName}");
        }
    }
}