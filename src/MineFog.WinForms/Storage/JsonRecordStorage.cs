using System.Diagnostics;
using System.Text.Json;
using MineFog.Model;

namespace MineFog.WinForms.Storage;

/// <summary>Рекорды песочницы в файле %LOCALAPPDATA%\MineFog\records.json.</summary>
public sealed class JsonRecordStorage : IRecordStorage
{
    private readonly string path = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MineFog", "records.json");

    public RecordTable Load()
    {
        var table = new RecordTable();
        try
        {
            if (!File.Exists(path))
                return table;
            var saved = JsonSerializer.Deserialize<Dictionary<Difficulty, double>>(File.ReadAllText(path));
            foreach (var (difficulty, seconds) in saved ?? new())
                table.TrySetRecord(difficulty, seconds);
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Рекорды не прочитаны: {ex.Message}"); // испорченный файл — начинаем с чистого листа
        }

        return table;
    }

    public void Save(RecordTable table)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(table.BestTimes));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"Рекорды не сохранены: {ex.Message}");
        }
    }
}
