using System.Collections.Generic;

/// <summary>
/// ЛР4: типи рішень, які може ухвалити ШІ в межах свого ходу (UC-11..UC-15, UC-23).
/// </summary>
public enum AIActionType
{
    Retreat,
    Recruit,
    Attack,
    ExploreOrWait
}

/// <summary>
/// ЛР4 (UC-12: Проаналізувати стан карти): контекст, який передається по ланцюжку обробників.
/// Звичайний C#-клас — не залежить від сцени Unity й легко тестується.
/// </summary>
public class AIDecisionContext
{
    public string PlayerName { get; }
    public string UnitName { get; }
    public AIManager.AIDifficulty Difficulty { get; }
    public AIStrategy Strategy { get; }

    // Дані для оцінки сил (UC-22, UC-23)
    public int MyPower { get; }
    public int EnemyPower { get; }

    // Дані для найму (UC-13)
    public bool CanRecruit { get; }
    public int AvailableGold { get; }
    public int UnitCost { get; }

    // Дані для бою (UC-14, UC-15)
    public List<TargetCandidate> Targets { get; }

    public AIDecisionContext(
        string playerName,
        string unitName,
        AIManager.AIDifficulty difficulty,
        AIStrategy strategy,
        int myPower,
        int enemyPower,
        bool canRecruit,
        int availableGold,
        int unitCost,
        List<TargetCandidate> targets)
    {
        PlayerName = playerName;
        UnitName = unitName;
        Difficulty = difficulty;
        Strategy = strategy ?? new ClosestEnemyStrategy();
        MyPower = myPower;
        EnemyPower = enemyPower;
        CanRecruit = canRecruit;
        AvailableGold = availableGold;
        UnitCost = unitCost;
        Targets = targets ?? new List<TargetCandidate>();
    }

    // Перевантаження без явного PlayerName (резервний пошук власника за UnitName)
    public AIDecisionContext(
        string unitName,
        AIManager.AIDifficulty difficulty,
        AIStrategy strategy,
        int myPower,
        int enemyPower,
        bool canRecruit,
        int availableGold,
        int unitCost,
        List<TargetCandidate> targets)
        : this(null, unitName, difficulty, strategy, myPower, enemyPower, canRecruit, availableGold, unitCost, targets)
    {
    }

    public float ForceRatio => EnemyPower <= 0 ? float.PositiveInfinity : (float)MyPower / EnemyPower;
}

/// <summary>
/// ЛР4: результат роботи ланцюжка обов'язків.
/// </summary>
public class AIDecisionResult
{
    public AIActionType ActionType { get; }
    public string HandlerName { get; }
    public string Description { get; }
    public TargetCandidate SelectedTarget { get; }
    public int RecruitCount { get; }

    public AIDecisionResult(
        AIActionType actionType,
        string handlerName,
        string description,
        TargetCandidate selectedTarget = null,
        int recruitCount = 0)
    {
        ActionType = actionType;
        HandlerName = handlerName;
        Description = description;
        SelectedTarget = selectedTarget;
        RecruitCount = recruitCount;
    }

    public override string ToString() => $"[{HandlerName}] {ActionType}: {Description}";
}

/// <summary>
/// ЛР4: Патерн Chain of Responsibility (Ланцюжок обов'язків).
/// Базовий обробник рішень ШІ. Кожна ланка або повертає рішення, або передає контекст далі.
/// </summary>
public abstract class AIDecisionHandler
{
    private AIDecisionHandler next;

    public AIDecisionHandler SetNext(AIDecisionHandler nextHandler)
    {
        next = nextHandler;
        return nextHandler;
    }

    public AIDecisionResult Handle(AIDecisionContext context)
    {
        AIDecisionResult result = TryDecide(context);
        if (result != null) return result;

        return next != null ? next.Handle(context) : null;
    }

    protected abstract AIDecisionResult TryDecide(AIDecisionContext context);

    /// <summary>
    /// Збирає стандартний ланцюжок пріоритетів ШІ:
    /// Відступ -> Найм -> Бій -> Дослідження/Очікування.
    /// </summary>
    public static AIDecisionHandler CreateDefaultChain()
    {
        var retreat = new RetreatDecisionHandler();
        var recruit = new RecruitmentDecisionHandler();
        var combat = new CombatDecisionHandler();
        var explore = new ExploreOrWaitHandler();

        retreat.SetNext(recruit).SetNext(combat).SetNext(explore);
        return retreat;
    }
}

/// <summary>
/// Ланка 1 (UC-22, UC-23): перевіряє співвідношення сил і вирішує, чи потрібно відступати.
/// </summary>
public class RetreatDecisionHandler : AIDecisionHandler
{
    protected override AIDecisionResult TryDecide(AIDecisionContext context)
    {
        if (context.EnemyPower <= 0) return null;

        float baseThreshold = AIProfile.GetRetreatThreshold(context.Difficulty);
        if (context.Strategy.ShouldRetreat(context.ForceRatio, baseThreshold))
        {
            return new AIDecisionResult(
                AIActionType.Retreat,
                nameof(RetreatDecisionHandler),
                $"Retreat! Force ratio {context.ForceRatio:F2} < threshold ({context.Strategy.Name})"
            );
        }

        return null;
    }
}

/// <summary>
/// Ланка 2 (UC-13): приймає рішення про найм військ, якщо є замок/доступність і золото.
/// </summary>
public class RecruitmentDecisionHandler : AIDecisionHandler
{
    protected override AIDecisionResult TryDecide(AIDecisionContext context)
    {
        if (!context.CanRecruit || context.UnitCost <= 0 || context.AvailableGold < context.UnitCost)
            return null;

        bool needReinforcements = context.EnemyPower == 0 || context.MyPower < context.EnemyPower;
        if (!needReinforcements) return null;

        int maxAffordable = context.AvailableGold / context.UnitCost;
        int count = context.Difficulty == AIManager.AIDifficulty.Easy
            ? System.Math.Max(1, maxAffordable / 2)
            : maxAffordable;

        int totalCost = count * context.UnitCost;

        return new AIDecisionResult(
            AIActionType.Recruit,
            nameof(RecruitmentDecisionHandler),
            $"Recruit {count} units (cost {totalCost}g)",
            recruitCount: count
        );
    }
}

/// <summary>
/// Ланка 3 (UC-14, UC-15): обирає ціль через поліморфну стратегію гравця.
/// </summary>
public class CombatDecisionHandler : AIDecisionHandler
{
    protected override AIDecisionResult TryDecide(AIDecisionContext context)
    {
        if (context.Targets == null || context.Targets.Count == 0) return null;

        TargetCandidate target = context.Strategy.ChooseTarget(context.Targets);
        if (target == null) return null;

        return new AIDecisionResult(
            AIActionType.Attack,
            nameof(CombatDecisionHandler),
            $"Engage '{target.Name}' (dist={target.Distance}, power={target.Power}) via {context.Strategy.Name}",
            selectedTarget: target
        );
    }
}

/// <summary>
/// Ланка 4 (UC-12): запасна дія, якщо ворогів немає й найм недоступний.
/// </summary>
public class ExploreOrWaitHandler : AIDecisionHandler
{
    protected override AIDecisionResult TryDecide(AIDecisionContext context)
    {
        return new AIDecisionResult(
            AIActionType.ExploreOrWait,
            nameof(ExploreOrWaitHandler),
            "No threats or recruitment available — explore map / wait"
        );
    }
}