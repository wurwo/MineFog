using MineFog.Model;

namespace MineFog.Tests;

public class VisibilityTests
{
    private static GameSession CreateSession() => TestFields.Session(
        new SessionOptions(BeamLength: 4),
        "..........",
        ".S........",
        "..........",
        "..........",
        ".........E",
        ".........*");

    [Test]
    public void NeighborCells_AreVisible()
    {
        var session = CreateSession();

        Assert.That(session.Visibility.IsVisible(new GridPos(0, 0)), Is.True);
        Assert.That(session.Visibility.IsVisible(new GridPos(2, 2)), Is.True);
    }

    [Test]
    public void Beam_LightsFourCellsInFacingDirection()
    {
        var session = CreateSession(); // смотрит вправо

        Assert.That(session.Visibility.IsLit(new GridPos(5, 1)), Is.True);
        Assert.That(session.Visibility.IsLit(new GridPos(6, 1)), Is.False);
    }

    [Test]
    public void FarCellBehind_IsHiddenInFog()
    {
        var session = CreateSession();

        Assert.That(session.Visibility.IsVisible(new GridPos(1, 4)), Is.False);
        Assert.That(session.Visibility.IsExplored(new GridPos(1, 4)), Is.False);
    }

    [Test]
    public void Turning_MovesBeam_ButKeepsExploredCells()
    {
        var session = CreateSession();

        session.Step(Direction.Down); // теперь смотрит вниз из (1,2)

        Assert.That(session.Visibility.IsLit(new GridPos(5, 1)), Is.False);
        Assert.That(session.Visibility.IsExplored(new GridPos(5, 1)), Is.True);
        Assert.That(session.Visibility.IsLit(new GridPos(1, 5)), Is.True);
    }
}
