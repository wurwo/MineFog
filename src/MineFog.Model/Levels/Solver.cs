namespace MineFog.Model;

/// <summary>
/// Простой решатель: проверяет, что уровень проходится одной логикой, без угадывания и без щупа.
/// Знает то же, что игрок: цифры детектора в посещённых клетках, рельеф соседних клеток
/// (камень, асфальт и мостки безопасны, рыхлая земля — мина), растяжки перед собой (их можно перерезать)
/// и правило безопасной стартовой зоны. Мина с датчиком для решателя — обычная мина: от неё можно отойти.
/// </summary>
public sealed class Solver
{
    /// <param name="dog">Клетка пса: тогда нужно ещё подойти к псу вплотную.</param>
    public bool CanReachExitWithoutGuessing(Minefield field, GridPos? dog = null)
    {
        var knowledge = Explore(field, k => k.IsVisited(field.Exit) && (dog == null || k.VisitedNear(dog.Value)));
        return knowledge.IsVisited(field.Exit) && (dog == null || knowledge.VisitedNear(dog.Value));
    }

    /// <summary>
    /// Песочница: можно ли логикой найти и обезвредить все мины. Для каждой мины нужно знать, где она,
    /// и уметь встать к ней лицом с соседней по стороне клетки; растяжку нужно увидеть перед собой.
    /// </summary>
    public bool CanClearWithoutGuessing(Minefield field)
    {
        var knowledge = Explore(field, _ => false);
        return field.Mines.All(knowledge.CanNeutralize);
    }

    private static Knowledge Explore(Minefield field, Func<Knowledge, bool> done)
    {
        var knowledge = new Knowledge(field);
        knowledge.Visit(field.Start);
        while (true)
        {
            var changed = knowledge.LearnFromTerrain();
            changed |= knowledge.LearnFromReadings();
            changed |= knowledge.LearnFromReadingPairs();
            changed |= knowledge.VisitReachableSafeCells();
            if (done(knowledge) || !changed)
                return knowledge;
        }
    }

    private sealed class Knowledge
    {
        private readonly Minefield field;
        private readonly HashSet<GridPos> visited = new();
        private readonly HashSet<GridPos> safe = new();
        private readonly HashSet<GridPos> mines = new();

        public Knowledge(Minefield field)
        {
            this.field = field;
            foreach (var tile in field.AllTiles())
                if (field.IsInStartZone(tile.Position))
                    safe.Add(tile.Position);
        }

        public bool IsVisited(GridPos pos) => visited.Contains(pos);

        public bool VisitedNear(GridPos pos) => visited.Any(v => v.ChebyshevDistance(pos) <= 1);

        /// <summary>Мину можно обезвредить (растяжку — перерезать): о ней известно, и к ней можно встать лицом.</summary>
        public bool CanNeutralize(Mine mine) => mine is Tripwire
            ? mine.CoveredCells().Any(c => c.Neighbors4().Any(visited.Contains))
            : mines.Contains(mine.Position) && mine.Position.Neighbors4().Any(visited.Contains);

        public void Visit(GridPos pos)
        {
            visited.Add(pos);
            safe.Add(pos);
        }

        public bool LearnFromTerrain()
        {
            var changed = false;
            foreach (var cell in visited.ToList())
                foreach (var n in field.NeighborsInside(cell))
                {
                    var terrain = field[n].Terrain;
                    if (terrain.IsSafe())
                        changed |= safe.Add(n);
                    else if (terrain == TerrainType.LooseGround)
                        changed |= mines.Add(n);
                }

            // Растяжку перед собой игрок видит в луче и может перерезать: после этого клетка безопасна.
            foreach (var cell in visited.ToList())
                foreach (var n in cell.Neighbors4().Where(field.Contains))
                    if (field[n].Mine is Tripwire)
                        changed |= safe.Add(n);

            return changed;
        }

        public bool LearnFromReadings()
        {
            var changed = false;
            foreach (var cell in visited.ToList())
            {
                var (unknown, minesLeft) = Constraint(cell);
                if (unknown.Count == 0)
                    continue;
                if (minesLeft == 0)
                    changed |= MarkAll(unknown, safe);
                else if (minesLeft == unknown.Count)
                    changed |= MarkAll(unknown, mines);
            }

            return changed;
        }

        /// <summary>Правило подмножества: если неизвестные клетки A входят в B, разница B\A содержит ровно (мин B − мин A).</summary>
        public bool LearnFromReadingPairs()
        {
            var changed = false;
            var constraints = visited
                .Select(Constraint)
                .Where(c => c.Unknown.Count > 0)
                .ToList();
            foreach (var a in constraints)
                foreach (var b in constraints)
                {
                    if (a.Unknown.Count >= b.Unknown.Count || !a.Unknown.IsSubsetOf(b.Unknown))
                        continue;
                    var difference = b.Unknown.Except(a.Unknown).ToList();
                    var minesInDifference = b.MinesLeft - a.MinesLeft;
                    if (minesInDifference == 0)
                        changed |= MarkAll(difference, safe);
                    else if (minesInDifference == difference.Count)
                        changed |= MarkAll(difference, mines);
                }

            return changed;
        }

        /// <summary>
        /// Идёт во все безопасные клетки, до которых можно дойти шагами по сторонам.
        /// Известную мину рядом можно пометить флажком и обезвредить — после этого через неё тоже можно пройти.
        /// </summary>
        public bool VisitReachableSafeCells()
        {
            var changed = false;
            var queue = new Queue<GridPos>(visited);
            var seen = new HashSet<GridPos>(visited);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                foreach (var next in cell.Neighbors4())
                {
                    if (!field.Contains(next) || !(safe.Contains(next) || mines.Contains(next))
                        || !field[next].Terrain.IsWalkable() || !seen.Add(next))
                        continue;
                    if (visited.Add(next))
                        changed = true;
                    queue.Enqueue(next);
                }
            }

            return changed;
        }

        private (HashSet<GridPos> Unknown, int MinesLeft) Constraint(GridPos cell)
        {
            var unknown = new HashSet<GridPos>();
            var knownMines = 0;
            foreach (var n in field.NeighborsInside(cell))
            {
                if (mines.Contains(n))
                    knownMines++;
                else if (!safe.Contains(n))
                    unknown.Add(n);
            }

            return (unknown, field.CountDetectableMinesAround(cell) - knownMines);
        }

        private static bool MarkAll(IEnumerable<GridPos> cells, HashSet<GridPos> target)
        {
            var changed = false;
            foreach (var cell in cells)
                changed |= target.Add(cell);
            return changed;
        }
    }
}
