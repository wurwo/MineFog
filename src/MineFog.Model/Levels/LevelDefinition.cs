namespace MineFog.Model;

/// <summary>Описание сюжетного уровня, прочитанное из текстового файла.</summary>
public sealed record LevelDefinition(
    string Id,
    string Title,
    string NoteText,
    IReadOnlyList<string> MapRows,
    double ParTimeSeconds,
    int ProbeCharges,
    int Armor,
    int BeamLength,
    bool DenseFog = false,
    string Summary = "")
{
    public SessionOptions ToOptions() => new(Armor, ProbeCharges, BeamLength, ParTimeSeconds);
}
