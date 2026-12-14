using MineFog.WinForms.Core;
using MineFog.WinForms.Modes;
using MineFog.WinForms.Rendering;

namespace MineFog.WinForms.Screens;

/// <summary>Записка от жителей перед уровнем. Пропускается по Enter.</summary>
public sealed class NoteScreen(GameContext context) : IScreen
{
    public void OnEnter() => context.Sounds.Play("paper");

    public void Update(double deltaSeconds, InputState input)
    {
    }

    public void OnKeyPressed(Keys key)
    {
        if (key is Keys.Enter or Keys.Space)
        {
            context.Sounds.Play("ui_select");
            context.Screens.Replace(new GameScreen(context, new StoryMode(context.Campaign)));
        }
        else if (key == Keys.Escape)
        {
            context.Sounds.Play("ui_back");
            context.Screens.Replace(new MenuScreen(context));
        }
    }

    public void Draw(Graphics g, Size clientSize)
    {
        UiDraw.DrawCover(g, context.Assets.GetSprite("screens/menu_background"), clientSize);
        UiDraw.Dim(g, clientSize, 170);

        var level = context.Campaign.Current;
        var centerX = clientSize.Width / 2f;
        UiDraw.TextCentered(g, $"Уровень {context.Campaign.CurrentIndex + 1}. {level.Title}",
            context.Fonts.Heading, Palette.Accent, centerX, 80);

        var paper = new Rectangle((clientSize.Width - 640) / 2, 160, 640, 384);
        g.DrawImage(context.Assets.GetSprite("screens/note_paper"), paper);
        var textRect = new RectangleF(paper.X + 70, paper.Y + 70, paper.Width - 140, paper.Height - 120);
        UiDraw.TextBlock(g, level.NoteText, context.Fonts.Note, Palette.Ink, textRect);

        UiDraw.TextCentered(g, "Enter — начать    Esc — в меню", context.Fonts.Small, Palette.TextDim,
            centerX, clientSize.Height - 60);
    }
}
