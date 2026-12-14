namespace MineFog.Model;

/// <summary>Условие победы на уровне (паттерн «стратегия»).</summary>
public interface ILevelGoal
{
    bool IsAchieved(GameSession session);
    string Description { get; }
}

/// <summary>Сюжетный уровень: дойти до выхода (на уровне с псом — вместе с псом).</summary>
public sealed class ReachExitGoal(bool requireDog = false) : ILevelGoal
{
    public bool RequireDog { get; } = requireDog;

    public bool IsAchieved(GameSession session) =>
        session.Sapper.IsIdle
        && session.Sapper.Cell == session.Field.Exit
        && (!RequireDog || session.Dog is { IsFollowing: true });

    public string Description => RequireDog ? "Найдите пса и выведите его к выходу" : "Дойдите до выхода";
}
