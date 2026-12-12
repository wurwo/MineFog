namespace MineFog.WinForms.Rendering;

/// <summary>
/// Загружает спрайты один раз и держит их в памяти. Пути строятся от AppContext.BaseDirectory,
/// а не от текущей папки процесса: так игра запускается и из IDE, и из ярлыка, и из Wine.
/// </summary>
public sealed class AssetLibrary : IDisposable
{
    private readonly Dictionary<string, Image> cache = new();

    public static string AssetsRoot { get; } = Path.Combine(AppContext.BaseDirectory, "Assets");
    public static string SpritesRoot { get; } = Path.Combine(AssetsRoot, "Sprites");
    public static string SoundsRoot { get; } = Path.Combine(AssetsRoot, "Sounds");
    public static string LevelsRoot { get; } = Path.Combine(AssetsRoot, "Levels");

    /// <summary>name вида "tiles/stone" или "sapper/sapper_left_1" — всё в нижнем регистре.</summary>
    public Image GetSprite(string name)
    {
        if (cache.TryGetValue(name, out var image))
            return image;
        var path = Path.Combine(SpritesRoot, name.Replace('/', Path.DirectorySeparatorChar) + ".png");
        using (var stream = File.OpenRead(path))
        using (var loaded = Image.FromStream(stream))
            image = new Bitmap(loaded); // копия в памяти: файл не остаётся заблокированным
        cache[name] = image;
        return image;
    }

    public static IEnumerable<string> ReadLevelTexts() =>
        Directory.GetFiles(LevelsRoot, "*.txt")
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .Select(File.ReadAllText);

    public void Dispose()
    {
        foreach (var image in cache.Values)
            image.Dispose();
        cache.Clear();
    }
}
