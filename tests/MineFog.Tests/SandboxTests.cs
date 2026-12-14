using MineFog.Model;

namespace MineFog.Tests;

public class SandboxTests
{
    [TestCase(Difficulty.Novice)]
    [TestCase(Difficulty.Sapper)]
    [TestCase(Difficulty.Veteran)]
    public void Generator_MakesFieldOfRightSize_WithRightMines_AndSolvable(Difficulty difficulty)
    {
        var settings = DifficultySettings.For(difficulty);

        var generator = new SandboxGenerator(seed: 42);
        var field = generator.Generate(settings);

        Assert.That(field.Width, Is.EqualTo(settings.Width));
        Assert.That(field.Height, Is.EqualTo(settings.Height));
        Assert.That(field.Mines, Has.Count.EqualTo(settings.MineCount));
        Assert.That(field.Mines.OfType<Tripwire>().Count(), Is.EqualTo(settings.TripwireCount));
        Assert.That(field.Mines.OfType<ProximityMine>().Count(), Is.EqualTo(settings.ProximityMineCount));
        Assert.That(new Solver().CanClearWithoutGuessing(field), Is.True);
        TestContext.Out.WriteLine($"{difficulty}: попыток {generator.LastAttempts}");
    }

    [Test]
    public void Generator_WithSameSeed_GivesSameField()
    {
        var settings = DifficultySettings.For(Difficulty.Novice);

        var a = new SandboxGenerator(seed: 7).Generate(settings);
        var b = new SandboxGenerator(seed: 7).Generate(settings);

        Assert.That(a.Mines.Select(m => m.Position), Is.EqualTo(b.Mines.Select(m => m.Position)));
    }

    [Test]
    public void Novice_HasOnlyLandMines()
    {
        var field = new SandboxGenerator(seed: 1).Generate(DifficultySettings.For(Difficulty.Novice));

        Assert.That(field.Mines, Is.All.InstanceOf<LandMine>());
        Assert.That(field.HasExit, Is.False);
    }

    [Test]
    public void Sandbox_WinsWhenLastMineDefused()
    {
        // Одна мина справа от сапёра, выхода нет (E на старте не нужен).
        var field = TestFields.Field(
            "S...",
            "....",
            "...*",
            "...E");
        var session = new GameSession(field, new SessionOptions(), new ClearAllMinesGoal());
        session.Step(Direction.Down);
        session.Step(Direction.Down);
        session.Step(Direction.Right);
        session.Step(Direction.Right); // (2,2), мина справа в (3,2)
        Assert.That(session.State, Is.EqualTo(SessionState.Playing));

        session.ToggleFlag();
        session.BeginDefuse();
        session.Update(2.1);

        Assert.That(session.State, Is.EqualTo(SessionState.Won));
    }

    [Test]
    public void ClearSolver_FailsWhenMineCannotBeDetermined()
    {
        // Мины за стеной из деревьев: к ним не подойти, про них ничего не узнать.
        var field = TestFields.Field(
            "S.T..",
            "..T..",
            "TTT.*",
            "...*E");

        Assert.That(new Solver().CanClearWithoutGuessing(field), Is.False);
    }

    [Test]
    public void Records_KeepBestTimePerDifficulty()
    {
        var records = new RecordTable();

        Assert.That(records.TrySetRecord(Difficulty.Novice, 120), Is.True);
        Assert.That(records.TrySetRecord(Difficulty.Novice, 150), Is.False);
        Assert.That(records.TrySetRecord(Difficulty.Novice, 90), Is.True);

        Assert.That(records.GetBestTime(Difficulty.Novice), Is.EqualTo(90));
        Assert.That(records.GetBestTime(Difficulty.Veteran), Is.Null);
    }

    [Test]
    public void DifficultyTable_MatchesSpecification()
    {
        var veteran = DifficultySettings.For(Difficulty.Veteran);

        Assert.That((veteran.Width, veteran.Height, veteran.MineCount), Is.EqualTo((20, 20, 60)));
        Assert.That((veteran.ProbeCharges, veteran.Armor, veteran.BeamLength), Is.EqualTo((1, 1, 3)));
    }
}
