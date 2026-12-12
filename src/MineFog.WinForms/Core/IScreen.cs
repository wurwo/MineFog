namespace MineFog.WinForms.Core;

/// <summary>
/// Экран игры (меню, уровень, пауза...). Все экраны рисуются в одной форме,
/// поэтому фокус клавиатуры не теряется при переходах.
/// </summary>
public interface IScreen
{
    /// <summary>Шаг экрана по таймеру формы.</summary>
    void Update(double deltaSeconds, InputState input);

    void Draw(Graphics g, Size clientSize);

    /// <summary>Клавиша только что нажата (без автоповтора).</summary>
    void OnKeyPressed(Keys key);

    /// <summary>Экран стал текущим.</summary>
    void OnEnter() { }

    /// <summary>Экран убран со стека.</summary>
    void OnLeave() { }
}
