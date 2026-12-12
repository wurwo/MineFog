using MineFog.Model;

namespace MineFog.Tests;

public class ExplosionTests
{
    private static GameSession CreateSession(int armor = 3) => TestFields.Session(
        new SessionOptions(Armor: armor),
        "S.....",
        "......",
        "...*..",
        ".....E");

    /// <summary>Доводит сапёра до (2,2) и шагает вправо на мину (3,2).</summary>
    private static void StepOnMine(GameSession session)
    {
        session.Step(Direction.Down);
        session.Step(Direction.Down);
        session.Step(Direction.Right);
        session.Step(Direction.Right);
        session.Step(Direction.Right);
    }

    [Test]
    public void StepOnMine_TakesArmorAndRaisesExploded()
    {
        var session = CreateSession();
        GridPos? blast = null;
        session.Exploded += (_, e) => blast = e.Cell;

        StepOnMine(session);

        Assert.That(session.Sapper.Armor, Is.EqualTo(2));
        Assert.That(blast, Is.EqualTo(new GridPos(3, 2)));
        Assert.That(session.Score.Explosions, Is.EqualTo(1));
    }

    [Test]
    public void StepOnMine_KnocksSapperBackToPreviousCell()
    {
        var session = CreateSession();

        StepOnMine(session);
        Assert.That(session.Sapper.IsKnockedBack, Is.True);
        session.Update(1.0);

        Assert.That(session.Sapper.Cell, Is.EqualTo(new GridPos(2, 2)));
        Assert.That(session.Sapper.IsKnockedBack, Is.False);
    }

    [Test]
    public void StepOnMine_LeavesCraterAndMineIsGone()
    {
        var session = CreateSession();

        StepOnMine(session);

        var tile = session.Field[new GridPos(3, 2)];
        Assert.That(tile.HasCrater, Is.True);
        Assert.That(tile.HasActiveMine, Is.False);
        Assert.That(tile.Mine!.State, Is.EqualTo(MineState.Exploded));
    }

    [Test]
    public void LastArmorPlate_LosesLevel()
    {
        var session = CreateSession(armor: 1);
        var lost = false;
        session.LevelLost += (_, _) => lost = true;

        StepOnMine(session);

        Assert.That(session.Sapper.Armor, Is.EqualTo(0));
        Assert.That(session.State, Is.EqualTo(SessionState.Lost));
        Assert.That(lost, Is.True);
    }

    [Test]
    public void AfterLoss_InputIsIgnored()
    {
        var session = CreateSession(armor: 1);
        StepOnMine(session);
        var cell = session.Sapper.Cell;

        session.Step(Direction.Up);

        Assert.That(session.Sapper.Cell, Is.EqualTo(cell));
    }
}
