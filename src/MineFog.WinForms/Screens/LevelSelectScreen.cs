using MineFog.WinForms.Core;
using MineFog.WinForms.Rendering;

namespace MineFog.WinForms.Screens;

/// <summary>
/// Выбор уровня сюжета. Все уровни открыты сразу: на демонстрации нужный уровень можно выбрать
/// без прохождения предыдущих. Рядом с уровнем — лучшие звёзды.
/// </summary>
public sealed class LevelSelectScreen(GameContext context) : IScreen
{
    private int selected;

    public void Update(double deltaSeconds, InputState input)
    {
    }

    public void OnKeyPressed(Keys key)
    {
        var count = context.Campaign.Levels.Count;
        switch (key)
        {
            case Keys.Up or Keys.W:
                selected = (selected + count - 1) % count;
                context.Sounds.Play("ui_move");
                break;
            case Keys.Down or Keys.S:
                selected = (selected + 1) % count;
                context.Sounds.Play("ui_move");
                break;
            case Keys.Enter or Keys.Space:
                context.Sounds.Play("ui_select");
                context.Campaign.SelectLevel(selected);
                context.Screens.Replace(new NoteScreen(context));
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
        UiDraw.TextCentered(g, "Выбор уровня", context.Fonts.Title, Palette.Accent, centerX, 70);

        var levels = context.Campaign.Levels;
        for (var i = 0; i < levels.Count; i++)
        {
            var row = new Rectangle((int)centerX - 300, 170 + i * 110, 600, 92);
            if (i == selected)
                UiDraw.Panel(g, row);
            var color = i == selected ? Palette.Accent : Palette.Text;
            UiDraw.Text(g, $"{i + 1}. {levels[i].Title}", context.Fonts.Menu, color, new PointF(row.X + 24, row.Y + 14));
            UiDraw.Text(g, levels[i].Summary, context.Fonts.Small, Palette.TextDim, new PointF(row.X + 28, row.Y + 56));
            DrawStars(g, levels[i].Id, row);
        }

        UiDraw.TextCentered(g, "↑ ↓ — выбор    Enter — начать    Esc — назад", context.Fonts.Small, Palette.TextDim,
            centerX, clientSize.Height - 40);
    }

    private void DrawStars(Graphics g, string levelId, Rectangle row)
    {
        var stars = context.Campaign.Results.TryGetValue(levelId, out var result) ? result.Stars : 0;
        for (var i = 0; i < 3; i++)
        {
            var sprite = i < stars ? "hud/star_full" : "hud/star_empty";
            g.DrawImage(context.Assets.GetSprite(sprite), new Rectangle(row.Right - 150 + i * 44, row.Y + 26, 40, 40));
        }
    }
}
