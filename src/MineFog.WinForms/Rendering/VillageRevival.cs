using System.Numerics;
using MineFog.Model;

namespace MineFog.WinForms.Rendering;

/// <summary>
/// «Поле оживает» после победы: туман рассеивается, по расчищенной тропе от старта к выходу
/// идут жители. Чисто представление: модель уже решила, что уровень пройден.
/// </summary>
public sealed class VillageRevival(AssetLibrary assets)
{
    private const double FogFadeSeconds = 1.2;
    private const float MinWalkSpeed = 3f; // клеток в секунду
    private const float MaxWalkSeconds = 3f; // длинная тропа проходится быстрее, чтобы не ждать
    private const double VillagerDelay = 0.8;
    private static readonly string[] Villagers = { "villager_a", "villager_b", "villager_a" };

    private IReadOnlyList<GridPos> path = Array.Empty<GridPos>();
    private double time;
    private float walkSpeed = MinWalkSpeed;

    public bool IsActive { get; private set; }

    /// <summary>Сколько тумана осталось: 1 — обычный туман, 0 — рассеялся.</summary>
    public float FogOpacity => IsActive ? (float)Math.Clamp(1 - time / FogFadeSeconds, 0, 1) : 1f;

    /// <summary>Сколько секунд нужно, чтобы все жители дошли до выхода.</summary>
    public double Duration => FogFadeSeconds + (path.Count == 0 ? 0.6 : path.Count / walkSpeed + VillagerDelay * (Villagers.Length - 1));

    public void Start(GameSession session)
    {
        IsActive = true;
        time = 0;
        var field = session.Field;
        path = field.HasExit
            ? PathFinder.FindPath(field, field.Start, field.Exit, t => t.IsVisited)
            : Array.Empty<GridPos>();
        walkSpeed = Math.Max(MinWalkSpeed, path.Count / MaxWalkSeconds);
    }

    public void Update(double deltaSeconds)
    {
        if (IsActive)
            time += deltaSeconds;
    }

    public void Draw(Graphics g, Point origin)
    {
        if (!IsActive || path.Count < 2)
            return;
        for (var i = 0; i < Villagers.Length; i++)
        {
            var walked = (float)((time - FogFadeSeconds - i * VillagerDelay) * walkSpeed);
            if (walked < 0 || walked > path.Count - 1)
                continue;
            var index = (int)walked;
            var from = path[index];
            var to = path[Math.Min(index + 1, path.Count - 1)];
            var position = Vector2.Lerp(new Vector2(from.X, from.Y), new Vector2(to.X, to.Y), walked - index);
            var frame = (int)(walked * 2) % 2;
            var pixel = FieldRenderer.SapperPixel(position, origin);
            g.DrawImage(assets.GetSprite($"characters/{Villagers[i]}_{frame}"),
                new Rectangle(pixel.X, pixel.Y, FieldRenderer.CellSize, FieldRenderer.CellSize));
        }
    }
}
