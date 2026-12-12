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

    public void Subscribe(GameSession session)
    {
        session.CellEntered += OnCellEntered;
        session.FlagToggled += OnFlagToggled;
        session.MineDefused += OnMineDefused;
        session.Exploded += OnExploded;
        session.ProbeStarted += OnProbeStarted;
    }

    public void Unsubscribe(GameSession session)
    {
        session.CellEntered -= OnCellEntered;
        session.FlagToggled -= OnFlagToggled;
        session.MineDefused -= OnMineDefused;
        session.Exploded -= OnExploded;
        session.ProbeStarted -= OnProbeStarted;
    }

    public string Current(GameSession session)
    {
        if (!hasMoved)
            return "Стрелки или WASD — идти. Короткое нажатие — только повернуться. Цифра — сколько мин в 8 клетках вокруг.";
        if (hasExploded && !hasProbed && session.Probe.Charges > 0)
            return "Не уверены в клетке? Q — щуп проверит клетку перед вами за 1 секунду.";
        if (session.CurrentReading > 0 && !hasFlagged)
            return "Рядом мина! Повернитесь к опасной клетке и нажмите F — поставить флажок.";
        if (hasFlagged && !hasDefused)
            return "Встаньте лицом к флажку и держите E 2 секунды — мина будет обезврежена.";
        return "Камни и асфальт безопасны, под рыхлой землёй — мина. Дойдите до выхода справа. Esc — пауза.";
    }

    private void OnCellEntered(object? sender, CellEnteredEventArgs e) => hasMoved |= sender is GameSession s && e.Cell != s.Field.Start;
    private void OnFlagToggled(object? sender, FlagEventArgs e) => hasFlagged |= e.Placed;
    private void OnMineDefused(object? sender, DefuseResultEventArgs e) => hasDefused = true;
    private void OnExploded(object? sender, CellEventArgs e) => hasExploded = true;
    private void OnProbeStarted(object? sender, CellEventArgs e) => hasProbed = true;
}
