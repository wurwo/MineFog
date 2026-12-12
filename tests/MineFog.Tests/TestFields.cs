using MineFog.Model;

namespace MineFog.Tests;

/// <summary>Помогает собрать поле или сессию из нескольких строк карты прямо в тесте.</summary>
internal static class TestFields
{
    public static LevelDefinition Level(params string[] rows) =>
        LevelParser.Parse("id: test\ntitle: Тест\nmap:\n" + string.Join("\n", rows));

    public static Minefield Field(params string[] rows) => LevelParser.BuildField(Level(rows));

    public static GameSession Session(params string[] rows) => SessionFactory.FromLevel(Level(rows));

    public static GameSession Session(SessionOptions options, params string[] rows) =>
        new(Field(rows), options, new ReachExitGoal());

    /// <summary>Шагнуть (при необходимости сначала повернуться) и дождаться, пока сапёр дойдёт до клетки.</summary>
    public static void Step(this GameSession session, Direction direction)
    {
        session.Move(direction);
        if (!session.Sapper.IsMoving)
        {
            session.Update(GameSession.TurnDelaySeconds + 0.01);
            session.Move(direction);
        }

        session.Update(1.0);
    }

    /// <summary>Короткое нажатие: повернуться на месте, не сходя с клетки.</summary>
    public static void Face(this GameSession session, Direction direction)
    {
        session.Move(direction);
        if (session.Sapper.IsMoving)
            throw new InvalidOperationException("Face() вызван там, где сапёр может пойти.");
    }
}
