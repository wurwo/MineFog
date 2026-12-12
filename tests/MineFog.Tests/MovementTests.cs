using MineFog.Model;

namespace MineFog.Tests;

public class MovementTests
{
    private static GameSession CreateSession() => TestFields.Session(
        "S....",
        ".....",
        "...*.",
        "....E");

    [Test]
    public void NewSession_StartCellHasReading()
    {
        var session = CreateSession();

        Assert.That(session.Sapper.Cell, Is.EqualTo(new GridPos(0, 0)));
        Assert.That(session.Field[new GridPos(0, 0)].DetectorReading, Is.EqualTo(0));
    }

    [Test]
    public void Move_ThenUpdate_SapperArrivesInNextCell()
    {
        var session = CreateSession();

        session.Step(Direction.Right);

        Assert.That(session.Sapper.Cell, Is.EqualTo(new GridPos(1, 0)));
        Assert.That(session.Sapper.IsMoving, Is.False);
    }

    [Test]
    public void Move_IsSmooth_HalfwayAfterShortUpdate()
    {
        var session = CreateSession();

        session.Move(Direction.Right);
        session.Update(0.125); // скорость 4 клетки/с → половина клетки

        Assert.That(session.Sapper.Position.X, Is.EqualTo(0.5f).Within(0.001f));
        Assert.That(session.Sapper.Cell, Is.EqualTo(new GridPos(0, 0)));
    }

    [Test]
    public void EnteringCell_LeavesDetectorReadingOnIt()
    {
        var session = CreateSession();
        var readings = new List<int>();
        session.CellEntered += (_, e) => readings.Add(e.Reading);

        session.Step(Direction.Down);
        session.Step(Direction.Right);
        session.Step(Direction.Right);
        session.Step(Direction.Down); // (2,2) — рядом с миной (3,2)
        session.Step(Direction.Up);

        Assert.That(session.Field[new GridPos(2, 2)].DetectorReading, Is.EqualTo(1));
        Assert.That(session.Field[new GridPos(2, 2)].IsVisited, Is.True);
        Assert.That(readings, Is.EqualTo(new[] { 0, 0, 1, 1, 1 }));
    }

    [Test]
    public void Move_InOtherDirection_TurnsAndStepsAtOnce()
    {
        var session = CreateSession(); // смотрит вправо

        session.Move(Direction.Down);

        Assert.That(session.Sapper.Facing, Is.EqualTo(Direction.Down));
        Assert.That(session.Sapper.IsMoving, Is.True);
    }

    [Test]
    public void Turn_ChangesFacingWithoutStepping()
    {
        var session = CreateSession();

        session.Turn(Direction.Down);
        session.Update(1.0);

        Assert.That(session.Sapper.Facing, Is.EqualTo(Direction.Down));
        Assert.That(session.Sapper.Cell, Is.EqualTo(new GridPos(0, 0)));
    }

    [Test]
    public void Move_OutsideField_OnlyTurns()
    {
        var session = CreateSession();

        session.Move(Direction.Up);

        Assert.That(session.Sapper.IsMoving, Is.False);
        Assert.That(session.Sapper.Facing, Is.EqualTo(Direction.Up));
    }

    [Test]
    public void Move_IntoFlaggedCell_IsBlocked()
    {
        var session = CreateSession();
        session.ToggleFlag(); // сапёр смотрит вправо

        session.Step(Direction.Right);

        Assert.That(session.Sapper.Cell, Is.EqualTo(new GridPos(0, 0)));
    }

    [Test]
    public void Paused_SapperDoesNotMove()
    {
        var session = CreateSession();
        session.Move(Direction.Right);
        session.Pause();

        session.Update(1.0);

        Assert.That(session.Sapper.Cell, Is.EqualTo(new GridPos(0, 0)));
        Assert.That(session.State, Is.EqualTo(SessionState.Paused));
    }

    [Test]
    public void ReachingExit_WinsLevel()
    {
        var session = TestFields.Session(
            "S..E",
            "....",
            "....",
            "...*");
        var won = false;
        session.LevelWon += (_, _) => won = true;

        session.Step(Direction.Right);
        session.Step(Direction.Right);
        session.Step(Direction.Right);

        Assert.That(session.State, Is.EqualTo(SessionState.Won));
        Assert.That(won, Is.True);
    }
}
