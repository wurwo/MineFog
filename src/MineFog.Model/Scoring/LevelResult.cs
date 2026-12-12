namespace MineFog.Model;

public sealed record LevelResult(string LevelId, double TimeSeconds, int MinesDefused, int Mistakes, int Stars);
