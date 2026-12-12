namespace MineFog.Model;

/// <summary>Поиск кратчайшего пути по клеткам шагами по сторонам (поиск в ширину).</summary>
public static class PathFinder
{
    /// <summary>Путь от from до to включительно по клеткам, где passable = true, или пустой список.</summary>
    public static IReadOnlyList<GridPos> FindPath(Minefield field, GridPos from, GridPos to, Func<Tile, bool> passable)
    {
        if (!field.Contains(from) || !field.Contains(to))
            return Array.Empty<GridPos>();
        var cameFrom = new Dictionary<GridPos, GridPos> { [from] = from };
        var queue = new Queue<GridPos>();
        queue.Enqueue(from);
        while (queue.Count > 0)
        {
            var cell = queue.Dequeue();
            if (cell == to)
                return Restore(cameFrom, from, to);
            foreach (var next in cell.Neighbors4())
            {
                if (!field.Contains(next) || cameFrom.ContainsKey(next) || !passable(field[next]))
                    continue;
                cameFrom[next] = cell;
                queue.Enqueue(next);
            }
        }

        return Array.Empty<GridPos>();
    }

    private static List<GridPos> Restore(Dictionary<GridPos, GridPos> cameFrom, GridPos from, GridPos to)
    {
        var path = new List<GridPos> { to };
        while (path[^1] != from)
            path.Add(cameFrom[path[^1]]);
        path.Reverse();
        return path;
    }
}
