using System.Diagnostics;
using MineFog.Model;
using MineFog.WinForms.Audio;
using MineFog.WinForms.Core;
using MineFog.WinForms.Rendering;
using MineFog.WinForms.Screens;
using MineFog.WinForms.Storage;
using Timer = System.Windows.Forms.Timer;

namespace MineFog.WinForms;

/// <summary>
/// Единственная форма игры. Таймер раз в ~16 мс двигает текущий экран (а через него модель)
/// и просит перерисовку; рисование — только в OnPaint. Экраны переключаются внутри формы,
/// поэтому фокус клавиатуры всегда у неё.
/// </summary>
public sealed class MainForm : Form
{
    private const double MaxFrameSeconds = 0.1; // после сворачивания окна не «телепортируемся»

    private readonly Timer gameTimer = new() { Interval = 16 };
    private readonly Stopwatch clock = new();
    private readonly InputState input = new();
    private readonly ScreenManager screens = new();
    private readonly AssetLibrary assets = new();
    private readonly SoundManager sounds = new();
    private readonly GameFonts fonts = new();
    private double lastTickSeconds;

    public MainForm()
    {
        Text = "Сапёр в тумане";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        ClientSize = new Size(14 * FieldRenderer.CellSize, 10 * FieldRenderer.CellSize + HudRenderer.Height);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Palette.Fog;
        DoubleBuffered = true;
        KeyPreview = true;
        LoadIcon();

        sounds.Load(AssetLibrary.SoundsRoot);
        var campaign = new Campaign(AssetLibrary.ReadLevelTexts().Select(LevelParser.Parse));
        var context = new GameContext(assets, sounds, fonts, screens, campaign, new JsonRecordStorage(), Close);
        screens.Replace(new MenuScreen(context));

        gameTimer.Tick += OnTick;
        clock.Start();
        gameTimer.Start();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var now = clock.Elapsed.TotalSeconds;
        var delta = Math.Min(now - lastTickSeconds, MaxFrameSeconds);
        lastTickSeconds = now;

        screens.Current?.Update(delta, input);
        input.EndFrame();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        UiDraw.SetupPixelArt(e.Graphics);
        screens.Current?.Draw(e.Graphics, ClientSize);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (input.KeyDown(e.KeyCode))
            screens.Current?.OnKeyPressed(e.KeyCode);
        e.Handled = true;
        e.SuppressKeyPress = true; // без системного «дзынь» на Enter и Esc
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        input.KeyUp(e.KeyCode);
        e.Handled = true;
    }

    /// <summary>Стрелки по умолчанию переключают фокус между контролами — забираем их себе.</summary>
    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Up or Keys.Down or Keys.Left or Keys.Right || base.IsInputKey(keyData);

    /// <summary>Окно потеряло фокус — KeyUp не придёт, иначе сапёр «залипнет» в движении.</summary>
    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        input.Clear();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        gameTimer.Stop();
        base.OnFormClosed(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            gameTimer.Dispose();
            sounds.Dispose();
            assets.Dispose();
            fonts.Dispose();
        }

        base.Dispose(disposing);
    }

    private void LoadIcon()
    {
        var path = Path.Combine(AssetLibrary.AssetsRoot, "app.ico");
        if (File.Exists(path))
            Icon = new Icon(path);
    }
}
