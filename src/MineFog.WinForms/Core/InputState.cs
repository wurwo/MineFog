namespace MineFog.WinForms.Core;

/// <summary>
/// Какие клавиши зажаты сейчас. Нужно для плавного движения и удержания E:
/// KeyDown приходит с задержкой автоповтора, поэтому опираться на него для движения нельзя.
/// </summary>
public sealed class InputState
{
    private readonly Dictionary<Keys, long> held = new();
    private readonly HashSet<Keys> pressedThisFrame = new();
    private readonly HashSet<Keys> releasedThisFrame = new();
    private long pressCounter;

    /// <summary>Возвращает true, если клавиша нажата впервые (а не автоповтор).</summary>
    public bool KeyDown(Keys key)
    {
        if (held.ContainsKey(key))
            return false;
        held[key] = ++pressCounter;
        pressedThisFrame.Add(key);
        return true;
    }

    public void KeyUp(Keys key)
    {
        if (held.Remove(key))
            releasedThisFrame.Add(key);
    }

    public bool IsDown(Keys key) => held.ContainsKey(key);
    public bool WasPressed(Keys key) => pressedThisFrame.Contains(key);
    public bool WasReleased(Keys key) => releasedThisFrame.Contains(key);

    /// <summary>Из зажатых клавиш — та, что нажата последней (для движения: новая стрелка главнее).</summary>
    public Keys? LatestHeld(IEnumerable<Keys> keys)
    {
        Keys? best = null;
        long bestOrder = -1;
        foreach (var key in keys)
            if (held.TryGetValue(key, out var order) && order > bestOrder)
            {
                best = key;
                bestOrder = order;
            }

        return best;
    }

    /// <summary>Вызывается в конце кадра: «нажата в этом кадре» больше не актуально.</summary>
    public void EndFrame()
    {
        pressedThisFrame.Clear();
        releasedThisFrame.Clear();
    }

    /// <summary>Окно потеряло фокус: KeyUp не придёт, поэтому отпускаем всё сами.</summary>
    public void Clear()
    {
        foreach (var key in held.Keys)
            releasedThisFrame.Add(key);
        held.Clear();
    }
}
