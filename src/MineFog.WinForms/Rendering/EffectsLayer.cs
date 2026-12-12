using System.Drawing.Drawing2D;
using MineFog.Model;

namespace MineFog.WinForms.Rendering;

/// <summary>
/// Эффекты, о которых модель ничего не знает: взрыв, тряска экрана, красная виньетка.
/// Подписан на события сессии.
/// </summary>
public sealed class EffectsLayer(AssetLibrary assets)
{
    private const double ShakeDuration = 0.45;
    private const double ShakeAmplitude = 9;
    private const double ExplosionFrameSeconds = 0.08;
    private const int ExplosionFrames = 4;

    private readonly Random random = new();
    private double shakeTimeLeft;
    private double vignetteAlpha;
    private GridPos? explosionCell;
    private double explosionTime;

    public void Subscribe(GameSession session) => session.Exploded += OnExploded;
    public void Unsubscribe(GameSession session) => session.Exploded -= OnExploded;

    private void OnExploded(object? sender, CellEventArgs e)
    {
        shakeTimeLeft = ShakeDuration;
        vignetteAlpha = 170;
        explosionCell = e.Cell;
        explosionTime = 0;
    }

    public void Update(double deltaSeconds)
    {
        shakeTimeLeft = Math.Max(0, shakeTimeLeft - deltaSeconds);
        vignetteAlpha = Math.Max(0, vignetteAlpha - deltaSeconds * 140);
        if (explosionCell == null)
            return;
        explosionTime += deltaSeconds;
        if (explosionTime >= ExplosionFrames * ExplosionFrameSeconds)
            explosionCell = null;
    }

    /// <summary>Сдвиг всей сцены при тряске.</summary>
    public Point GetShakeOffset()
    {
        if (shakeTimeLeft <= 0)
            return Point.Empty;
        var power = ShakeAmplitude * shakeTimeLeft / ShakeDuration;
        return new Point((int)((random.NextDouble() * 2 - 1) * power), (int)((random.NextDouble() * 2 - 1) * power));
    }

    public void DrawWorld(Graphics g, Point origin)
    {
        if (explosionCell is not { } cell)
            return;
        var frame = Math.Min(ExplosionFrames - 1, (int)(explosionTime / ExplosionFrameSeconds));
        var rect = FieldRenderer.CellRect(cell, origin);
        rect.Inflate(16, 16);
        g.DrawImage(assets.GetSprite($"objects/explosion_{frame}"), rect);
    }

    public void DrawOverlay(Graphics g, Size clientSize)
    {
        if (vignetteAlpha < 1)
            return;
        var edge = 120;
        var red = Color.FromArgb((int)vignetteAlpha, Palette.Danger);
        var clear = Color.FromArgb(0, Palette.Danger);
        DrawEdge(g, new Rectangle(0, 0, clientSize.Width, edge), red, clear, LinearGradientMode.Vertical);
        DrawEdge(g, new Rectangle(0, clientSize.Height - edge, clientSize.Width, edge), clear, red, LinearGradientMode.Vertical);
        DrawEdge(g, new Rectangle(0, 0, edge, clientSize.Height), red, clear, LinearGradientMode.Horizontal);
        DrawEdge(g, new Rectangle(clientSize.Width - edge, 0, edge, clientSize.Height), clear, red, LinearGradientMode.Horizontal);
    }

    private static void DrawEdge(Graphics g, Rectangle rect, Color from, Color to, LinearGradientMode mode)
    {
        using var brush = new LinearGradientBrush(rect, from, to, mode) { WrapMode = WrapMode.TileFlipXY };
        g.FillRectangle(brush, rect);
    }
}
