namespace MineFog.Model;

public sealed class CellEventArgs(GridPos cell) : EventArgs
{
    public GridPos Cell { get; } = cell;
}

public sealed class CellEnteredEventArgs(GridPos cell, int reading, TerrainType terrain) : EventArgs
{
    public GridPos Cell { get; } = cell;
    public int Reading { get; } = reading;
    public TerrainType Terrain { get; } = terrain;
}

public sealed class ProbeResultEventArgs(GridPos cell, bool foundMine) : EventArgs
{
    public GridPos Cell { get; } = cell;
    public bool FoundMine { get; } = foundMine;
}

public sealed class FlagEventArgs(GridPos cell, bool placed) : EventArgs
{
    public GridPos Cell { get; } = cell;
    public bool Placed { get; } = placed;
}

public sealed class DefuseResultEventArgs(GridPos cell, Mine? mine) : EventArgs
{
    public GridPos Cell { get; } = cell;

    /// <summary>Обезвреженная мина или растяжка; null — под флажком было пусто.</summary>
    public Mine? Mine { get; } = mine;

    /// <summary>false — под флажком мины не было, флажок стоял по ошибке.</summary>
    public bool WasMine => Mine != null;
}

public sealed class MineEventArgs(Mine mine) : EventArgs
{
    public Mine Mine { get; } = mine;
}
