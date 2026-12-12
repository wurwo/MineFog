using MineFog.Model;

namespace MineFog.Tests;

public class ToolTests
{
    // Сапёр стоит в (1,1) и смотрит вправо на (2,1). Мина в (3,1).
    private static GameSession CreateSession(int probeCharges = 3)
    {
        var session = TestFields.Session(
            new SessionOptions(ProbeCharges: probeCharges),
            ".....",
            ".S.*.",
            ".....",
            "....E");
        return session;
    }

    private static GameSession SessionFacingMine()
    {
        var session = CreateSession();
        session.Step(Direction.Right); // (2,1), смотрит на мину (3,1)
        return session;
    }

    [Test]
    public void Flags_CountEqualsMines()
    {
        var session = CreateSession();

        Assert.That(session.Flags.Total, Is.EqualTo(1));
        Assert.That(session.Flags.Remaining, Is.EqualTo(1));
    }

    [Test]
    public void ToggleFlag_PlacesThenRemoves()
    {
        var session = CreateSession();
        var target = new GridPos(2, 1);

        Assert.That(session.ToggleFlag(), Is.True);
        Assert.That(session.Field[target].IsFlagged, Is.True);
        Assert.That(session.Flags.Remaining, Is.EqualTo(0));

        Assert.That(session.ToggleFlag(), Is.True);
        Assert.That(session.Field[target].IsFlagged, Is.False);
        Assert.That(session.Flags.Remaining, Is.EqualTo(1));
    }

    [Test]
    public void Flag_CannotBePlaced_WhenPouchIsEmpty()
    {
        var session = CreateSession();
        session.ToggleFlag();          // единственный флажок на (2,1)
        session.Face(Direction.Down);  // теперь смотрим на (1,2)

        Assert.That(session.ToggleFlag(), Is.False);
        Assert.That(session.Field[new GridPos(1, 2)].IsFlagged, Is.False);
    }

    [Test]
    public void Flag_CannotBePlaced_OnVisitedCell()
    {
        var pouch = new FlagPouch(3);
        var tile = TestFields.Session("S...", "....", "....", "..*E").Field[new GridPos(0, 0)];

        Assert.That(pouch.TryPlace(tile), Is.False);
    }

    [Test]
    public void Probe_SpendsChargeAndFindsMineAfterOneSecond()
    {
        var session = SessionFacingMine();
        bool? found = null;
        session.ProbeFinished += (_, e) => found = e.FoundMine;

        Assert.That(session.UseProbe(), Is.True);
        Assert.That(session.Probe.Charges, Is.EqualTo(2));
        session.Update(0.5);
        Assert.That(found, Is.Null);
        session.Update(0.6);

        Assert.That(found, Is.True);
        Assert.That(session.Field[new GridPos(3, 1)].IsMineRevealed, Is.True);
    }

    [Test]
    public void Probe_OnEmptyCell_MarksSafe()
    {
        var session = CreateSession();

        session.UseProbe();
        session.Update(1.1);

        Assert.That(session.Field[new GridPos(2, 1)].IsProbedSafe, Is.True);
    }

    [Test]
    public void Probe_WithoutCharges_DoesNothing()
    {
        var session = CreateSession(probeCharges: 0);

        Assert.That(session.UseProbe(), Is.False);
    }

    [Test]
    public void Probe_IsCancelledByMoving()
    {
        var session = CreateSession();
        session.UseProbe();

        session.Move(Direction.Down);
        session.Update(1.1);

        Assert.That(session.Probe.IsRunning, Is.False);
        Assert.That(session.Field[new GridPos(2, 1)].IsProbedSafe, Is.False);
    }

    [Test]
    public void RevealedMine_BlocksMovement()
    {
        var session = SessionFacingMine();
        session.UseProbe();
        session.Update(1.1);

        session.Step(Direction.Right);

        Assert.That(session.Sapper.Cell, Is.EqualTo(new GridPos(2, 1)));
        Assert.That(session.Sapper.Armor, Is.EqualTo(3));
    }

    [Test]
    public void Defuse_RequiresFlag()
    {
        var session = SessionFacingMine();

        Assert.That(session.BeginDefuse(), Is.False);
    }

    [Test]
    public void Defuse_HoldTwoSeconds_DefusesMine()
    {
        var session = SessionFacingMine();
        session.ToggleFlag();
        var defused = false;
        session.MineDefused += (_, e) => defused = e.WasMine;

        Assert.That(session.BeginDefuse(), Is.True);
        session.Update(1.0);
        Assert.That(session.Defuse.Progress, Is.EqualTo(0.5).Within(0.001));
        session.Update(1.1);

        var tile = session.Field[new GridPos(3, 1)];
        Assert.That(defused, Is.True);
        Assert.That(tile.Mine!.State, Is.EqualTo(MineState.Defused));
        Assert.That(tile.IsFlagged, Is.False);
        Assert.That(session.Flags.Remaining, Is.EqualTo(1));
        Assert.That(session.Score.MinesDefused, Is.EqualTo(1));
    }

    [Test]
    public void Defuse_ReleasedEarly_IsCancelled()
    {
        var session = SessionFacingMine();
        session.ToggleFlag();
        session.BeginDefuse();
        session.Update(1.0);

        session.CancelDefuse();
        session.Update(2.0);

        Assert.That(session.Field[new GridPos(3, 1)].HasActiveMine, Is.True);
        Assert.That(session.Score.MinesDefused, Is.EqualTo(0));
    }

    [Test]
    public void Defuse_OnWrongFlag_CountsMistake()
    {
        var session = CreateSession(); // смотрит на пустую (2,1)
        session.ToggleFlag();
        session.BeginDefuse();

        session.Update(2.1);

        Assert.That(session.Score.WrongFlags, Is.EqualTo(1));
        Assert.That(session.Field[new GridPos(2, 1)].IsFlagged, Is.False);
    }

    [Test]
    public void DefusedMine_CellIsWalkable()
    {
        var session = SessionFacingMine();
        session.ToggleFlag();
        session.BeginDefuse();
        session.Update(2.1);

        session.Step(Direction.Right);

        Assert.That(session.Sapper.Cell, Is.EqualTo(new GridPos(3, 1)));
        Assert.That(session.Sapper.Armor, Is.EqualTo(3));
    }
}
