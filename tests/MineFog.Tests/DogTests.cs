using MineFog.Model;

namespace MineFog.Tests;

public class DogTests
{
    // Пёс в (4,0), выход в (5,3), мина в стороне от маршрутов.
    private static GameSession CreateSession() => TestFields.Session(
        "S...D.",
        "..*...",
        "......",
        ".....E");

    [Test]
    public void Parser_FindsDog_AndGoalRequiresIt()
    {
        var session = CreateSession();

        Assert.That(session.Dog, Is.Not.Null);
        Assert.That(session.Dog!.Cell, Is.EqualTo(new GridPos(4, 0)));
        Assert.That(((ReachExitGoal)session.Goal).RequireDog, Is.True);
    }

    [Test]
    public void ExitWithoutDog_DoesNotWin()
    {
        var session = CreateSession();

        foreach (var dir in new[] { Direction.Down, Direction.Down, Direction.Down, Direction.Right, Direction.Right,
                     Direction.Right, Direction.Right, Direction.Right })
            session.Step(dir);

        Assert.That(session.Sapper.Cell, Is.EqualTo(new GridPos(5, 3)));
        Assert.That(session.State, Is.EqualTo(SessionState.Playing));
    }

    [Test]
    public void ComingClose_DogJoins()
    {
        var session = CreateSession();
        var joined = false;
        session.DogJoined += (_, _) => joined = true;

        session.Step(Direction.Right);
        session.Step(Direction.Right);
        session.Step(Direction.Right); // (3,0) рядом с псом

        Assert.That(joined, Is.True);
        Assert.That(session.Dog!.IsFollowing, Is.True);
    }

    [Test]
    public void WaitingDog_BlocksItsCell()
    {
        var session = TestFields.Session(
            "S.D...",
            "......",
            "......",
            "...*.E");
        session.Step(Direction.Right); // (1,0): пёс в (2,0) присоединяется
        Assert.That(session.Dog!.IsFollowing, Is.True);

        session.Step(Direction.Right);

        Assert.That(session.Sapper.Cell, Is.EqualTo(new GridPos(2, 0)));
    }

    [Test]
    public void DogFollowsTrail_AndExitWithDogWins()
    {
        var session = CreateSession();
        session.Step(Direction.Right);
        session.Step(Direction.Right);
        session.Step(Direction.Right); // пёс присоединился

        foreach (var dir in new[] { Direction.Down, Direction.Down, Direction.Down, Direction.Right, Direction.Right })
        {
            session.Step(dir);
            session.Update(1.0); // пёс догоняет
        }

        Assert.That(session.State, Is.EqualTo(SessionState.Won));
        Assert.That(session.Dog!.Cell, Is.Not.EqualTo(new GridPos(4, 0)), "пёс ушёл со своего места");
    }

    [Test]
    public void Tree_BlocksMovement()
    {
        var session = TestFields.Session(
            "STE",
            "...",
            "..*");

        session.Step(Direction.Right);

        Assert.That(session.Sapper.Cell, Is.EqualTo(new GridPos(0, 0)));
    }
}
