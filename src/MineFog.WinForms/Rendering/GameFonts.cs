namespace MineFog.WinForms.Rendering;

/// <summary>Шрифты создаются один раз и освобождаются вместе с формой.</summary>
public sealed class GameFonts : IDisposable
{
    public Font Title { get; } = new("Segoe UI", 40, FontStyle.Bold, GraphicsUnit.Pixel);
    public Font Heading { get; } = new("Segoe UI", 28, FontStyle.Bold, GraphicsUnit.Pixel);
    public Font Menu { get; } = new("Segoe UI", 26, FontStyle.Bold, GraphicsUnit.Pixel);
    public Font Body { get; } = new("Segoe UI", 18, FontStyle.Regular, GraphicsUnit.Pixel);
    public Font Small { get; } = new("Segoe UI", 15, FontStyle.Regular, GraphicsUnit.Pixel);
    public Font Hud { get; } = new("Consolas", 22, FontStyle.Bold, GraphicsUnit.Pixel);
    public Font Note { get; } = new("Segoe Print", 17, FontStyle.Regular, GraphicsUnit.Pixel);

    public void Dispose()
    {
        Title.Dispose();
        Heading.Dispose();
        Menu.Dispose();
        Body.Dispose();
        Small.Dispose();
        Hud.Dispose();
        Note.Dispose();
    }
}
