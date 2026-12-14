using MineFog.Model;

namespace MineFog.WinForms.Rendering;

/// <summary>
/// Подсказка внизу экрана, которая появляется в момент, когда нужна.
/// Только читает состояние сессии и выбирает текст — правил игры не меняет.
/// </summary>
public sealed class TutorialHints
{
    private bool hasMoved;
    private bool hasFlagged;
    private bool hasDefused;
    private bool hasExploded;
    private bool hasProbed;
    private bool hasSpottedWire;
    private bool hasCutWire;

    public void Subscribe(GameSession session)
    {
        session.CellEntered += OnCellEntered;
        session.FlagToggled += OnFlagToggled;
        session.MineDefused += OnMineDefused;
        session.Exploded += OnExploded;
        session.ProbeStarted += OnProbeStarted;
        session.TripwireSpotted += OnTripwireSpotted;
    }

    public void Unsubscribe(GameSession session)
    {
        session.CellEntered -= OnCellEntered;
        session.FlagToggled -= OnFlagToggled;
        session.MineDefused -= OnMineDefused;
        session.Exploded -= OnExploded;
        session.ProbeStarted -= OnProbeStarted;
        session.TripwireSpotted -= OnTripwireSpotted;
    }

    public string Current(GameSession session)
    {
        if (session.MostUrgentTickingMine() != null)
            return "Мина с датчиком тикает! Отойдите на шаг — или поставьте флажок (F) и держите E, пока не поздно.";
        if (hasSpottedWire && !hasCutWire)
            return "Растяжка! Детектор её не видит, только фонарь. Встаньте к ней лицом и держите E — перерезать.";
        if (!hasMoved)
            return "Стрелки или WASD — идти. Цифра — сколько мин в 8 клетках вокруг.";
        if (hasExploded && !hasProbed && session.Probe.Charges > 0)
            return "Не уверены в клетке? Q — щуп проверит клетку перед вами за 1 секунду.";
        if (session.CurrentReading > 0 && !hasFlagged)
            return "Рядом мина! Shift + стрелка — повернуться к опасной клетке на месте, F — поставить флажок.";
        if (hasFlagged && !hasDefused)
            return "Встаньте лицом к флажку и держите E 2 секунды — мина будет обезврежена.";
        if (session.Goal is ClearAllMinesGoal)
            return $"Песочница: найдите и обезвредьте все мины. Осталось: {session.Field.ActiveMinesLeft()}. Esc — пауза.";
        if (session.Dog is { IsFollowing: false })
            return session.Sapper.Cell == session.Field.Exit
                ? "Без пса уходить нельзя: найдите его и подойдите вплотную."
                : "Где-то во дворе сидит пёс. Подойдите к нему вплотную — и он пойдёт за вами.";
        if (session.Dog != null)
            return "Пёс идёт за вами по расчищенным клеткам. Выведите его к выходу.";
        return "Камни и асфальт безопасны, под рыхлой землёй — мина. Дойдите до выхода. Esc — пауза.";
    }

    private void OnCellEntered(object? sender, CellEnteredEventArgs e) => hasMoved |= sender is GameSession s && e.Cell != s.Field.Start;
    private void OnFlagToggled(object? sender, FlagEventArgs e) => hasFlagged |= e.Placed;
    private void OnMineDefused(object? sender, DefuseResultEventArgs e)
    {
        hasDefused = true;
        hasCutWire |= e.Mine is Tripwire;
    }

    private void OnTripwireSpotted(object? sender, MineEventArgs e) => hasSpottedWire = true;
    private void OnExploded(object? sender, CellEventArgs e) => hasExploded = true;
    private void OnProbeStarted(object? sender, CellEventArgs e) => hasProbed = true;
}
