using System.Numerics;
using MineFog.Model;

namespace MineFog.WinForms.Rendering;

/// <summary>Рисует рельеф, предметы на земле, сапёра, луч фонаря и след из цифр.</summary>
public sealed class FieldRenderer(AssetLibrary assets)
{
    public const int CellSize = 64;
    private const double WalkFrameSeconds = 0.12;
    private static readonly int[] WalkFrames = { 1, 0, 2, 0 };

    private double walkTime;

    public void Update(double deltaSeconds, GameSession session)
    {
        walkTime = session.Sapper.IsMoving ? walkTime + deltaSeconds : 0;
    }

    /// <summary>Слои 1–3 из гайда: рельеф, предметы, сапёр. Рисуются до тумана.</summary>
    public void DrawGround(Graphics g, GameSession session, Point origin)
    {
        var field = session.Field;
        var revealAll = session.State == SessionState.Lost;
        foreach (var tile in field.AllTiles())
        {
            var rect = CellRect(tile.Position, origin);
            g.DrawImage(assets.GetSprite(TerrainSprite(tile, field)), rect);
            var objectSprite = ObjectSprite(tile, revealAll);
            if (objectSprite != null)
                g.DrawImage(assets.GetSprite(objectSprite), rect);
        }

        DrawSapper(g, session, origin);
    }

    /// <summary>Слои 5–7: луч фонаря, след из цифр и облачко детектора. Рисуются после тумана.</summary>
    public void DrawOverFog(Graphics g, GameSession session, Point origin)
    {
        DrawBeam(g, session, origin);
        foreach (var tile in session.Field.AllTiles())
            if (tile.DetectorReading is { } reading && tile.Position != session.Sapper.Cell)
                g.DrawImage(assets.GetSprite($"readings/reading_{reading}"), CellRect(tile.Position, origin));
        DrawActionProgress(g, session, origin);
        DrawDetectorBubble(g, session, origin);
    }

    public static Rectangle CellRect(GridPos pos, Point origin) =>
        new(origin.X + pos.X * CellSize, origin.Y + pos.Y * CellSize, CellSize, CellSize);

    /// <summary>Экранная точка сапёра, округлённая до чётных пикселей, чтобы спрайт не дрожал.</summary>
    public static Point SapperPixel(Vector2 position, Point origin) =>
        new(origin.X + RoundEven(position.X * CellSize), origin.Y + RoundEven(position.Y * CellSize));

    private static int RoundEven(float px) => (int)Math.Round(px / 2.0) * 2;

    private static string TerrainSprite(Tile tile, Minefield field)
    {
        if (tile.Position == field.Exit)
            return "tiles/exit";
        if (tile.HasCrater)
            return "tiles/crater";
        var variant = Math.Abs(tile.Position.X * 7 + tile.Position.Y * 13) % 3;
        return tile.Terrain switch
        {
            TerrainType.Stone => "tiles/stone",
            TerrainType.Asphalt => "tiles/asphalt",
            TerrainType.Boardwalk => "tiles/boardwalk",
            TerrainType.LooseGround => "tiles/loose_ground",
            _ when tile.IsVisited => $"tiles/grass_{variant}",
            _ => $"tiles/ground_{variant}"
        };
    }

    private static string? ObjectSprite(Tile tile, bool revealAll)
    {
        if (tile.Mine is { State: MineState.Defused })
            return "objects/landmine_defused";
        if (tile.IsFlagged)
            return "objects/flag";
        if (tile.HasActiveMine && (tile.IsMineRevealed || revealAll))
            return "objects/landmine";
        if (tile.IsProbedSafe && !tile.IsVisited)
            return "objects/probe_safe";
        return null;
    }

    private void DrawSapper(Graphics g, GameSession session, Point origin)
    {
        var sapper = session.Sapper;
        var frame = sapper.IsMoving && !sapper.IsKnockedBack
            ? WalkFrames[(int)(walkTime / WalkFrameSeconds) % WalkFrames.Length]
            : 0;
        var direction = sapper.Facing.ToString().ToLowerInvariant();
        var pixel = SapperPixel(sapper.Position, origin);
        g.DrawImage(assets.GetSprite($"sapper/sapper_{direction}_{frame}"),
            new Rectangle(pixel.X, pixel.Y, CellSize, CellSize));
    }

    private static void DrawBeam(Graphics g, GameSession session, Point origin)
    {
        var sapper = session.Sapper;
        var pixel = SapperPixel(sapper.Position, origin);
        var center = new PointF(pixel.X + CellSize / 2f, pixel.Y + CellSize / 2f);
        var (dx, dy) = sapper.Facing switch
        {
            Direction.Up => (0f, -1f),
            Direction.Down => (0f, 1f),
            Direction.Left => (-1f, 0f),
            _ => (1f, 0f)
        };
        var length = (session.Flashlight.BeamLength + 0.5f) * CellSize;
        var nearHalf = CellSize * 0.2f;
        var farHalf = CellSize * 1.5f;
        var start = new PointF(center.X + dx * CellSize * 0.4f, center.Y + dy * CellSize * 0.4f);
        var end = new PointF(center.X + dx * length, center.Y + dy * length);
        PointF Side(PointF p, float half, float sign) => new(p.X - dy * half * sign, p.Y + dx * half * sign);
        var polygon = new[] { Side(start, nearHalf, 1), Side(end, farHalf, 1), Side(end, farHalf, -1), Side(start, nearHalf, -1) };
        using var brush = new SolidBrush(Palette.Beam);
        g.FillPolygon(brush, polygon);
    }

    private void DrawDetectorBubble(Graphics g, GameSession session, Point origin)
    {
        if (session.Sapper.IsMoving)
            return;
        var pixel = SapperPixel(session.Sapper.Position, origin);
        var bubble = new Rectangle(pixel.X + 30, pixel.Y - 30, 48, 48);
        g.DrawImage(assets.GetSprite("hud/detector_bubble"), bubble);
        // Цифра в спрайте показания занимает середину клетки 64×64: рисуем его уменьшенным в центр облачка.
        var digit = new Rectangle(bubble.X + 6, bubble.Y + 4, 36, 36);
        g.DrawImage(assets.GetSprite($"readings/reading_{session.CurrentReading}"), digit);
    }

    private static void DrawActionProgress(Graphics g, GameSession session, Point origin)
    {
        TimedAction? action = session.Probe.IsRunning ? session.Probe : session.Defuse.IsRunning ? session.Defuse : null;
        if (action == null)
            return;
        var rect = CellRect(action.Target, origin);
        var color = action is Probe ? Palette.Accent : Palette.Safe;
        UiDraw.ProgressBar(g, new Rectangle(rect.X + 6, rect.Bottom - 12, rect.Width - 12, 8), action.Progress, color);
    }
}
