namespace MineFog.Model;

/// <summary>Сумка с флажками: флажков столько же, сколько мин на поле.</summary>
public sealed class FlagPouch
{
    public FlagPouch(int total)
    {
        if (total < 0)
            throw new ArgumentOutOfRangeException(nameof(total));
        Total = total;
        Remaining = total;
    }

    public int Total { get; }
    public int Remaining { get; private set; }

    public bool TryPlace(Tile tile)
    {
        if (Remaining == 0 || tile.IsFlagged || tile.IsVisited)
            return false;
        tile.IsFlagged = true;
        Remaining--;
        return true;
    }

    public void Remove(Tile tile)
    {
        if (!tile.IsFlagged)
            return;
        tile.IsFlagged = false;
        Remaining++;
    }
}
