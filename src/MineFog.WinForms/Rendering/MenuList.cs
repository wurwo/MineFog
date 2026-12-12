using MineFog.WinForms.Audio;

namespace MineFog.WinForms.Rendering;

/// <summary>Вертикальный список пунктов меню, управляемый стрелками и Enter.</summary>
public sealed class MenuList
{
    private readonly (string Title, Action Action)[] items;
    private readonly SoundManager sounds;

    public MenuList(SoundManager sounds, params (string Title, Action Action)[] items)
    {
        if (items.Length == 0)
            throw new ArgumentException("В меню должен быть хотя бы один пункт.", nameof(items));
        this.items = items;
        this.sounds = sounds;
    }

    public int Selected { get; private set; }

    /// <summary>Возвращает true, если клавиша относилась к меню.</summary>
    public bool HandleKey(Keys key)
    {
        switch (key)
        {
            case Keys.Up or Keys.W:
                Selected = (Selected + items.Length - 1) % items.Length;
                sounds.Play("ui_move");
                return true;
            case Keys.Down or Keys.S:
                Selected = (Selected + 1) % items.Length;
                sounds.Play("ui_move");
                return true;
            case Keys.Enter or Keys.Space:
                sounds.Play("ui_select");
                items[Selected].Action();
                return true;
            default:
                return false;
        }
    }

    public void Draw(Graphics g, Font font, float centerX, float top, float lineHeight)
    {
        for (var i = 0; i < items.Length; i++)
        {
            var selected = i == Selected;
            var text = selected ? $"›  {items[i].Title}  ‹" : items[i].Title;
            UiDraw.TextCentered(g, text, font, selected ? Palette.Accent : Palette.Text, centerX, top + i * lineHeight);
        }
    }
}
