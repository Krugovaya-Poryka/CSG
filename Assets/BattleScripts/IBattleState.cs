public interface IBattleState
{
    void Enter(TurnManager manager);
    void Exit(TurnManager manager);
}