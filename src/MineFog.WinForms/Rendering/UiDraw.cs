using System.Drawing.Drawing2D;

namespace MineFog.WinForms.Rendering;

/// <summary>Общие приёмы отрисовки интерфейса: текст с тенью, фон, затемнение, пиксельные спрайты.</summary>
public static class UiDraw
{
    /// <summary>Настройки для пиксель-арта: без размытия и без сдвига на полпикселя.</summary>
    public static void SetupPixelArt(Graphics g)
    {
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.SmoothingMode = SmoothingMode.None;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    }

    /// <summary>Рисует картинку так, чтобы она закрыла всё окно, сохранив пропорции.</summary>
    public static void DrawCover(Graphics g, Image image, Size clientSize)
    {
        var scale = Math.Max((float)clientSize.Width / image.Width, (float)clientSize.Height / image.Height);
        var width = (int)(image.Width * scale);
        var height = (int)(image.Height * scale);
        g.DrawImage(image, new Rectangle((clientSize.Width - width) / 2, (clientSize.Height - height) / 2, width, height));
    }

    public static void Dim(Graphics g, Size clientSize, int alpha)
    {
        using var brush = new SolidBrush(Color.FromArgb(alpha, Palette.Fog));
        g.FillRectangle(brush, 0, 0, clientSize.Width, clientSize.Height);
    }

    public static void Panel(Graphics g, Rectangle rect)
    {
        using var fill = new SolidBrush(Color.FromArgb(235, Palette.Fog));
        using var border = new Pen(Palette.FogEdge, 2);
        g.FillRectangle(fill, rect);
        g.DrawRectangle(border, rect);
    }

    public static void Text(Graphics g, string text, Font font, Color color, PointF position)
    {
        using var shadow = new SolidBrush(Color.FromArgb(200, 0, 0, 0));
        using var brush = new SolidBrush(color);
        g.DrawString(text, font, shadow, position.X + 2, position.Y + 2);
        g.DrawString(text, font, brush, position);
    }

    public static void TextCentered(Graphics g, string text, Font font, Color color, float centerX, float y)
    {
        var size = g.MeasureString(text, font);
        Text(g, text, font, color, new PointF(centerX - size.Width / 2, y));
    }

    /// <summary>Текст с переносом строк внутри прямоугольника.</summary>
    public static void TextBlock(Graphics g, string text, Font font, Color color, RectangleF rect,
        StringAlignment alignment = StringAlignment.Near)
    {
        using var brush = new SolidBrush(color);
        using var format = new StringFormat { Alignment = alignment };
        g.DrawString(text, font, brush, rect, format);
    }

    public static void ProgressBar(Graphics g, Rectangle rect, double progress, Color color)
    {
        using var back = new SolidBrush(Color.FromArgb(200, Palette.Fog));
        using var fill = new SolidBrush(color);
        using var border = new Pen(Palette.Text);
        g.FillRectangle(back, rect);
        g.FillRectangle(fill, rect.X, rect.Y, (int)(rect.Width * Math.Clamp(progress, 0, 1)), rect.Height);
        g.DrawRectangle(border, rect);
    }
}
