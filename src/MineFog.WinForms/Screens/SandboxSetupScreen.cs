using MineFog.Model;
using MineFog.WinForms.Core;
using MineFog.WinForms.Modes;
using MineFog.WinForms.Rendering;

namespace MineFog.WinForms.Screens;

/// <summary>Выбор сложности песочницы: стрелки — сложность, Enter — новое поле. Видны параметры и рекорд.</summary>
public sealed class SandboxSetupScreen(GameContext context) : IScreen
{
    private int selected;

    public void Update(double deltaSeconds, InputState input)
    {
    }

    public void OnKeyPressed(Keys key)
    {
        var count = DifficultySettings.All.Count;
        switch (key)
        {
            case Keys.Up or Keys.W or Keys.Left or Keys.A:
                selected = (selected + count - 1) % count;
                context.Sounds.Play("ui_move");
                break;
            case Keys.Down or Keys.S or Keys.Right or Keys.D:
                selected = (selected + 1) % count;
                context.Sounds.Play("ui_move");
                break;
            case Keys.Enter or Keys.Space:
                context.Sounds.Play("ui_select");
                var mode = new SandboxMode(DifficultySettings.All[selected], Random.Shared.Next());
                context.Screens.Replace(new GameScreen(context, mode));
                break;
            case Keys.Escape:
                context.Sounds.Play("ui_back");
                context.Screens.Pop();
                break;
        }
    }

    public void Draw(Graphics g, Size clientSize)
    {
        UiDraw.DrawCover(g, context.Assets.GetSprite("screens/menu_background"), clientSize);
        UiDraw.Dim(g, clientSize, 150);
        var centerX = clientSize.Width / 2f;
        UiDraw.TextCentered(g, "Песочница", context.Fonts.Title, Palette.Accent, centerX, 50);
        UiDraw.TextCentered(g, "Учебный полигон: каждый раз новое поле. Цель — обезвредить все мины.",
            context.Fonts.Body, Palette.Text, centerX, 110);

        var all = DifficultySettings.All;
        for (var i = 0; i < all.Count; i++)
        {
            var color = i == selected ? Palette.Accent : Palette.Text;
            var text = i == selected ? $"›  {all[i].Title}  ‹" : all[i].Title;
            UiDraw.TextCentered(g, text, context.Fonts.Menu, color, 170, 190 + i * 56);
        }

        DrawParameters(g, all[selected], new Rectangle(340, 170, 500, 360));
        UiDraw.TextCentered(g, "↑ ↓ — сложность    Enter — начать    Esc — назад", context.Fonts.Small, Palette.TextDim,
            centerX, clientSize.Height - 40);
    }

    private void DrawParameters(Graphics g, DifficultySettings s, Rectangle panel)
    {
        UiDraw.Panel(g, panel);
        var mineTypes = s.ProximityMineCount > 0 ? "обычные, растяжки, с датчиком"
            : s.TripwireCount > 0 ? "обычные и растяжки"
            : "обычные";
        var best = context.Records.GetBestTime(s.Difficulty) is { } seconds ? FormatTime(seconds) : "—";
        var rows = new (string Name, string Value)[]
        {
            ("Поле", $"{s.Width}×{s.Height}"),
            ("Мин", s.MineCount.ToString()),
            ("Типы мин", mineTypes),
            ("Заряды щупа", s.ProbeCharges.ToString()),
            ("Бронепластины", s.Armor.ToString()),
            ("Луч фонаря", $"{s.BeamLength} кл."),
            ("Рекорд", best)
        };
        for (var i = 0; i < rows.Length; i++)
        {
            var y = panel.Y + 24 + i * 46;
            UiDraw.Text(g, rows[i].Name, context.Fonts.Body, Palette.TextDim, new PointF(panel.X + 24, y));
            UiDraw.Text(g, rows[i].Value, context.Fonts.Body, i == rows.Length - 1 ? Palette.Accent : Palette.Text,
                new PointF(panel.X + 200, y));
        }
    }

    public static string FormatTime(double seconds)
    {
        var time = TimeSpan.FromSeconds(seconds);
        return $"{(int)time.TotalMinutes}:{time.Seconds:00}";
    }
}
