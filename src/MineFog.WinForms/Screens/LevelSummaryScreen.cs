using MineFog.Model;
using MineFog.WinForms.Core;
using MineFog.WinForms.Rendering;

namespace MineFog.WinForms.Screens;

/// <summary>Итог уровня: звёзды по одной, время, обезвреженные мины, ошибки.</summary>
public sealed class LevelSummaryScreen : IScreen
{
    private const double StarInterval = 0.45;

    private readonly GameContext context;
    private readonly GameScreen game;
    private readonly LevelResult result;
    private readonly bool won;
    private readonly MenuList menu;
    private double time;
    private int starsShown;

    public LevelSummaryScreen(GameContext context, GameScreen game, LevelResult result, bool won)
    {
        this.context = context;
        this.game = game;
        this.result = result;
        this.won = won;
        menu = won
            ? new MenuList(context.Sounds,
                ("Дальше", Next),
                ("Переиграть уровень", game.Restart),
                ("Выйти в меню", ToMenu))
            : new MenuList(context.Sounds,
                ("Начать уровень заново", game.Restart),
                ("Выйти в меню", ToMenu));
    }

    public void Update(double deltaSeconds, InputState input)
    {
        if (!won || starsShown >= result.Stars)
            return;
        time += deltaSeconds;
        if (time < StarInterval * (starsShown + 1))
            return;
        starsShown++;
        context.Sounds.Play($"star_{starsShown}");
    }

    public void OnKeyPressed(Keys key) => menu.HandleKey(key);

    public void Draw(Graphics g, Size clientSize)
    {
        game.Draw(g, clientSize);
        UiDraw.Dim(g, clientSize, 150);
        var panel = new Rectangle((clientSize.Width - 520) / 2, 110, 520, 470);
        UiDraw.Panel(g, panel);
        var centerX = clientSize.Width / 2f;

        var title = won ? "Проход расчищен!" : "Бронепластины кончились";
        UiDraw.TextCentered(g, title, context.Fonts.Heading, won ? Palette.Safe : Palette.Danger, centerX, panel.Y + 24);

        if (won)
        {
            for (var i = 0; i < 3; i++)
            {
                var sprite = i < starsShown ? "hud/star_full" : "hud/star_empty";
                g.DrawImage(context.Assets.GetSprite(sprite), new Rectangle((int)centerX - 130 + i * 92, panel.Y + 80, 80, 80));
            }
        }
        else
        {
            UiDraw.TextCentered(g, "Сапёр жив, но без защиты идти дальше нельзя.", context.Fonts.Body, Palette.Text,
                centerX, panel.Y + 100);
        }

        var time = TimeSpan.FromSeconds(result.TimeSeconds);
        var lines = new[]
        {
            $"Время: {(int)time.TotalMinutes}:{time.Seconds:00}",
            $"Обезврежено мин: {result.MinesDefused}",
            $"Ошибки (подрывы и неверные флажки): {result.Mistakes}"
        };
        for (var i = 0; i < lines.Length; i++)
            UiDraw.TextCentered(g, lines[i], context.Fonts.Body, Palette.Text, centerX, panel.Y + 190 + i * 32);

        menu.Draw(g, context.Fonts.Menu, centerX, panel.Y + 310, 46);
    }

    private void Next()
    {
        if (context.Campaign.MoveNext())
            context.Screens.Replace(new NoteScreen(context));
        else
            context.Screens.Replace(new FinalScreen(context));
    }

    private void ToMenu() => context.Screens.Replace(new MenuScreen(context));
}
