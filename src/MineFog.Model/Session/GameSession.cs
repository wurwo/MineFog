namespace MineFog.Model;

/// <summary>
/// Одна попытка прохождения уровня. Единственная точка входа для контроллера:
/// у каждого действия игрока есть свой метод, а Update двигает мир на шаг.
/// Время приходит снаружи параметром, поэтому модель тестируется без окна и таймера.
/// </summary>
public sealed class GameSession
{
    public GameSession(Minefield field, SessionOptions options, ILevelGoal goal, GridPos? dogStart = null)
    {
        Field = field ?? throw new ArgumentNullException(nameof(field));
        Options = options ?? throw new ArgumentNullException(nameof(options));
        Goal = goal ?? throw new ArgumentNullException(nameof(goal));
        Sapper = new Sapper(field.Start, options.Armor);
        Probe = new Probe(options.ProbeCharges);
        Flags = new FlagPouch(field.Mines.Count(m => m.IsDetectable));
        Flashlight = new Flashlight(options.BeamLength);
        Visibility = new VisibilityMap(field.Width, field.Height);
        if (dogStart is { } dogCell)
        {
            if (!field.Contains(dogCell) || field[dogCell].Mine != null)
                throw new ArgumentException("Пёс должен сидеть на клетке без мины внутри поля.", nameof(dogStart));
            Dog = new Dog(dogCell);
        }

        EnterCell(field.Start);
    }

    public Minefield Field { get; }
    public SessionOptions Options { get; }
    public ILevelGoal Goal { get; }
    public Sapper Sapper { get; }
    public MineDetector Detector { get; } = new();
    public Flashlight Flashlight { get; }
    public Probe Probe { get; }
    public DefuseAction Defuse { get; } = new();
    public FlagPouch Flags { get; }
    public VisibilityMap Visibility { get; }
    public ScoreTracker Score { get; } = new();

    /// <summary>Потерявшийся пёс (только на уровне с псом).</summary>
    public Dog? Dog { get; }
    public SessionState State { get; private set; } = SessionState.Playing;

    /// <summary>Показание детектора в клетке, где стоит сапёр.</summary>
    public int CurrentReading => Field[Sapper.Cell].DetectorReading ?? 0;

    public bool IsBusy => Probe.IsRunning || Defuse.IsRunning;

    public event EventHandler<CellEnteredEventArgs>? CellEntered;
    public event EventHandler<CellEventArgs>? Exploded;
    public event EventHandler? ArmorLost;
    public event EventHandler<CellEventArgs>? ProbeStarted;
    public event EventHandler<ProbeResultEventArgs>? ProbeFinished;
    public event EventHandler<FlagEventArgs>? FlagToggled;
    public event EventHandler<CellEventArgs>? DefuseStarted;
    public event EventHandler<CellEventArgs>? DefuseCancelled;
    public event EventHandler<DefuseResultEventArgs>? MineDefused;
    public event EventHandler<MineEventArgs>? ProximityArmed;
    public event EventHandler<MineEventArgs>? TripwireSpotted;
    public event EventHandler? DogJoined;
    public event EventHandler? LevelWon;
    public event EventHandler? LevelLost;

    /// <summary>
    /// Шаг в сторону direction: сапёр сразу поворачивается и идёт в соседнюю клетку, если туда можно.
    /// Контроллер вызывает метод каждый кадр, пока зажата стрелка, поэтому сапёр идёт непрерывно.
    /// Начатая проверка щупом или разминирование при этом отменяются.
    /// </summary>
    public void Move(Direction direction)
    {
        if (!Turn(direction))
            return;
        var next = Sapper.Cell.Offset(direction);
        if (Field.Contains(next) && !Field[next].BlocksMovement && !IsDogWaitingAt(next))
            Sapper.StartStep(next);
    }

    /// <summary>
    /// Повернуться на месте, не сходя с клетки: так можно посмотреть на опасную клетку
    /// (для флажка, щупа или разминирования), не наступая на неё.
    /// </summary>
    public bool Turn(Direction direction)
    {
        if (State != SessionState.Playing || Sapper.IsMoving)
            return false;
        CancelActions();
        if (Sapper.Facing != direction)
        {
            Sapper.TurnTo(direction);
            UpdateVisibility();
        }

        return true;
    }

