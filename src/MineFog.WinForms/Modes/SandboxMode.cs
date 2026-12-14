using MineFog.Model;
using MineFog.WinForms.Core;
using MineFog.WinForms.Screens;

namespace MineFog.WinForms.Modes;

/// <summary>
/// Поле песочницы. Зерно запоминается: «заново на том же поле» генерирует то же самое поле.
/// </summary>
public sealed class SandboxMode(DifficultySettings settings, int seed) : GameMode
{
    public DifficultySettings Settings { get; } = settings;
    public override string Title => $"Песочница · {Settings.Title}";

    public override GameSession CreateSession() =>
        SessionFactory.FromSandbox(Settings, new SandboxGenerator(seed).Generate(Settings));

    /// <summary>Тот же режим и сложность, но новое поле.</summary>
    public SandboxMode WithNewField() => new(Settings, Random.Shared.Next());

    public override IScreen CreateSummary(GameContext context, GameScreen game, GameSession session)
    {
        var won = session.State == SessionState.Won;
        var isRecord = false;
        if (won)
        {
            isRecord = context.Records.TrySetRecord(Settings.Difficulty, session.Score.ElapsedSeconds);
            if (isRecord)
                context.SaveRecords();
        }

        return new SandboxSummaryScreen(context, game, this, session, isRecord);
    }
}
