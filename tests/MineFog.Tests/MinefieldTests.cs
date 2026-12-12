using MineFog.Model;

namespace MineFog.Tests;

public class MinefieldTests
{
    [Test]
    public void Detector_NextToTwoMines_ShowsTwo()
    {
        var field = TestFields.Field(
            "S.....",
            "......",
            "....*.",
            "...*..",
            ".....E");

        Assert.That(new MineDetector().Scan(field, new GridPos(4, 3)), Is.EqualTo(2));
    }

    [Test]
    public void Detector_FarFromMines_ShowsZero()
    {
        var field = TestFields.Field(
            "S.....",
            "......",
            ".....*",
            "......",
            ".....E");

        Assert.That(new MineDetector().Scan(field, new GridPos(1, 1)), Is.EqualTo(0));
    }

    [Test]
    public void AddMine_OnStone_Throws()
    {
        var field = TestFields.Field(
            "S...",
            "....",
            "...#",
            "...E");

        Assert.Throws<InvalidOperationException>(() => field.AddMine(new LandMine(new GridPos(3, 2))));
    }

    [Test]
    public void AddMine_InStartZone_Throws()
    {
        var field = TestFields.Field(
            "S...",
            "....",
            "....",
            "...E");

        Assert.Throws<InvalidOperationException>(() => field.AddMine(new LandMine(new GridPos(1, 1))));
    }

    [Test]
    public void GridPos_Neighbors8_GivesEightCells()
    {
        var neighbors = new GridPos(5, 5).Neighbors8().ToList();

        Assert.That(neighbors, Has.Count.EqualTo(8));
        Assert.That(neighbors, Does.Not.Contain(new GridPos(5, 5)));
    }

    [Test]
    public void LandMine_ExplodesOnlyInItsCell()
    {
        var mine = new LandMine(new GridPos(2, 2));

        Assert.That(mine.ShouldExplodeOnEnter(new GridPos(2, 2)), Is.True);
        Assert.That(mine.ShouldExplodeOnEnter(new GridPos(2, 3)), Is.False);
    }

    [Test]
    public void DefusedMine_DoesNotExplode()
    {
        var mine = new LandMine(new GridPos(2, 2));
        mine.Defuse();

        Assert.That(mine.ShouldExplodeOnEnter(new GridPos(2, 2)), Is.False);
        Assert.That(mine.State, Is.EqualTo(MineState.Defused));
    }
}

public class PathFinderTests
{
    [Test]
    public void FindPath_GoesAroundBlockedCells()
    {
        var field = TestFields.Field(
            "S.#.",
            "..#.",
            "....",
            "..*E");

        var path = PathFinder.FindPath(field, field.Start, field.Exit, t => !t.HasActiveMine && t.Terrain != TerrainType.Stone);

        Assert.That(path[0], Is.EqualTo(field.Start));
        Assert.That(path[^1], Is.EqualTo(field.Exit));
        Assert.That(path, Has.Count.EqualTo(7));
        Assert.That(path, Does.Not.Contain(new GridPos(2, 3)));
    }

    [Test]
    public void FindPath_WithoutWay_IsEmpty()
    {
        var field = TestFields.Field(
            "S.T.",
            "..T.",
            "TTT.",
            "...E");

        Assert.That(PathFinder.FindPath(field, field.Start, field.Exit, t => t.Terrain.IsWalkable()), Is.Empty);
    }
}