    /// <summary>Щуп: начать проверку клетки перед сапёром. Возвращает false, если нельзя.</summary>
    public bool UseProbe()
    {
        if (!CanActOnFacingCell(out var tile) || !Probe.CanUse())
            return false;
        if (tile.IsVisited || tile.IsProbedSafe || tile.IsMineRevealed || tile.Terrain.IsSafe())
            return false;
        Probe.Begin(tile.Position);
        ProbeStarted?.Invoke(this, new CellEventArgs(tile.Position));
        return true;
    }

    /// <summary>Поставить или снять флажок на клетке перед сапёром.</summary>
    public bool ToggleFlag()
    {
        if (!CanActOnFacingCell(out var tile))
            return false;
        if (tile.IsFlagged)
        {
            Flags.Remove(tile);
            FlagToggled?.Invoke(this, new FlagEventArgs(tile.Position, placed: false));
            return true;
        }

        if (!Flags.TryPlace(tile))
            return false;
        FlagToggled?.Invoke(this, new FlagEventArgs(tile.Position, placed: true));
        return true;
    }

    /// <summary>
    /// Начать разминирование клетки перед сапёром (удержание клавиши).
    /// Разминировать можно только клетку с флажком или мину, найденную щупом:
    /// иначе разминирование стало бы бесплатной проверкой клетки.
    /// </summary>
    public bool BeginDefuse()
    {
        if (!CanActOnFacingCell(out var tile))
            return false;
        var canDefuse = tile.IsFlagged || (tile.IsMineRevealed && tile.HasActiveMine);
        if (!canDefuse)
            return false;
        Defuse.Begin(tile.Position);
        DefuseStarted?.Invoke(this, new CellEventArgs(tile.Position));
        return true;
    }

    /// <summary>Игрок отпустил клавишу раньше времени.</summary>
    public void CancelDefuse()
    {
        if (!Defuse.IsRunning)
            return;
        var target = Defuse.Target;
        Defuse.Cancel();
        DefuseCancelled?.Invoke(this, new CellEventArgs(target));
    }

    /// <summary>Один шаг симуляции мира.</summary>
    public void Update(double deltaSeconds)
    {
        if (State != SessionState.Playing || deltaSeconds <= 0)
            return;
        Score.AddTime(deltaSeconds);

        if (Sapper.Update(deltaSeconds))
            OnSapperArrived();
        if (State != SessionState.Playing)
            return;

        UpdateMines(deltaSeconds);
        if (State != SessionState.Playing)
            return;
        Dog?.Update(deltaSeconds);

        if (Probe.Update(deltaSeconds))
            FinishProbe();
        if (Defuse.Update(deltaSeconds))
            FinishDefuse();
    }

    /// <summary>Самые опасные мины с датчиком, которые сейчас тикают (для звука и отсчёта на экране).</summary>
    public ProximityMine? MostUrgentTickingMine() =>
        Field.Mines.OfType<ProximityMine>().Where(m => m.IsTicking).MinBy(m => m.TimeLeft);

    public void Pause()
    {
        if (State == SessionState.Playing)
            State = SessionState.Paused;
    }

    public void Resume()
    {
        if (State == SessionState.Paused)
            State = SessionState.Playing;
    }

    private bool CanActOnFacingCell(out Tile tile)
    {
        tile = null!;
        if (State != SessionState.Playing || Sapper.IsMoving || IsBusy)
            return false;
        var target = Sapper.FacingCell();
        if (!Field.Contains(target))
            return false;
        tile = Field[target];
        return true;
    }

    /// <summary>Пёс, который ещё не присоединился, занимает свою клетку.</summary>
    private bool IsDogWaitingAt(GridPos cell) => Dog is { IsFollowing: false } dog && dog.Cell == cell;

    private void CancelActions()
    {
        if (Probe.IsRunning)
            Probe.Cancel();
        CancelDefuse();
    }

