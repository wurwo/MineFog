using MineFog.Model;
using MineFog.WinForms.Core;
using MineFog.WinForms.Modes;
using MineFog.WinForms.Rendering;

namespace MineFog.WinForms.Screens;

/// <summary>Итог песочницы: время, рекорд; заново на том же поле или на новом.</summary>
public sealed class SandboxSummaryScreen : IScreen
{
    private readonly GameContext context;
    private readonly GameScreen game;
    private readonly SandboxMode mode;
    private readonly GameSession session;
    private readonly bool isRecord;
    private readonly MenuList menu;

    public SandboxSummaryScreen(GameContext context, GameScreen game, SandboxMode mode, GameSession session, bool isRecord)
    {
        this.context = context;
        this.game = game;
        this.mode = mode;
        this.session = session;
        this.isRecord = isRecord;
        menu = new MenuList(context.Sounds,
            ("Новое поле", () => context.Screens.Replace(new GameScreen(context, mode.WithNewField()))),
            ("Заново на этом поле", game.Restart),
            ("Выйти в меню", () => context.Screens.Replace(new MenuScreen(context))));
    }

    public void OnEnter()
    {
        if (isRecord)
            context.Sounds.Play("star_3");
    }

    public void Update(double deltaSeconds, InputState input)
    {
    }

    public void OnKeyPressed(Keys key) => menu.HandleKey(key);

    public void Draw(Graphics g, Size clientSize)
    {
        game.Draw(g, clientSize);
        UiDraw.Dim(g, clientSize, 150);
        var panel = new Rectangle((clientSize.Width - 520) / 2, 120, 520, 440);
        UiDraw.Panel(g, panel);
        var centerX = clientSize.Width / 2f;
        var won = session.State == SessionState.Won;

        UiDraw.TextCentered(g, won ? "Полигон разминирован!" : "Бронепластины кончились", context.Fonts.Heading,
            won ? Palette.Safe : Palette.Danger, centerX, panel.Y + 24);
        UiDraw.TextCentered(g, mode.Title, context.Fonts.Body, Palette.TextDim, centerX, panel.Y + 74);

        var best = context.Records.GetBestTime(mode.Settings.Difficulty);
        var lines = new List<string>
        {
            $"Время: {SandboxSetupScreen.FormatTime(session.Score.ElapsedSeconds)}",
            $"Обезврежено мин: {session.Score.MinesDefused} из {session.Field.Mines.Count}",
            $"Рекорд: {(best is { } b ? SandboxSetupScreen.FormatTime(b) : "—")}"
        };
        for (var i = 0; i < lines.Count; i++)
            UiDraw.TextCentered(g, lines[i], context.Fonts.Body, Palette.Text, centerX, panel.Y + 120 + i * 32);
        if (isRecord)
            UiDraw.TextCentered(g, "Новый рекорд!", context.Fonts.Menu, Palette.Accent, centerX, panel.Y + 222);

        menu.Draw(g, context.Fonts.Menu, centerX, panel.Y + 280, 46);
    }
}
