using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using MineFog.Model;

namespace MineFog.WinForms.Rendering;

/// <summary>
/// Туман — не спрайт, а слой из VisibilityMap. Прозрачность задаётся по клеткам,
/// плавно смешивается между центрами клеток и округляется до 4 уровней по матрице Байера,
/// чтобы края выглядели пиксельно. Битмап пересобирается только когда туман изменился.
/// </summary>
public sealed class FogRenderer : IDisposable
{
    private const int LogicalPixelsPerCell = 32; // 1 логический пиксель спрайта = 2×2 экранных
    private const int HiddenAlpha = 255;
    private const int NormalExploredAlpha = 170;
    private const int DenseExploredAlpha = 225;
    private const int VisibleAlpha = 0;

    private static readonly int[,] Bayer4 =
    {
        { 0, 8, 2, 10 },
        { 12, 4, 14, 6 },
        { 3, 11, 1, 9 },
        { 15, 7, 13, 5 }
    };

    private readonly int exploredAlpha;
    private Bitmap? bitmap;

    /// <param name="denseFog">Густой туман: исследованные клетки почти не видны, когда сапёр ушёл.</param>
    public FogRenderer(bool denseFog = false)
    {
        exploredAlpha = denseFog ? DenseExploredAlpha : NormalExploredAlpha;
    }
    private int builtVersion = -1;

    /// <param name="opacity">1 — обычный туман, меньше — туман рассеивается (после победы).</param>
    public void Draw(Graphics g, VisibilityMap visibility, Point origin, float opacity = 1f)
    {
        if (opacity <= 0)
            return;
        if (bitmap == null || builtVersion != visibility.Version)
            Rebuild(visibility);
        var target = new Rectangle(origin.X, origin.Y,
            visibility.Width * FieldRenderer.CellSize, visibility.Height * FieldRenderer.CellSize);
        if (opacity >= 1)
        {
            g.DrawImage(bitmap!, target);
            return;
        }

        using var attributes = new ImageAttributes();
        attributes.SetColorMatrix(new ColorMatrix { Matrix33 = opacity });
        g.DrawImage(bitmap!, target, 0, 0, bitmap!.Width, bitmap.Height, GraphicsUnit.Pixel, attributes);
    }

    private void Rebuild(VisibilityMap visibility)
    {
        var cellAlpha = new float[visibility.Width, visibility.Height];
        for (var y = 0; y < visibility.Height; y++)
            for (var x = 0; x < visibility.Width; x++)
            {
                var pos = new GridPos(x, y);
                cellAlpha[x, y] = visibility.IsVisible(pos) ? VisibleAlpha
                    : visibility.IsExplored(pos) ? exploredAlpha
                    : HiddenAlpha;
            }

        var width = visibility.Width * LogicalPixelsPerCell;
        var height = visibility.Height * LogicalPixelsPerCell;
        if (bitmap == null || bitmap.Width != width || bitmap.Height != height)
        {
            bitmap?.Dispose();
            bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        }

        var pixels = new int[width * height];
        var fogRgb = Palette.Fog.ToArgb() & 0x00FFFFFF;
        for (var py = 0; py < height; py++)
            for (var px = 0; px < width; px++)
            {
                var alpha = Sample(cellAlpha, visibility.Width, visibility.Height,
                    (px + 0.5f) / LogicalPixelsPerCell - 0.5f, (py + 0.5f) / LogicalPixelsPerCell - 0.5f);
                var level = Dither(alpha, px, py);
                pixels[py * width + px] = (level << 24) | fogRgb;
            }

        var data = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        try
        {
            for (var row = 0; row < height; row++)
                Marshal.Copy(pixels, row * width, data.Scan0 + row * data.Stride, width);
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        builtVersion = visibility.Version;
    }

    /// <summary>Билинейная интерполяция прозрачности между центрами клеток.</summary>
    private static float Sample(float[,] cells, int w, int h, float cx, float cy)
    {
        var x0 = (int)Math.Floor(cx);
        var y0 = (int)Math.Floor(cy);
        var fx = cx - x0;
        var fy = cy - y0;
        float At(int x, int y) => cells[Math.Clamp(x, 0, w - 1), Math.Clamp(y, 0, h - 1)];
        var top = At(x0, y0) * (1 - fx) + At(x0 + 1, y0) * fx;
        var bottom = At(x0, y0 + 1) * (1 - fx) + At(x0 + 1, y0 + 1) * fx;
        return top * (1 - fy) + bottom * fy;
    }

    /// <summary>Округление до уровней 0, 85, 170, 255 с порогом из матрицы Байера 4×4.</summary>
    private static int Dither(float alpha, int px, int py)
    {
        var threshold = (Bayer4[py % 4, px % 4] + 0.5f) / 16f;
        var level = (int)Math.Floor(alpha / 85f + threshold);
        return Math.Clamp(level, 0, 3) * 85;
    }

    public void Dispose()
    {
        bitmap?.Dispose();
        bitmap = null;
    }
}
