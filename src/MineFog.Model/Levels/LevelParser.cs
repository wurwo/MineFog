using System.Globalization;

namespace MineFog.Model;

/// <summary>
/// Читает уровень из текста. Файл читает представление, а сюда приходит готовая строка,
/// поэтому тесты подают уровень прямо из кода.
/// Формат: строки «ключ: значение», затем строка «map:» и ряды клеток.
/// </summary>
public static class LevelParser
{
    public const char GroundChar = '.';
    public const char MineChar = '*';
    public const char LooseGroundMineChar = 'L';
    public const char StoneChar = '#';
    public const char AsphaltChar = '=';
    public const char BoardwalkChar = '_';
    public const char StartChar = 'S';
    public const char ExitChar = 'E';
    public const char ProximityMineChar = 'P';
    public const char TripwireHorizontalChar = '-';
    public const char TripwireVerticalChar = '|';
    public const char TreeChar = 'T';
    public const char DogChar = 'D';

    public static LevelDefinition Parse(string text)
    {
        var lines = text.Replace("\r", "").Split('\n');
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var rows = new List<string>();
        var inMap = false;
        foreach (var raw in lines)
        {
            if (inMap)
            {
                var row = raw.TrimEnd();
                if (row.Length > 0)
                    rows.Add(row);
                continue;
            }

            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("//"))
                continue;
            if (line.Equals("map:", StringComparison.OrdinalIgnoreCase))
            {
                inMap = true;
                continue;
            }

            var colon = line.IndexOf(':');
            if (colon <= 0)
                throw new FormatException($"Строка без ключа: «{line}».");
            values[line[..colon].Trim()] = line[(colon + 1)..].Trim();
        }

        if (rows.Count == 0)
            throw new FormatException("В уровне нет карты (раздел map:).");
        if (rows.Any(r => r.Length != rows[0].Length))
            throw new FormatException("Все ряды карты должны быть одной длины.");

        return new LevelDefinition(
            Id: Required(values, "id"),
            Title: Required(values, "title"),
            NoteText: values.GetValueOrDefault("note", "").Replace("\\n", "\n"),
            MapRows: rows,
            ParTimeSeconds: ReadNumber(values, "par", 90),
            ProbeCharges: (int)ReadNumber(values, "probe", 3),
            Armor: (int)ReadNumber(values, "armor", 3),
            BeamLength: (int)ReadNumber(values, "beam", 4),
            DenseFog: values.GetValueOrDefault("fog", "") == "dense",
            Summary: values.GetValueOrDefault("about", ""));
    }

    public static Minefield BuildField(LevelDefinition level)
    {
        var rows = level.MapRows;
        var height = rows.Count;
        var width = rows[0].Length;
        var start = FindSingle(rows, StartChar);
        var exit = FindSingle(rows, ExitChar);

        var field = new Minefield(width, height, start, exit, pos => TerrainOf(rows[pos.Y][pos.X]));
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var pos = new GridPos(x, y);
                switch (rows[y][x])
                {
                    case MineChar or LooseGroundMineChar:
                        field.AddMine(new LandMine(pos));
                        break;
                    case ProximityMineChar:
                        field.AddMine(new ProximityMine(pos));
                        break;
                }
            }

        foreach (var wire in FindTripwires(rows))
            field.AddMine(wire);
        return field;
    }

    private static TerrainType TerrainOf(char symbol) => symbol switch
    {
        GroundChar or MineChar or StartChar or ExitChar or ProximityMineChar or DogChar
            or TripwireHorizontalChar or TripwireVerticalChar => TerrainType.Ground,
        LooseGroundMineChar => TerrainType.LooseGround,
        StoneChar => TerrainType.Stone,
        AsphaltChar => TerrainType.Asphalt,
        BoardwalkChar => TerrainType.Boardwalk,
        TreeChar => TerrainType.Tree,
        _ => throw new FormatException($"Неизвестный символ карты «{symbol}».")
    };

    /// <summary>Клетка, где сидит потерявшийся пёс, или null, если пса на уровне нет.</summary>
    public static GridPos? FindDog(LevelDefinition level)
    {
        var rows = level.MapRows;
        for (var y = 0; y < rows.Count; y++)
            for (var x = 0; x < rows[y].Length; x++)
                if (rows[y][x] == DogChar)
                    return new GridPos(x, y);
        return null;
    }

    /// <summary>Каждый непрерывный ряд «-» (по горизонтали) или «|» (по вертикали) — одна растяжка.</summary>
    private static IEnumerable<Tripwire> FindTripwires(IReadOnlyList<string> rows)
    {
        for (var y = 0; y < rows.Count; y++)
            for (var x = 0; x < rows[y].Length; x++)
            {
                if (rows[y][x] == TripwireHorizontalChar && (x == 0 || rows[y][x - 1] != TripwireHorizontalChar))
                {
                    var end = x;
                    while (end + 1 < rows[y].Length && rows[y][end + 1] == TripwireHorizontalChar)
                        end++;
                    yield return new Tripwire(new GridPos(x, y), new GridPos(end, y));
                }

                if (rows[y][x] == TripwireVerticalChar && (y == 0 || rows[y - 1][x] != TripwireVerticalChar))
                {
                    var end = y;
                    while (end + 1 < rows.Count && rows[end + 1][x] == TripwireVerticalChar)
                        end++;
                    yield return new Tripwire(new GridPos(x, y), new GridPos(x, end));
                }
            }
    }

    private static GridPos FindSingle(IReadOnlyList<string> rows, char symbol)
    {
        GridPos? found = null;
        for (var y = 0; y < rows.Count; y++)
            for (var x = 0; x < rows[y].Length; x++)
            {
                if (rows[y][x] != symbol)
                    continue;
                if (found != null)
                    throw new FormatException($"Символ «{symbol}» встречается на карте больше одного раза.");
                found = new GridPos(x, y);
            }

        return found ?? throw new FormatException($"На карте нет символа «{symbol}».");
    }

    private static string Required(Dictionary<string, string> values, string key) =>
        values.TryGetValue(key, out var value) && value.Length > 0
            ? value
            : throw new FormatException($"В уровне не задан ключ «{key}».");

    private static double ReadNumber(Dictionary<string, string> values, string key, double fallback) =>
        values.TryGetValue(key, out var value)
            ? double.Parse(value, CultureInfo.InvariantCulture)
            : fallback;
}
