using System;

public interface IBattleCommand
{
    void Execute(Action onComplete);
}