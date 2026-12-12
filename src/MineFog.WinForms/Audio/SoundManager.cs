using System.Diagnostics;
using MineFog.Model;
using MediaPlayer = System.Windows.Media.MediaPlayer;

namespace MineFog.WinForms.Audio;

/// <summary>
/// Звук и музыка. MediaPlayer (из WPF) в отличие от SoundPlayer умеет играть несколько звуков сразу.
/// Звук — украшение: если файла нет или в системе нет кодека (например, в Wine),
/// игра продолжает работать молча.
/// Все вызовы — только из UI-потока (конструктор формы, клавиши, таймер).
/// </summary>
public sealed class SoundManager : IDisposable
{
    private const int PlayersPerEffect = 2;
    private const double ArmorSoundDelay = 0.5;

    private readonly Dictionary<string, MediaPlayer[]> pools = new();
    private readonly Dictionary<string, int> nextIndex = new();
    private readonly MediaPlayer music = new();
    private readonly MediaPlayer loop = new();
    private string? currentMusic;
    private double armorSoundTimer = -1;
    private bool enabled = true;

    public double EffectsVolume { get; set; } = 0.8;
    public double MusicVolume { get; set; } = 0.45;

    public void Load(string soundsFolder)
    {
        try
        {
            foreach (var path in Directory.GetFiles(soundsFolder, "*.wav"))
            {
                var name = Path.GetFileNameWithoutExtension(path);
                var pool = new MediaPlayer[PlayersPerEffect];
                for (var i = 0; i < pool.Length; i++)
                {
                    pool[i] = new MediaPlayer { Volume = EffectsVolume };
                    pool[i].MediaFailed += (_, e) => Debug.WriteLine($"Звук {name}: {e.ErrorException?.Message}");
                    pool[i].Open(new Uri(path, UriKind.Absolute));
                }

                pools[name] = pool;
                nextIndex[name] = 0;
            }

            music.MediaEnded += (_, _) => Restart(music);
            loop.MediaEnded += (_, _) => Restart(loop);
        }
        catch (Exception ex) // нет папки, нет Media Foundation (Wine) и т. п.: играем без звука
        {
            Debug.WriteLine($"Звук отключён: {ex.Message}");
            enabled = false;
        }
    }

    public void Play(string name)
    {
        if (!enabled || !pools.TryGetValue(name, out var pool))
            return;
        var index = nextIndex[name];
        nextIndex[name] = (index + 1) % pool.Length;
        var player = pool[index];
        player.Volume = EffectsVolume;
        player.Position = TimeSpan.Zero;
        player.Play();
    }

    /// <summary>Музыка или фон уровня по кругу. Повторный вызов с тем же именем не перезапускает трек.</summary>
    public void PlayMusic(string name)
    {
        if (!enabled || currentMusic == name)
            return;
        currentMusic = name;
        music.Open(new Uri(Path.Combine(Rendering.AssetLibrary.SoundsRoot, name + ".wav"), UriKind.Absolute));
        music.Volume = MusicVolume;
        music.Play();
    }

    public void StartLoop(string name)
    {
        if (!enabled)
            return;
        loop.Open(new Uri(Path.Combine(Rendering.AssetLibrary.SoundsRoot, name + ".wav"), UriKind.Absolute));
        loop.Volume = EffectsVolume;
        loop.Play();
    }

    public void StopLoop()
    {
        if (enabled)
            loop.Stop();
    }

    public void Subscribe(GameSession session)
    {
        session.CellEntered += OnCellEntered;
        session.Exploded += OnExploded;
        session.ArmorLost += OnArmorLost;
        session.ProbeStarted += OnProbeStarted;
        session.ProbeFinished += OnProbeFinished;
        session.FlagToggled += OnFlagToggled;
        session.DefuseStarted += OnDefuseStarted;
        session.DefuseCancelled += OnDefuseCancelled;
        session.MineDefused += OnMineDefused;
        session.LevelWon += OnLevelWon;
        session.LevelLost += OnLevelLost;
    }

    public void Unsubscribe(GameSession session)
    {
        session.CellEntered -= OnCellEntered;
        session.Exploded -= OnExploded;
        session.ArmorLost -= OnArmorLost;
        session.ProbeStarted -= OnProbeStarted;
        session.ProbeFinished -= OnProbeFinished;
        session.FlagToggled -= OnFlagToggled;
        session.DefuseStarted -= OnDefuseStarted;
        session.DefuseCancelled -= OnDefuseCancelled;
        session.MineDefused -= OnMineDefused;
        session.LevelWon -= OnLevelWon;
        session.LevelLost -= OnLevelLost;
        StopLoop();
        armorSoundTimer = -1;
    }

    /// <summary>Отложенные звуки: удар по бронепластине через полсекунды после взрыва.</summary>
    public void Update(double deltaSeconds)
    {
        if (armorSoundTimer < 0)
            return;
        armorSoundTimer -= deltaSeconds;
        if (armorSoundTimer < 0)
            Play("armor_lost");
    }

    private void OnCellEntered(object? sender, CellEnteredEventArgs e)
    {
        Play($"detector_{Math.Clamp(e.Reading, 0, 8)}");
        Play(e.Terrain.IsSafe() ? "step_stone" : "step_soil");
    }

    private void OnExploded(object? sender, CellEventArgs e)
    {
        StopLoop();
        Play("explosion");
    }

    private void OnArmorLost(object? sender, EventArgs e) => armorSoundTimer = ArmorSoundDelay;
    private void OnProbeStarted(object? sender, CellEventArgs e) => Play("probe_start");
    private void OnProbeFinished(object? sender, ProbeResultEventArgs e) => Play(e.FoundMine ? "probe_mine" : "probe_safe");
    private void OnFlagToggled(object? sender, FlagEventArgs e) => Play(e.Placed ? "flag_place" : "flag_remove");
    private void OnDefuseStarted(object? sender, CellEventArgs e) => StartLoop("defuse_work");
    private void OnDefuseCancelled(object? sender, CellEventArgs e) => StopLoop();

    private void OnMineDefused(object? sender, DefuseResultEventArgs e)
    {
        StopLoop();
        Play(e.WasMine ? "defuse_done" : "flag_remove");
    }

    private void OnLevelWon(object? sender, EventArgs e) => Play("level_won");
    private void OnLevelLost(object? sender, EventArgs e) => Play("level_lost");

    private static void Restart(MediaPlayer player)
    {
        player.Position = TimeSpan.Zero;
        player.Play();
    }

    public void Dispose()
    {
        foreach (var player in pools.Values.SelectMany(p => p))
            player.Close();
        pools.Clear();
        music.Close();
        loop.Close();
    }
}
