using MineFog.Model;

namespace MineFog.WinForms.Rendering;

/// <summary>Полоса HUD сверху: бронепластины, флажки, щуп, таймер и название уровня.</summary>
public sealed class HudRenderer(AssetLibrary assets, GameFonts fonts)
{
    public const int Height = 56;
    private const int IconSize = 40;

    public void Draw(Graphics g, GameSession session, string levelTitle, int width)
    {
        using (var back = new SolidBrush(Palette.Fog))
            g.FillRectangle(back, 0, 0, width, Height);
        using (var line = new Pen(Palette.FogEdge, 2))
            g.DrawLine(line, 0, Height - 1, width, Height - 1);

        var x = 12;
        for (var i = 0; i < session.Sapper.MaxArmor; i++)
        {
            var sprite = i < session.Sapper.Armor ? "hud/armor_full" : "hud/armor_empty";
            DrawIcon(g, sprite, x);
            x += IconSize + 4;
        }

        x += 24;
        x = DrawCounter(g, "hud/flag", session.Flags.Remaining.ToString(), x);
        x = DrawCounter(g, "hud/probe", session.Probe.Charges.ToString(), x);
        // В песочнице счётчик показывает, сколько мин осталось, в сюжете — сколько обезврежено.
        var mines = session.Goal is ClearAllMinesGoal ? session.Field.ActiveMinesLeft() : session.Score.MinesDefused;
        x = DrawCounter(g, "hud/mine", mines.ToString(), x);
        var time = TimeSpan.FromSeconds(session.Score.ElapsedSeconds);
        DrawCounter(g, "hud/clock", $"{(int)time.TotalMinutes}:{time.Seconds:00}", x);

        var titleSize = g.MeasureString(levelTitle, fonts.Small);
        UiDraw.Text(g, levelTitle, fonts.Small, Palette.TextDim, new PointF(width - titleSize.Width - 12, (Height - titleSize.Height) / 2));
    }

    private int DrawCounter(Graphics g, string icon, string value, int x)
    {
        DrawIcon(g, icon, x);
        UiDraw.Text(g, value, fonts.Hud, Palette.Text, new PointF(x + IconSize + 2, 14));
        return x + IconSize + 2 + (int)g.MeasureString(value, fonts.Hud).Width + 22;
    }

    private void DrawIcon(Graphics g, string sprite, int x) =>
        g.DrawImage(assets.GetSprite(sprite), new Rectangle(x, (Height - IconSize) / 2, IconSize, IconSize));
}
