namespace MineFog.Model;

/// <summary>Разминирование: удержание клавиши 2 секунды перед клеткой с флажком.</summary>
public sealed class DefuseAction : TimedAction
{
    public const double DefaultDuration = 2.0;

    public DefuseAction() : base(DefaultDuration)
    {
    }

    public void Begin(GridPos target) => Start(target);
}
