namespace MineFog.Model;

/// <summary>Обычная мина: взрывается, если на неё наступить. Детектор её считает.</summary>
public sealed class LandMine : Mine
{
    public LandMine(GridPos position) : base(position)
    {
    }

    public override bool IsDetectable => true;

    public override bool ShouldExplodeOnEnter(GridPos sapperCell) => IsActive && sapperCell == Position;
}
