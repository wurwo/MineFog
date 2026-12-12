using MineFog.Model;
using MineFog.WinForms.Core;
using MineFog.WinForms.Screens;

namespace MineFog.WinForms.Modes;

/// <summary>
/// Откуда берётся сессия и что показать после неё: сюжетный уровень или поле песочницы.
/// GameScreen одинаково играет оба режима.
/// </summary>
public abstract class GameMode
{
    public abstract string Title { get; }
    public virtual bool DenseFog => false;
    public abstract GameSession CreateSession();
    public abstract IScreen CreateSummary(GameContext context, GameScreen game, GameSession session);
}
