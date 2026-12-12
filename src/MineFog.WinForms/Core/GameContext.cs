using MineFog.Model;
using MineFog.WinForms.Audio;
using MineFog.WinForms.Rendering;

namespace MineFog.WinForms.Core;

/// <summary>Общие для всех экранов сервисы: ассеты, звук, шрифты, стек экранов и кампания.</summary>
public sealed class GameContext(
    AssetLibrary assets,
    SoundManager sounds,
    GameFonts fonts,
    ScreenManager screens,
    Campaign campaign,
    IRecordStorage recordStorage,
    Action exitGame)
{
    public AssetLibrary Assets { get; } = assets;
    public SoundManager Sounds { get; } = sounds;
    public GameFonts Fonts { get; } = fonts;
    public ScreenManager Screens { get; } = screens;
    public Campaign Campaign { get; } = campaign;

    /// <summary>Лучшее время песочницы по сложностям.</summary>
    public RecordTable Records { get; } = recordStorage.Load();

    public void SaveRecords() => recordStorage.Save(Records);

    public void ExitGame() => exitGame();
}
