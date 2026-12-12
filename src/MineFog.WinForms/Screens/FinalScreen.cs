using MineFog.WinForms.Core;
using MineFog.WinForms.Rendering;

namespace MineFog.WinForms.Screens;

/// <summary>Финал: ожившая деревня в тёплом вечернем свете и звёзды за все уровни.</summary>
public sealed class FinalScreen(GameContext context) : IScreen
{
    public void OnEnter() => context.Sounds.PlayMusic("music_final");

    public void Update(double deltaSeconds, InputState input)
    {
    }

    public void OnKeyPressed(Keys key)
    {
        if (key is not (Keys.Enter or Keys.Space or Keys.Escape))
            return;
        context.Sounds.Play("ui_select");
        context.Screens.Replace(new MenuScreen(context));
    }

    public void Draw(Graphics g, Size clientSize)
    {
        UiDraw.DrawCover(g, context.Assets.GetSprite("screens/final_background"), clientSize);
        var centerX = clientSize.Width / 2f;
        var strip = new Rectangle(0, 40, clientSize.Width, 130);
        using (var back = new SolidBrush(Color.FromArgb(150, Palette.Fog)))
            g.FillRectangle(back, strip);
        UiDraw.TextCentered(g, "Дорога расчищена", context.Fonts.Title, Palette.Accent, centerX, 52);
        UiDraw.TextCentered(g, "Жители возвращаются в Талкмачку. Спасибо, Владимир.", context.Fonts.Body, Palette.Text,
            centerX, 112);

        var total = context.Campaign.Results.Values.Sum(r => r.Stars);
        var max = context.Campaign.Levels.Count * 3;
        UiDraw.TextCentered(g, $"Звёзд собрано: {total} из {max}    Enter — в меню", context.Fonts.Body, Palette.Text,
            centerX, clientSize.Height - 50);
    }
}
