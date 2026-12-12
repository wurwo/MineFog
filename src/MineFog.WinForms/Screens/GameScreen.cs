using MineFog.Model;
using MineFog.WinForms.Controllers;
using MineFog.WinForms.Core;
using MineFog.WinForms.Rendering;

namespace MineFog.WinForms.Screens;

/// <summary>
/// Экран уровня. Связывает таймер и клавиатуру с моделью через GameController
/// и рисует состояние сессии слоями. Логики игрового мира здесь нет.
/// </summary>
public sealed class GameScreen : IScreen
{
    private const double EndScreenDelay = 1.3;
    private const int HintHeight = 34;

    private readonly GameContext context;
    private readonly GameSession session;
    private readonly GameController controller;
    private readonly FieldRenderer fieldRenderer;
    private readonly FogRenderer fogRenderer;
    private readonly HudRenderer hudRenderer;
    private readonly EffectsLayer effects;
    private readonly TutorialHints hints = new();
    private double endTimer;
    private bool subscribed;

    public GameScreen(GameContext context)
    {
        this.context = context;
        session = context.Campaign.StartCurrent();
        controller = new GameController(session);
        fieldRenderer = new FieldRenderer(context.Assets, context.Fonts);
        fogRenderer = new FogRenderer(context.Campaign.Current.DenseFog);
        hudRenderer = new HudRenderer(context.Assets, context.Fonts);
        effects = new EffectsLayer(context.Assets);
    }

    public void OnEnter()
    {
        if (!subscribed)
        {
            context.Sounds.Subscribe(session);
            effects.Subscribe(session);
            hints.Subscribe(session);
            subscribed = true;
        }

        context.Sounds.PlayMusic("ambient_field");
    }

    public void OnLeave()
    {
        if (!subscribed)
            return;
        context.Sounds.Unsubscribe(session);
        effects.Unsubscribe(session);
        hints.Unsubscribe(session);
        fogRenderer.Dispose();
        subscribed = false;
    }

    public void Update(double deltaSeconds, InputState input)
    {
        if (session.State == SessionState.Playing)
        {
            controller.HandleInput(input);
            controller.Tick(deltaSeconds);
        }
        else if (session.State is SessionState.Won or SessionState.Lost)
        {
            endTimer += deltaSeconds;
            if (endTimer >= EndScreenDelay)
            {
                ShowSummary();
                return;
            }
        }

        fieldRenderer.Update(deltaSeconds, session);
        effects.Update(deltaSeconds);
        context.Sounds.Update(deltaSeconds, session);
    }

    public void OnKeyPressed(Keys key)
    {
        if (key != Keys.Escape || session.State != SessionState.Playing)
            return;
        session.CancelDefuse();
        session.Pause();
        context.Sounds.Play("pause");
        context.Screens.Push(new PauseScreen(context, this));
    }

    public void Resume() => session.Resume();

    public void Restart() => context.Screens.Replace(new GameScreen(context));

    public void Draw(Graphics g, Size clientSize)
    {
        using (var back = new SolidBrush(Palette.Fog))
            g.FillRectangle(back, 0, 0, clientSize.Width, clientSize.Height);

        var viewport = new Rectangle(0, HudRenderer.Height, clientSize.Width, clientSize.Height - HudRenderer.Height);
        var origin = CameraOrigin(viewport);
        var shake = effects.GetShakeOffset();
        origin.Offset(shake);

        var state = g.Save();
        g.SetClip(viewport);
        fieldRenderer.DrawGround(g, session, origin);
        effects.DrawWorld(g, origin);
        fogRenderer.Draw(g, session.Visibility, origin);
        fieldRenderer.DrawOverFog(g, session, origin);
        if (session.State == SessionState.Playing)
            DrawHint(g, viewport);
        g.Restore(state);

        hudRenderer.Draw(g, session, context.Campaign.Current.Title, clientSize.Width);
        effects.DrawOverlay(g, clientSize);
    }

    /// <summary>Если поле помещается в окно — оно по центру, иначе камера следует за сапёром.</summary>
    private Point CameraOrigin(Rectangle viewport)
    {
        var fieldWidth = session.Field.Width * FieldRenderer.CellSize;
        var fieldHeight = session.Field.Height * FieldRenderer.CellSize;
        var sapperX = (session.Sapper.Position.X + 0.5f) * FieldRenderer.CellSize;
        var sapperY = (session.Sapper.Position.Y + 0.5f) * FieldRenderer.CellSize;
        return new Point(viewport.X + Axis(fieldWidth, viewport.Width, sapperX),
            viewport.Y + Axis(fieldHeight, viewport.Height, sapperY));
    }

    private static int Axis(int fieldSize, int viewSize, float sapper) =>
        fieldSize <= viewSize
            ? (viewSize - fieldSize) / 2
            : (int)Math.Clamp(viewSize / 2f - sapper, viewSize - fieldSize, 0);

    private void DrawHint(Graphics g, Rectangle viewport)
    {
        var strip = new Rectangle(viewport.X, viewport.Bottom - HintHeight, viewport.Width, HintHeight);
        using (var back = new SolidBrush(Color.FromArgb(200, Palette.Fog)))
            g.FillRectangle(back, strip);
        UiDraw.TextBlock(g, hints.Current(session), context.Fonts.Small, Palette.Text,
            new RectangleF(strip.X + 8, strip.Y + 7, strip.Width - 16, strip.Height), StringAlignment.Center);
    }

    private void ShowSummary()
    {
        var level = context.Campaign.Current;
        var won = session.State == SessionState.Won;
        var result = session.Score.ToResult(level.Id, level.ParTimeSeconds);
        if (won)
            context.Campaign.Complete(result);
        context.Screens.Push(new LevelSummaryScreen(context, this, result, won));
    }
}
