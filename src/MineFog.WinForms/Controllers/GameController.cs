using MineFog.Model;
using MineFog.WinForms.Core;

namespace MineFog.WinForms.Controllers;

/// <summary>
/// Переводит клавиши в методы модели. Правил игры здесь нет: что можно и что нельзя, решает GameSession.
/// </summary>
public sealed class GameController(GameSession session)
{
    private static readonly Dictionary<Keys, Direction> DirectionKeys = new()
    {
        [Keys.Up] = Direction.Up,
        [Keys.W] = Direction.Up,
        [Keys.Down] = Direction.Down,
        [Keys.S] = Direction.Down,
        [Keys.Left] = Direction.Left,
        [Keys.A] = Direction.Left,
        [Keys.Right] = Direction.Right,
        [Keys.D] = Direction.Right
    };

    public GameSession Session { get; } = session;

    public void HandleInput(InputState input)
    {
        if (input.LatestHeld(DirectionKeys.Keys) is { } key)
        {
            // Shift + стрелка — повернуться на месте, просто стрелка — идти.
            if (input.IsDown(Keys.ShiftKey))
                Session.Turn(DirectionKeys[key]);
            else
                Session.Move(DirectionKeys[key]);
        }

        if (input.WasPressed(Keys.Q))
            Session.UseProbe();
        if (input.WasPressed(Keys.F))
            Session.ToggleFlag();

        if (input.WasReleased(Keys.E))
            Session.CancelDefuse();
        else if (input.IsDown(Keys.E) && !Session.Defuse.IsRunning)
            Session.BeginDefuse();
    }

    public void Tick(double deltaSeconds) => Session.Update(deltaSeconds);
}
