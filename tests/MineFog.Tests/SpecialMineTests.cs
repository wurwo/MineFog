using MineFog.Model;

namespace MineFog.Tests;

public class TripwireTests
{
    // Растяжка по вертикали в столбце 3, строки 0–2. Сапёр в (1,1) смотрит вправо.
    private static GameSession CreateSession(int beamLength = 4) => TestFields.Session(
        new SessionOptions(BeamLength: beamLength),
        "...|..",
        ".S.|..",
        "...|..",
        "......",
        ".....E");

    [Test]
    public void Parser_BuildsOneTripwireFromVerticalRun()
    {
        var field = CreateSession().Field;

        var wire = field.Mines.OfType<Tripwire>().Single();
        Assert.That(wire.CoveredCells(), Is.EqualTo(new[] { new GridPos(3, 0), new GridPos(3, 1), new GridPos(3, 2) }));
        Assert.That(wire.IsHorizontal, Is.False);
    }

    [Test]
    public void Detector_DoesNotSeeTripwire()
    {
        var session = CreateSession();

        session.Step(Direction.Right); // (2,1) рядом со всей растяжкой

        Assert.That(session.CurrentReading, Is.EqualTo(0));
        Assert.That(session.Flags.Total, Is.EqualTo(0));
    }

    [Test]
    public void Tripwire_InBeam_IsSpottedAndBlocksWay()
    {
        var session = CreateSession(beamLength: 1); // из (1,1) луч не достаёт до растяжки
        var spotted = 0;
        session.TripwireSpotted += (_, _) => spotted++;

        Assert.That(session.Field[new GridPos(3, 1)].IsMineRevealed, Is.False);
        session.Step(Direction.Right); // теперь луч светит на растяжку
        session.Step(Direction.Right); // шаг на растяжку не делается

        Assert.That(spotted, Is.EqualTo(1));
        Assert.That(session.Field[new GridPos(3, 0)].IsMineRevealed, Is.True);
        Assert.That(session.Sapper.Cell, Is.EqualTo(new GridPos(2, 1)));
        Assert.That(session.Sapper.Armor, Is.EqualTo(3));
    }

    [Test]
    public void Tripwire_WithoutLight_IsNotSpotted()
    {
        var session = CreateSession(beamLength: 0);

        Assert.That(session.Field[new GridPos(3, 1)].IsMineRevealed, Is.False);
    }

    [Test]
    public void SteppingOnHiddenTripwire_Explodes()
    {
        var session = CreateSession(beamLength: 0);

        session.Step(Direction.Right);
        session.Step(Direction.Right);

        Assert.That(session.Sapper.Armor, Is.EqualTo(2));
        Assert.That(session.Field[new GridPos(3, 1)].HasCrater, Is.True);
        Assert.That(session.Field[new GridPos(3, 0)].HasActiveMine, Is.False);
    }

    [Test]
    public void CuttingTripwire_FreesTheWay()
    {
        var session = CreateSession();
        session.Step(Direction.Right);
        Mine? cut = null;
        session.MineDefused += (_, e) => cut = e.Mine;

        Assert.That(session.BeginDefuse(), Is.True); // флажок не нужен: растяжку видно
        session.Update(2.1);
        session.Step(Direction.Right);

        Assert.That(cut, Is.InstanceOf<Tripwire>());
        Assert.That(session.Sapper.Cell, Is.EqualTo(new GridPos(3, 1)));
        Assert.That(session.Sapper.Armor, Is.EqualTo(3));
        Assert.That(session.Score.MinesDefused, Is.EqualTo(1));
    }

    [Test]
    public void DiagonalTripwire_IsRejected()
    {
        Assert.Throws<ArgumentException>(() => new Tripwire(new GridPos(0, 0), new GridPos(2, 2)));
    }
}

public class ProximityMineTests
{
    // Мина с датчиком в (3,1). Сапёр в (1,1) смотрит вправо.
    private static GameSession CreateSession() => TestFields.Session(
        ".......",
        ".S.P...",
        ".......",
        "......E");

    [Test]
    public void ApproachingMine_StartsTicking()
    {
        var session = CreateSession();
        var armed = false;
        session.ProximityArmed += (_, _) => armed = true;

        session.Step(Direction.Right); // (2,1) — рядом с миной
        session.Update(0.01);

        var mine = session.Field.Mines.OfType<ProximityMine>().Single();
        Assert.That(armed, Is.True);
        Assert.That(mine.IsTicking, Is.True);
        Assert.That(session.MostUrgentTickingMine(), Is.SameAs(mine));
    }

    [Test]
    public void StayingNear_ExplodesAfterThreeSeconds()
    {
        var session = CreateSession();
        session.Step(Direction.Right);
        session.Update(0.01);

        session.Update(2.0);
        Assert.That(session.Sapper.Armor, Is.EqualTo(3));
        session.Update(1.1);

        Assert.That(session.Sapper.Armor, Is.EqualTo(2));
        Assert.That(session.Field[new GridPos(3, 1)].HasCrater, Is.True);
    }

    [Test]
    public void WalkingAway_ResetsFuse()
    {
        var session = CreateSession();
        session.Step(Direction.Right);
        session.Update(1.0);

        session.Step(Direction.Left); // обратно в (1,1), вне радиуса
        session.Update(5.0);

        var mine = session.Field.Mines.OfType<ProximityMine>().Single();
        Assert.That(mine.IsTicking, Is.False);
        Assert.That(mine.IsActive, Is.True);
        Assert.That(session.Sapper.Armor, Is.EqualTo(3));
    }

    [Test]
    public void FlagAndDefuse_InTime_SavesSapper()
    {
        var session = CreateSession();
        session.Step(Direction.Right);
        session.ToggleFlag();
        session.BeginDefuse();

        session.Update(2.1);
        session.Update(2.0);

        var mine = session.Field.Mines.OfType<ProximityMine>().Single();
        Assert.That(mine.State, Is.EqualTo(MineState.Defused));
        Assert.That(mine.IsTicking, Is.False);
        Assert.That(session.Sapper.Armor, Is.EqualTo(3));
    }

    [Test]
    public void Detector_CountsProximityMine()
    {
        var session = CreateSession();

        session.Step(Direction.Right);

        Assert.That(session.CurrentReading, Is.EqualTo(1));
    }
}
