using MineFog.WinForms.Core;
using MineFog.WinForms.Rendering;

namespace MineFog.WinForms.Screens;

/// <summary>Правила и управление. Открывается из меню и из паузы поверх текущего экрана.</summary>
public sealed class HowToPlayScreen(GameContext context, IScreen? background = null) : IScreen
{
    private const string Rules =
        "Цель — дойти до выхода, не наступив на мину. Поле скрыто туманом.\n\n" +
        "• Цифра в клетке — сколько мин в 8 клетках вокруг. Она остаётся там, где вы стояли.\n" +
        "• Фонарь светит вперёд на 4 клетки. Камни и асфальт безопасны, под рыхлой землёй — мина.\n" +
        "• Растяжку детектор не видит — только фонарь. Встаньте к ней лицом и держите E, чтобы перерезать.\n" +
        "• Мина с датчиком тикает, когда вы рядом: 3 секунды, чтобы отойти или обезвредить.\n" +
        "• Подрыв отнимает бронепластину и отбрасывает назад. Без пластин уровень начинается заново.\n" +
        "• Звёзды: без ошибок и быстрее контрольного времени — 3 звезды.";

    private static readonly (string Key, string Action)[] Controls =
    {
        ("WASD / стрелки", "идти"),
        ("Shift + стрелка", "повернуться на месте, не сходя с клетки"),
        ("F", "поставить или снять флажок перед собой"),
        ("Q", "щуп: точно проверить клетку перед собой (3 раза)"),
        ("E (держать)", "обезвредить мину под флажком или перерезать растяжку"),
        ("Esc", "пауза")
    };

    public void Update(double deltaSeconds, InputState input)
    {
    }

    public void OnKeyPressed(Keys key)
    {
        if (key is Keys.Escape or Keys.Enter or Keys.Space)
        {
            context.Sounds.Play("ui_back");
            context.Screens.Pop();
        }
    }

    public void Draw(Graphics g, Size clientSize)
    {
        if (background != null)
            background.Draw(g, clientSize);
        else
            UiDraw.DrawCover(g, context.Assets.GetSprite("screens/menu_background"), clientSize);
        UiDraw.Dim(g, clientSize, 150);

        var panel = new Rectangle(60, 50, clientSize.Width - 120, clientSize.Height - 100);
        UiDraw.Panel(g, panel);
        UiDraw.TextCentered(g, "Как играть", context.Fonts.Heading, Palette.Accent, clientSize.Width / 2f, panel.Y + 20);
        UiDraw.TextBlock(g, Rules, context.Fonts.Small, Palette.Text,
            new RectangleF(panel.X + 30, panel.Y + 75, panel.Width - 60, 270));

        var y = panel.Y + 350;
        foreach (var (key, action) in Controls)
        {
            UiDraw.Text(g, key, context.Fonts.Body, Palette.Accent, new PointF(panel.X + 40, y));
            UiDraw.Text(g, action, context.Fonts.Body, Palette.Text, new PointF(panel.X + 240, y));
            y += 32;
        }

        UiDraw.TextCentered(g, "Enter или Esc — назад", context.Fonts.Small, Palette.TextDim,
            clientSize.Width / 2f, panel.Bottom - 36);
    }
}
