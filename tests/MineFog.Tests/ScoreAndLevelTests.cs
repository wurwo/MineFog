using MineFog.Model;

namespace MineFog.Tests;

public class ScoreTests
{
    [Test]
    public void FastRunWithoutMistakes_GivesThreeStars()
    {
        var score = new ScoreTracker();
        score.AddTime(40);

        Assert.That(score.CalculateStars(parTimeSeconds: 90), Is.EqualTo(3));
    }

    [Test]
    public void SlowRunWithExplosion_GivesOneStar()
    {
        var score = new ScoreTracker();
        score.AddTime(120);
        score.RegisterExplosion();

        Assert.That(score.CalculateStars(parTimeSeconds: 90), Is.EqualTo(1));
    }

    [Test]
    public void WrongFlagLeftOnField_CountsAsMistakeOnWin()
    {
        var session = TestFields.Session(
            "S..E",
            "....",
            "....",
            "...*");
        session.Face(Direction.Down);
        session.ToggleFlag(); // флажок на пустую (0,1)

        session.Step(Direction.Right);
        session.Step(Direction.Right);
        session.Step(Direction.Right);

        Assert.That(session.State, Is.EqualTo(SessionState.Won));
        Assert.That(session.Score.WrongFlags, Is.EqualTo(1));
        Assert.That(session.Score.ToResult("test", 90).Stars, Is.EqualTo(2));
    }
}

public class LevelParserTests
{
    private const string Text = """
        // комментарий
        id: demo
        title: Демо
        par: 60
        probe: 2
        armor: 1
        beam: 3
        fog: dense
        about: Короткое описание
        note: Первая строка\nвторая
        map:
        S.#=_
        ..L..
        ..*.E
        """;

    [Test]
    public void Parse_ReadsHeaderAndMap()
    {
        var level = LevelParser.Parse(Text);

        Assert.That(level.Id, Is.EqualTo("demo"));
        Assert.That(level.Title, Is.EqualTo("Демо"));
        Assert.That(level.ParTimeSeconds, Is.EqualTo(60));
        Assert.That(level.ProbeCharges, Is.EqualTo(2));
        Assert.That(level.Armor, Is.EqualTo(1));
        Assert.That(level.BeamLength, Is.EqualTo(3));
        Assert.That(level.DenseFog, Is.True);
        Assert.That(level.Summary, Is.EqualTo("Короткое описание"));
        Assert.That(level.NoteText, Is.EqualTo("Первая строка\nвторая"));
        Assert.That(level.MapRows, Has.Count.EqualTo(3));
    }

    [Test]
    public void BuildField_PlacesTerrainMinesStartAndExit()
    {
        var field = LevelParser.BuildField(LevelParser.Parse(Text));

        Assert.That(field.Width, Is.EqualTo(5));
        Assert.That(field.Height, Is.EqualTo(3));
        Assert.That(field.Start, Is.EqualTo(new GridPos(0, 0)));
        Assert.That(field.Exit, Is.EqualTo(new GridPos(4, 2)));
        Assert.That(field[new GridPos(2, 0)].Terrain, Is.EqualTo(TerrainType.Stone));
        Assert.That(field[new GridPos(3, 0)].Terrain, Is.EqualTo(TerrainType.Asphalt));
        Assert.That(field[new GridPos(4, 0)].Terrain, Is.EqualTo(TerrainType.Boardwalk));
        Assert.That(field[new GridPos(2, 1)].Terrain, Is.EqualTo(TerrainType.LooseGround));
        Assert.That(field.Mines, Has.Count.EqualTo(2));
    }

    [Test]
    public void Parse_WithoutMap_Throws()
    {
        Assert.Throws<FormatException>(() => LevelParser.Parse("id: x\ntitle: y"));
    }

    [Test]
    public void BuildField_WithTwoStarts_Throws()
    {
        var level = TestFields.Level("S..", ".S.", "..E");

        Assert.Throws<FormatException>(() => LevelParser.BuildField(level));
    }
}

public class SolverTests
{
    private static IEnumerable<string> LevelFiles() =>
        Directory.GetFiles(Path.Combine(TestContext.CurrentContext.TestDirectory, "Levels"), "*.txt")
            .OrderBy(f => f);

    [Test]
    public void ThreeStoryLevelsExist()
    {
        Assert.That(LevelFiles().Count(), Is.EqualTo(3));
    }

    [Test]
    public void TreesBlockSolver()
    {
        // Единственный проход к выходу закрыт деревьями.
        var field = TestFields.Field(
            "S..T..",
            "...T..",
            "...T.E");

        Assert.That(new Solver().CanReachExitWithoutGuessing(field), Is.False);
    }

    [TestCaseSource(nameof(LevelFiles))]
    public void EveryLevel_CanBeFinishedWithoutGuessing(string path)
    {
        var level = LevelParser.Parse(File.ReadAllText(path));
        var field = LevelParser.BuildField(level);

        Assert.That(new Solver().CanReachExitWithoutGuessing(field, LevelParser.FindDog(level)), Is.True, Path.GetFileName(path));
    }

    [TestCaseSource(nameof(LevelFiles))]
    public void EveryLevel_StartsSession(string path)
    {
        var session = SessionFactory.FromLevel(LevelParser.Parse(File.ReadAllText(path)));

        Assert.That(session.State, Is.EqualTo(SessionState.Playing));
    }

    [Test]
    public void FiftyFiftyField_IsNotSolvable()
    {
        // Проход к выходу — две клетки между деревьями, мина в одной из них.
        // Обе соседние цифры говорят «1», и какая клетка опасна — не узнать.
        var field = TestFields.Field(
            "S.TTT",
            "...*E",
            ".....",
            "..TTT");

        Assert.That(new Solver().CanReachExitWithoutGuessing(field), Is.False);
    }

    [Test]
    public void KnownMine_CanBeDefusedAndCrossed()
    {
        // Единственный путь лежит через мину под рыхлой землёй: её видно, её можно обезвредить и пройти.
        var field = TestFields.Field(
            "S.TTT",
            "...LE",
            "..TTT");

        Assert.That(new Solver().CanReachExitWithoutGuessing(field), Is.True);
    }

    [Test]
    public void SafeTerrain_HelpsSolver()
    {
        var field = TestFields.Field(
            "S...#E",
            "....*.",
            "......");

        Assert.That(new Solver().CanReachExitWithoutGuessing(field), Is.True);
    }
}

public class CampaignTests
{
    [Test]
    public void Complete_KeepsBestResult_AndMoveNextStopsAtEnd()
    {
        var campaign = new Campaign(new[] { TestFields.Level("S..", "...", "..E") });

        campaign.Complete(new LevelResult("test", 50, 0, 0, 2));
        campaign.Complete(new LevelResult("test", 70, 0, 2, 1));

        Assert.That(campaign.Results["test"].Stars, Is.EqualTo(2));
        Assert.That(campaign.MoveNext(), Is.False);
    }
}
