using MineFog.WinForms.Core;
using MineFog.WinForms.Rendering;

namespace MineFog.WinForms.Screens;

/// <summary>Главное меню: сюжет, как играть, выход. Управляется только клавиатурой.</summary>
public sealed class MenuScreen : IScreen
{
    private readonly GameContext context;
    private readonly MenuList menu;

    public MenuScreen(GameContext context)
    {
        this.context = context;
        menu = new MenuList(context.Sounds,
            ("Сюжет", OpenStory),
            ("Песочница", () => context.Screens.Push(new SandboxSetupScreen(context))),
            ("Как играть", () => context.Screens.Push(new HowToPlayScreen(context))),
            ("Выход", context.ExitGame));
    }

    public void OnEnter() => context.Sounds.PlayMusic("music_menu");

    private void OpenStory()
    {
        context.Screens.Push(new LevelSelectScreen(context));
        if (!context.IntroSeen)
            context.Screens.Push(new IntroScreen(context));
    }

    public void Update(double deltaSeconds, InputState input)
    {
    }

    public void OnKeyPressed(Keys key)
    {
        if (key == Keys.Escape)
            context.ExitGame();
        else
            menu.HandleKey(key);
    }

    public void Draw(Graphics g, Size clientSize)
    {
        UiDraw.DrawCover(g, context.Assets.GetSprite("screens/menu_background"), clientSize);
        UiDraw.Dim(g, clientSize, 90);
        var centerX = clientSize.Width / 2f;
        UiDraw.TextCentered(g, "Сапёр в тумане", context.Fonts.Title, Palette.Accent, centerX, 90);
        UiDraw.TextCentered(g, "Поля вокруг Талкмачки ждут разминирования", context.Fonts.Body, Palette.Text, centerX, 150);
        menu.Draw(g, context.Fonts.Menu, centerX, 300, 52);
        UiDraw.TextCentered(g, "↑ ↓ — выбор    Enter — подтвердить    Esc — выход", context.Fonts.Small, Palette.TextDim,
            centerX, clientSize.Height - 40);
    }
}
