namespace MineFog.Model;

/// <summary>Фонарь: луч на несколько клеток туда, куда смотрит сапёр. Ширина луча растёт с расстоянием.</summary>
public sealed class Flashlight
{
    public Flashlight(int beamLength)
    {
        if (beamLength < 0)
            throw new ArgumentOutOfRangeException(nameof(beamLength));
        BeamLength = beamLength;
    }

    public int BeamLength { get; }

    public IEnumerable<GridPos> GetLitCells(Minefield field, GridPos from, Direction direction)
    {
        var side = direction is Direction.Up or Direction.Down ? Direction.Left : Direction.Up;
        var otherSide = direction is Direction.Up or Direction.Down ? Direction.Right : Direction.Down;
        var center = from;
        for (var distance = 1; distance <= BeamLength; distance++)
        {
            center = center.Offset(direction);
            if (field.Contains(center))
                yield return center;
            if (distance < 2)
                continue;
            foreach (var pos in new[] { center.Offset(side), center.Offset(otherSide) })
                if (field.Contains(pos))
                    yield return pos;
        }
    }
}
