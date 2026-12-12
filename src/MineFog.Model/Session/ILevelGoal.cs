namespace MineFog.Model;

/// <summary>Условие победы на уровне (паттерн «стратегия»).</summary>
public interface ILevelGoal
{
    bool IsAchieved(GameSession session);
    string Description { get; }
}

/// <summary>Сюжетный уровень: дойти до выхода.</summary>
public sealed class ReachExitGoal : ILevelGoal
{
    public bool IsAchieved(GameSession session) =>
        session.Sapper.IsIdle && session.Sapper.Cell == session.Field.Exit;

    public string Description => "Дойдите до выхода";
}
