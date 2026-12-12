using MineFog.WinForms.Core;
using MineFog.WinForms.Rendering;

namespace MineFog.WinForms.Screens;

/// <summary>Пауза поверх игры: продолжить, подсказки, рестарт уровня, выход в меню.</summary>
public sealed class PauseScreen : IScreen
{
    private readonly GameContext context;
    private readonly GameScreen game;
    private readonly MenuList menu;

    public PauseScreen(GameContext context, GameScreen game)
    {
        this.context = context;
        this.game = game;
        menu = new MenuList(context.Sounds,
            ("Продолжить", Continue),
            ("Как играть", () => context.Screens.Push(new HowToPlayScreen(context, this))),
            ("Начать уровень заново", game.Restart),
            ("Выйти в меню", () => context.Screens.Replace(new MenuScreen(context))));
    }

    public void Update(double deltaSeconds, InputState input)
    {
    }

    public void OnKeyPressed(Keys key)
    {
        if (key == Keys.Escape)
        {
            context.Sounds.Play("ui_back");
            Continue();
        }
        else
        {
            menu.HandleKey(key);
        }
    }

    public void Draw(Graphics g, Size clientSize)
    {
        game.Draw(g, clientSize);
        UiDraw.Dim(g, clientSize, 170);
        var centerX = clientSize.Width / 2f;
        UiDraw.TextCentered(g, "Пауза", context.Fonts.Title, Palette.Accent, centerX, 150);
        menu.Draw(g, context.Fonts.Menu, centerX, 270, 52);
        UiDraw.TextCentered(g, "↑ ↓ — выбор    Enter — подтвердить    Esc — продолжить", context.Fonts.Small,
            Palette.TextDim, centerX, clientSize.Height - 40);
    }

    private void Continue()
    {
        game.Resume();
        context.Screens.Pop();
    }
}
