namespace MineFog.Model;

/// <summary>Рельеф клетки. От него зависит, может ли в клетке лежать мина.</summary>
public enum TerrainType
{
    /// <summary>Обычная земля: мина может быть, а может не быть.</summary>
    Ground,
    /// <summary>Рыхлая земля: под ней всегда мина, это подсказка в свете фонаря.</summary>
    LooseGround,
    /// <summary>Камень: мину не закопать.</summary>
    Stone,
    /// <summary>Асфальт: мину не закопать.</summary>
    Asphalt,
    /// <summary>Мостки: мину не закопать.</summary>
    Boardwalk,
    /// <summary>Дерево: мины под ним нет, но и пройти нельзя.</summary>
    Tree
}

public static class TerrainTypeExtensions
{
    /// <summary>Гарантированно безопасный рельеф: камень, асфальт, мостки.</summary>
    public static bool IsSafe(this TerrainType terrain) =>
        terrain is TerrainType.Stone or TerrainType.Asphalt or TerrainType.Boardwalk or TerrainType.Tree;

    /// <summary>Можно ли войти в клетку с таким рельефом.</summary>
    public static bool IsWalkable(this TerrainType terrain) => terrain != TerrainType.Tree;
}
