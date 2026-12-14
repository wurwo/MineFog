namespace MineFog.Model;

/// <summary>Клетка минного поля и всё, что игрок о ней узнал.</summary>
public sealed class Tile
{
    public Tile(GridPos position, TerrainType terrain)
    {
        Position = position;
        Terrain = terrain;
    }

    public GridPos Position { get; }
    public TerrainType Terrain { get; }

    /// <summary>Мина в клетке (в любом состоянии) или null.</summary>
    public Mine? Mine { get; internal set; }

    public bool IsFlagged { get; internal set; }

    /// <summary>Сапёр стоял в этой клетке: она расчищена и в ней есть показание детектора.</summary>
    public bool IsVisited => DetectorReading.HasValue;

    /// <summary>Показание детектора, оставшееся на клетке после ухода сапёра (след из цифр).</summary>
    public int? DetectorReading { get; internal set; }

    /// <summary>Щуп проверил клетку и мины не нашёл.</summary>
    public bool IsProbedSafe { get; internal set; }

    /// <summary>Мина найдена щупом или растяжка замечена в луче: её видно, наступить нельзя, можно обезвредить.</summary>
    public bool IsMineRevealed { get; internal set; }

    /// <summary>Здесь взорвалась мина: осталась воронка.</summary>
    public bool HasCrater { get; internal set; }

    /// <summary>В клетке лежит мина, которая ещё может взорваться.</summary>
    public bool HasActiveMine => Mine is { IsActive: true };

    /// <summary>Сапёр не может войти в клетку: стоит флажок или видна мина.</summary>
    public bool BlocksMovement => !Terrain.IsWalkable() || IsFlagged || (IsMineRevealed && HasActiveMine);
}
