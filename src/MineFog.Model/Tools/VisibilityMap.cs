namespace MineFog.Model;

/// <summary>Что сапёр видит сквозь туман: соседние клетки, луч фонаря и то, что уже исследовано.</summary>
public sealed class VisibilityMap
{
    private readonly bool[,] visible;
    private readonly bool[,] lit;
    private readonly bool[,] explored;

    public VisibilityMap(int width, int height)
    {
        Width = width;
        Height = height;
        visible = new bool[width, height];
        lit = new bool[width, height];
        explored = new bool[width, height];
    }

    public int Width { get; }
    public int Height { get; }

    /// <summary>Увеличивается при каждом пересчёте: по нему представление понимает, что туман изменился.</summary>
    public int Version { get; private set; }

    public bool IsVisible(GridPos pos) => Inside(pos) && visible[pos.X, pos.Y];
    public bool IsLit(GridPos pos) => Inside(pos) && lit[pos.X, pos.Y];
    public bool IsExplored(GridPos pos) => Inside(pos) && explored[pos.X, pos.Y];

    public void Recalculate(Minefield field, GridPos sapperCell, Direction facing, Flashlight light)
    {
        Array.Clear(visible);
        Array.Clear(lit);
        Mark(visible, sapperCell);
        foreach (var pos in field.NeighborsInside(sapperCell))
            Mark(visible, pos);
        foreach (var pos in light.GetLitCells(field, sapperCell, facing))
        {
            Mark(lit, pos);
            Mark(visible, pos);
        }

        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
                explored[x, y] |= visible[x, y];
        Version++;
    }

    private void Mark(bool[,] layer, GridPos pos)
    {
        if (Inside(pos))
            layer[pos.X, pos.Y] = true;
    }

    private bool Inside(GridPos pos) => pos.X >= 0 && pos.Y >= 0 && pos.X < Width && pos.Y < Height;
}
