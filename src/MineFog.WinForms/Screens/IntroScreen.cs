using MineFog.WinForms.Core;
using MineFog.WinForms.Rendering;

namespace MineFog.WinForms.Screens;

/// <summary>Короткая заставка о деревне: строки появляются по одной, Enter — пропустить.</summary>
public sealed class IntroScreen(GameContext context) : IScreen
{
    private const double LineInterval = 1.6;
    private const double FadeSeconds = 0.6;

    private static readonly string[] Lines =
    {
        "Война в стране Z закончилась.",
        "Но поля вокруг деревни Талкмачка до сих пор заминированы,",
        "и люди не могут вернуться домой.",
        "Сапёр Владимир из группы гуманитарного разминирования",
        "идёт расчищать дорогу — шаг за шагом, сквозь туман."
    };

    private double time;

    public void OnEnter() => context.Sounds.Play("paper");

    public void Update(double deltaSeconds, InputState input) => time += deltaSeconds;

    public void OnKeyPressed(Keys key)
    {
        if (key is not (Keys.Enter or Keys.Space or Keys.Escape))
            return;
        context.Sounds.Play("ui_select");
        context.IntroSeen = true;
        context.Screens.Pop();
    }

    public void Draw(Graphics g, Size clientSize)
    {
        UiDraw.DrawCover(g, context.Assets.GetSprite("screens/menu_background"), clientSize);
        UiDraw.Dim(g, clientSize, 200);
        var centerX = clientSize.Width / 2f;
        for (var i = 0; i < Lines.Length; i++)
        {
            var alpha = Math.Clamp((time - i * LineInterval) / FadeSeconds, 0, 1);
            if (alpha <= 0)
                break;
            var color = Color.FromArgb((int)(alpha * 255), Palette.Text);
            UiDraw.TextCentered(g, Lines[i], context.Fonts.Body, color, centerX, 220 + i * 44);
        }

        UiDraw.TextCentered(g, "Enter — продолжить", context.Fonts.Small, Palette.TextDim, centerX, clientSize.Height - 50);
    }
}