    private void OnSapperArrived()
    {
        if (Sapper.IsKnockedBack)
        {
            Sapper.FinishKnockback();
            UpdateVisibility();
            return;
        }

        var cell = Sapper.Cell;
        var mine = Field[cell].Mine;
        if (mine != null && mine.ShouldExplodeOnEnter(cell))
        {
            Explode(mine, cell);
            return;
        }

        Dog?.OnSapperLeft(Sapper.PreviousCell);
        EnterCell(cell);
        if (Dog != null && Dog.TryJoin(cell))
            DogJoined?.Invoke(this, EventArgs.Empty);
        if (Goal.IsAchieved(this))
            Win();
    }

    private void EnterCell(GridPos cell)
    {
        var tile = Field[cell];
        var reading = Detector.Scan(Field, cell);
        tile.DetectorReading = reading;
        UpdateVisibility();
        CellEntered?.Invoke(this, new CellEnteredEventArgs(cell, reading, tile.Terrain));
    }

    private void UpdateMines(double deltaSeconds)
    {
        foreach (var mine in Field.Mines.Where(m => m.IsActive).ToList())
        {
            if (mine is ProximityMine proximity && proximity.TryArm(Sapper.Cell))
            {
                ProximityArmed?.Invoke(this, new MineEventArgs(proximity));
                continue; // отсчёт пойдёт со следующего кадра
            }

            if (mine.Update(deltaSeconds, Sapper.Cell))
            {
                Explode(mine, mine.Position);
                if (State != SessionState.Playing)
                    return;
            }
        }
    }

    /// <summary>Взрыв мины; blastCell — клетка, где осталась воронка (у растяжки — куда наступили).</summary>
    private void Explode(Mine mine, GridPos blastCell)
    {
        mine.Explode();
        foreach (var cell in mine.CoveredCells())
            Field[cell].IsMineRevealed = false;
        Field[blastCell].HasCrater = true;
        Score.RegisterExplosion();
        Exploded?.Invoke(this, new CellEventArgs(blastCell));

        Sapper.TakeHit();
        ArmorLost?.Invoke(this, EventArgs.Empty);
        if (Sapper.Armor == 0)
        {
            State = SessionState.Lost;
            LevelLost?.Invoke(this, EventArgs.Empty);
            return;
        }

        CancelActions();
        Sapper.StartKnockback();
        if (Goal.IsAchieved(this))
            Win();
    }

    private void FinishProbe()
    {
        var tile = Field[Probe.Target];
        var foundMine = tile.HasActiveMine;
        if (foundMine)
            tile.IsMineRevealed = true;
        else
            tile.IsProbedSafe = true;
        ProbeFinished?.Invoke(this, new ProbeResultEventArgs(tile.Position, foundMine));
    }

    private void FinishDefuse()
    {
        var tile = Field[Defuse.Target];
        Flags.Remove(tile);
        var mine = tile.HasActiveMine ? tile.Mine : null;
        if (mine != null)
        {
            mine.Defuse();
            tile.IsMineRevealed = true;
            Score.RegisterDefused();
        }
        else
        {
            Score.RegisterWrongFlag();
        }

        MineDefused?.Invoke(this, new DefuseResultEventArgs(tile.Position, mine));
        if (Goal.IsAchieved(this))
            Win();
    }

    private void Win()
    {
        var wrongFlags = Field.AllTiles().Count(t => t.IsFlagged && !t.HasActiveMine);
        for (var i = 0; i < wrongFlags; i++)
            Score.RegisterWrongFlag();
        State = SessionState.Won;
        LevelWon?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Пересчитывает туман и замечает растяжки, попавшие в луч фонаря.</summary>
    private void UpdateVisibility()
    {
        Visibility.Recalculate(Field, Sapper.Cell, Sapper.Facing, Flashlight);
        foreach (var wire in Field.Mines.OfType<Tripwire>())
        {
            var cells = wire.CoveredCells().ToList();
            if (!wire.IsActive || Field[wire.Position].IsMineRevealed || !cells.Any(Visibility.IsLit))
                continue;
            foreach (var cell in cells)
                Field[cell].IsMineRevealed = true;
            TripwireSpotted?.Invoke(this, new MineEventArgs(wire));
        }
    }
}
