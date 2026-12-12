namespace MineFog.Model;

/// <summary>Миноискатель: число мин в 8 клетках вокруг сапёра.</summary>
public sealed class MineDetector
{
    public int Scan(Minefield field, GridPos cell) => field.CountDetectableMinesAround(cell);
}
