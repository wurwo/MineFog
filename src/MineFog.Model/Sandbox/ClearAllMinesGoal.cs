namespace MineFog.Model;

/// <summary>Песочница: обезвредить все мины и перерезать все растяжки (взорванные тоже больше не опасны).</summary>
public sealed class ClearAllMinesGoal : ILevelGoal
{
    public bool IsAchieved(GameSession session) => session.Field.ActiveMinesLeft() == 0;

    public string Description => "Обезвредьте все мины";
}
