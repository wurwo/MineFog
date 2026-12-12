namespace MineFog.WinForms.Core;

/// <summary>Стек экранов: пауза кладётся поверх игры, меню заменяет всё.</summary>
public sealed class ScreenManager
{
    private readonly Stack<IScreen> stack = new();

    public IScreen? Current => stack.Count > 0 ? stack.Peek() : null;

    public void Push(IScreen screen)
    {
        stack.Push(screen);
        screen.OnEnter();
    }

    public void Pop()
    {
        if (stack.Count == 0)
            return;
        stack.Pop().OnLeave();
        Current?.OnEnter();
    }

    /// <summary>Убирает все экраны и показывает новый.</summary>
    public void Replace(IScreen screen)
    {
        while (stack.Count > 0)
            stack.Pop().OnLeave();
        Push(screen);
    }
}
