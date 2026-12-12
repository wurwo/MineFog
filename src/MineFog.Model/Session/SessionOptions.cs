namespace MineFog.Model;

/// <summary>Параметры сессии: сколько у сапёра брони, зарядов щупа и какой длины луч.</summary>
public sealed record SessionOptions(int Armor = 3, int ProbeCharges = 3, int BeamLength = 4, double ParTimeSeconds = 90);
