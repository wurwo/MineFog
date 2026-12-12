using MineFog.Model;
using MineFog.WinForms.Core;
using MineFog.WinForms.Screens;

namespace MineFog.WinForms.Modes;

/// <summary>Текущий уровень сюжета.</summary>
public sealed class StoryMode(Campaign campaign) : GameMode
{
    public override string Title => campaign.Current.Title;
    public override bool DenseFog => campaign.Current.DenseFog;
    public override GameSession CreateSession() => campaign.StartCurrent();

    public override IScreen CreateSummary(GameContext context, GameScreen game, GameSession session)
    {
        var level = campaign.Current;
        var won = session.State == SessionState.Won;
        var result = session.Score.ToResult(level.Id, level.ParTimeSeconds);
        if (won)
            campaign.Complete(result);
        return new LevelSummaryScreen(context, game, result, won);
    }
}
