# Диаграмма классов

Диаграмма описывает, из каких классов будет состоять «Сапёр в тумане». Она построена по [спецификации](specification.md) и требованиям курса: строгий MVC, модель без зависимостей от WinForms, модульные тесты на модель.

## Что уже есть в коде (MVP)

Диаграмма ниже — целевая архитектура всей игры. В MVP реализована её часть, остальное добавляется теми же классами-наследниками и экранами:

| Готово | Ещё нет |
| --- | --- |
| `GridPos`, `Direction`, `TerrainType`, `Tile`, `Minefield` | |
| `Mine` → `LandMine`, `Tripwire`, `ProximityMine`; `MineState` (`Armed`, `Exploded`, `Defused`) | |
| `GameSession` с событиями, `Sapper`, `MineDetector`, `Flashlight`, `VisibilityMap` | |
| `TimedAction` → `Probe`, `DefuseAction`; `FlagPouch`; `ScoreTracker`, `LevelResult` | |
| `Dog`, `ILevelGoal` → `ReachExitGoal(RequireDog)`; `LevelDefinition`, `LevelParser`, `Campaign`, `SessionFactory`, `Solver` | |
| WinForms: `MainForm`, `ScreenManager`, `IScreen`, `InputState`, `GameController`, `FieldRenderer`, `FogRenderer`, `HudRenderer`, `EffectsLayer`, `SoundManager`, `AssetLibrary` | |
| Песочница: `Difficulty`, `DifficultySettings`, `SandboxGenerator`, `ClearAllMinesGoal`, `RecordTable`, `IRecordStorage` → `JsonRecordStorage` | |
| Экраны: `MenuScreen`, `LevelSelectScreen`, `SandboxSetupScreen`, `SandboxSummaryScreen`, `NoteScreen`, `GameScreen`, `PauseScreen`, `LevelSummaryScreen`, `FinalScreen` | |

Отличия кода от диаграммы:

- У `Mine` два способа сработать: `ShouldExplodeOnEnter(GridPos)` (наступили) и `Update(deltaSeconds, sapperCell)` (сработала сама, это мина с датчиком). Отсчёт мины с датчиком — `IsTicking` и `TimeLeft` вместо состояния `Ticking`. Клетки мины — `CoveredCells()`: у растяжки это вся проволока.
- Замеченная в луче растяжка помечается как `Tile.IsMineRevealed`, как мина, найденная щупом: её видно, войти нельзя, можно перерезать клавишей E без флажка. Событие `TripwireSpotted`; у мины с датчиком — `ProximityArmed`.
- Параметры сессии (броня, заряды щупа, длина луча, контрольное время) собраны в `SessionOptions`, а `GameSession` принимает их в конструкторе.
- Решатель: `Solver.CanReachExitWithoutGuessing(Minefield)`. Он знает то же, что игрок: цифры детектора, рельеф соседних клеток (камень, асфальт, мостки безопасны; под рыхлой землёй всегда мина) и безопасную стартовую зону.
- Стрелка сразу ведёт сапёра (`GameSession.Move`), а Shift + стрелка поворачивает его на месте (`GameSession.Turn`): так можно повернуться к опасной клетке, чтобы поставить флажок, не наступая на неё.
- Разминировать (E) можно только клетку с флажком или мину, найденную щупом: иначе E стал бы бесплатным щупом. Разминирование пустой клетки под флажком засчитывается как ошибка.
- Пёс задаётся на карте символом `D` и передаётся в `GameSession` отдельно; на уровне с псом цель — `ReachExitGoal(requireDog: true)`. Пёс идёт по клеткам, откуда ушёл сапёр, поэтому мин не задевает. Решатель тоже требует подойти к псу.
- Добавлен рельеф `TerrainType.Tree`: мины под деревом нет, но пройти нельзя. Густой туман уровня (`fog: dense`) — свойство `LevelDefinition.DenseFog`, его читает только `FogRenderer`.
- Решатель: ещё `Solver.CanClearWithoutGuessing(Minefield)` для песочницы — каждую мину можно вычислить и встать к ней лицом. Оба метода учитывают, что известную мину можно обезвредить и пройти через неё. У поля песочницы нет выхода: `Minefield.Exit` совпадает со стартом, `HasExit = false`. В `DifficultySettings` число мин делится на обычные, растяжки (`TripwireCount`) и мины с датчиком (`ProximityMineCount`).
- `GameScreen` играет любой режим через `GameMode`: `StoryMode` (текущий уровень кампании) и `SandboxMode` (сложность + зерно генератора, поэтому «заново на этом поле» даёт то же поле). Режим создаёт сессию и экран итога.
- «Поле оживает» после победы рисует `VillageRevival` в представлении: туман рассеивается, жители идут по расчищенной тропе. Тропу ищет модельный `PathFinder.FindPath` по посещённым клеткам. Заставка о деревне — `IntroScreen`.
- В представлении добавлены вспомогательные классы: `GameContext` (общие сервисы экранов), `MenuList`, `UiDraw`, `Palette`, `GameFonts`, `TutorialHints` (подсказка внизу экрана), `HowToPlayScreen`.

## Слои и проекты

```mermaid
flowchart LR
    subgraph WinForms["MineFog.WinForms — представление и контроллер"]
        Forms["MainForm, экраны"]
        Controller["GameController"]
        Render["Рендереры, звук, ассеты"]
    end
    subgraph Model["MineFog.Model — модель"]
        Session["GameSession"]
        World["Поле, мины, сапёр, инструменты"]
        Levels["Уровни, песочница, решатель, счёт"]
    end
    Tests["MineFog.Tests — NUnit"]

    Forms --> Controller
    Controller -->|"вызывает методы"| Session
    Render -->|"читает состояние"| Session
    Session -.->|"события"| Render
    Session --> World
    Session --> Levels
    Tests --> Model
```

- `MineFog.Model` не ссылается на `System.Windows.Forms` и `System.Drawing`: в модели нет `Form`, `Image`, `Timer`, `Keys`, `Color`. Время приходит снаружи параметром `deltaSeconds`, поэтому модель тестируется без окна и без ожидания.
- Форма и экраны только рисуют и передают ввод. Решения «взорвался ли сапёр», «пройден ли уровень», «сколько звёзд» принимает модель.
- Модель сообщает о происшествиях событиями C# (`Exploded`, `MineDefused` и т. д.). Представление подписывается на них, чтобы включить звук, тряску экрана и анимацию. Сама модель о звуке и тряске ничего не знает.

## Модель: поле и мины

```mermaid
classDiagram
    direction TB

    class GridPos {
        <<record struct>>
        +int X
        +int Y
        +Offset(Direction dir) GridPos
        +Neighbors8() IEnumerable~GridPos~
        +ChebyshevDistance(GridPos other) int
    }

    class Direction {
        <<enumeration>>
        Up
        Down
        Left
        Right
    }

    class TerrainType {
        <<enumeration>>
        Ground
        LooseGround
        Stone
        Asphalt
        Boardwalk
    }

    class Tile {
        +GridPos Position
        +TerrainType Terrain
        +Mine? Mine
        +bool IsFlagged
        +bool IsVisited
        +bool IsExplored
        +bool IsCleared
        +int? DetectorReading
        +bool CanHoldMine
        +bool IsSafeTerrain
    }

    class Minefield {
        +int Width
        +int Height
        +GridPos Start
        +GridPos Exit
        +IReadOnlyList~Mine~ Mines
        +this[GridPos pos] Tile
        +Contains(GridPos pos) bool
        +CountDetectableMinesAround(GridPos pos) int
        +GetMineAt(GridPos pos) Mine?
        +IsInStartZone(GridPos pos) bool
        +ActiveMinesLeft() int
    }

    class MineState {
        <<enumeration>>
        Armed
        Ticking
        Exploded
        Defused
    }

    class Mine {
        <<abstract>>
        +GridPos Position
        +MineState State
        +bool IsDetectable*
        +bool IsActive
        +Covers(GridPos pos) bool
        +OnSapperMoved(GridPos sapperCell) bool*
        +Update(double deltaSeconds, GridPos sapperCell) bool
        +Defuse()
        +Explode()
    }

    class LandMine {
        +bool IsDetectable = true
        +OnSapperMoved(GridPos sapperCell) bool
    }

    class Tripwire {
        +GridPos End
        +bool IsDetectable = false
        +Covers(GridPos pos) bool
        +OnSapperMoved(GridPos sapperCell) bool
    }

    class ProximityMine {
        +double FuseSeconds = 3
        +int TriggerRadius
        +double TimeLeft
        +bool IsDetectable = true
        +OnSapperMoved(GridPos sapperCell) bool
        +Update(double deltaSeconds, GridPos sapperCell) bool
    }

    Minefield "1" *-- "many" Tile
    Minefield "1" o-- "many" Mine
    Tile --> TerrainType
    Tile --> "0..1" Mine
    Mine <|-- LandMine
    Mine <|-- Tripwire
    Mine <|-- ProximityMine
    Mine --> MineState
    GridPos ..> Direction
```

- `Tile` — клетка поля. Хранит рельеф, мину (если есть), флажок и `DetectorReading` — то самое показание, которое остаётся на клетке после ухода сапёра (след из цифр).
- `TerrainType` задаёт, что видно в луче фонаря: на камне, асфальте и мостках мины не бывает (`IsSafeTerrain`), рыхлая земля — подсказка, что мина здесь.
- `Mine` — абстрактный класс с общим состоянием. Каждый тип мины сам решает, когда взорваться: `OnSapperMoved` и `Update` возвращают `true`, если мина сработала. Так новый тип мины добавляется новым подклассом, без `switch` по типам.
- `Tripwire` занимает несколько клеток (от `Position` до `End`), поэтому есть `Covers`. `IsDetectable = false`: детектор её не считает.
- `ProximityMine` начинает тикать, когда сапёр входит в радиус, и взрывается через `FuseSeconds`, если он не ушёл и не обезвредил её.

## Модель: сессия, сапёр, инструменты, счёт

```mermaid
classDiagram
    direction TB

    class GameSession {
        +Minefield Field
        +Sapper Sapper
        +MineDetector Detector
        +Flashlight Flashlight
        +Probe Probe
        +FlagPouch Flags
        +DefuseAction Defuse
        +VisibilityMap Visibility
        +Dog? Dog
        +ScoreTracker Score
        +SessionState State
        +ILevelGoal Goal
        +Move(Direction dir, double deltaSeconds)
        +StopMoving()
        +UseProbe()
        +ToggleFlag()
        +BeginDefuse()
        +CancelDefuse()
        +Update(double deltaSeconds)
        +Pause()
        +Resume()
        +event CellEntered
        +event Exploded
        +event MineDefused
        +event ProximityArmed
        +event ProbeStarted
        +event ProbeFinished
        +event FlagToggled
        +event DefuseStarted
        +event DefuseCancelled
        +event DogJoined
        +event ArmorLost
        +event LevelWon
        +event LevelLost
    }

    class SessionState {
        <<enumeration>>
        Playing
        Paused
        Won
        Lost
    }

    class Sapper {
        +Vector2 Position
        +GridPos Cell
        +Direction Facing
        +float Speed
        +int Armor
        +int MaxArmor
        +bool IsKnockedBack
        +FacingCell() GridPos
        +Move(Direction dir, double deltaSeconds, Minefield field)
        +TakeHit(GridPos blastCenter)
        +Update(double deltaSeconds)
    }

    class Dog {
        +Vector2 Position
        +GridPos Cell
        +bool IsFollowing
        +Update(double deltaSeconds, Sapper sapper)
    }

    class MineDetector {
        +Scan(Minefield field, GridPos cell) int
    }

    class Flashlight {
        +int BeamLength
        +GetLitCells(Minefield field, GridPos from, Direction dir) IEnumerable~GridPos~
    }

    class VisibilityMap {
        +IsVisible(GridPos pos) bool
        +IsLit(GridPos pos) bool
        +Recalculate(Minefield field, Sapper sapper, Flashlight light)
    }

    class TimedAction {
        <<abstract>>
        +double Duration
        +double Elapsed
        +bool IsRunning
        +double Progress
        +Start(GridPos target)
        +Cancel()
        +Update(double deltaSeconds) bool
    }

    class Probe {
        +int Charges
        +double Duration = 1
        +bool? LastResult
        +CanUse() bool
    }

    class DefuseAction {
        +double Duration = 2
    }

    class FlagPouch {
        +int Total
        +int Remaining
        +TryPlace(Tile tile) bool
        +Remove(Tile tile)
    }

    class ScoreTracker {
        +double ElapsedSeconds
        +int MinesDefused
        +int WrongFlags
        +int Explosions
        +AddTime(double deltaSeconds)
        +CalculateStars(double parTimeSeconds) int
        +ToResult(string levelId) LevelResult
    }

    class LevelResult {
        <<record>>
        +string LevelId
        +double TimeSeconds
        +int MinesDefused
        +int Mistakes
        +int Stars
    }

    class ILevelGoal {
        <<interface>>
        +IsAchieved(GameSession session) bool
        +ProgressText(GameSession session) string
    }

    class ReachExitGoal {
        +bool RequireDog
    }

    class ClearAllMinesGoal

    GameSession *-- Sapper
    GameSession *-- MineDetector
    GameSession *-- Flashlight
    GameSession *-- Probe
    GameSession *-- FlagPouch
    GameSession *-- DefuseAction
    GameSession *-- VisibilityMap
    GameSession *-- ScoreTracker
    GameSession o-- "0..1" Dog
    GameSession --> SessionState
    GameSession --> ILevelGoal
    GameSession --> Minefield
    TimedAction <|-- Probe
    TimedAction <|-- DefuseAction
    ILevelGoal <|.. ReachExitGoal
    ILevelGoal <|.. ClearAllMinesGoal
    ScoreTracker ..> LevelResult
    VisibilityMap ..> Flashlight
```

- `GameSession` — единственная точка входа для контроллера. На каждое действие игрока из таблицы управления есть свой метод: `Move`, `UseProbe`, `ToggleFlag`, `BeginDefuse`/`CancelDefuse` (удержание E), `Pause`. `Update(deltaSeconds)` двигает мир на один шаг: тиканье мин, прогресс щупа и разминирования, отброс сапёра, пёс, проверка победы и поражения.
- `Sapper` двигается плавно (`Vector2 Position` из `System.Numerics`), а для правил использует клетку `Cell`. `TakeHit` снимает бронепластину и запускает отброс от центра взрыва.
- Щуп (1 с) и разминирование (2 с) — действия с длительностью, поэтому у них общий предок `TimedAction`. Если сапёр отошёл, действие отменяется.
- `ILevelGoal` — паттерн «стратегия» для условия победы. Сюжетный уровень использует `ReachExitGoal` (на третьем уровне с `RequireDog = true`), песочница — `ClearAllMinesGoal`. Поражение одно для всех: `Sapper.Armor == 0`.
- `ScoreTracker` считает время, обезвреженные мины и ошибки и переводит их в 1–3 звезды.

## Модель: уровни, песочница, решатель

```mermaid
classDiagram
    direction TB

    class LevelDefinition {
        <<record>>
        +string Id
        +string Title
        +string NoteText
        +string[] MapRows
        +double ParTimeSeconds
        +int ProbeCharges
        +int Armor
        +int BeamLength
        +bool HasDog
    }

    class LevelParser {
        <<static>>
        +Parse(string text) LevelDefinition
        +BuildField(LevelDefinition level) Minefield
    }

    class Campaign {
        +IReadOnlyList~LevelDefinition~ Levels
        +int CurrentIndex
        +IReadOnlyDictionary~string, LevelResult~ Results
        +LevelDefinition Current
        +bool IsFinished
        +SelectLevel(int index)
        +Complete(LevelResult result)
        +MoveNext() bool
    }

    class Difficulty {
        <<enumeration>>
        Novice
        Sapper
        Veteran
    }

    class DifficultySettings {
        <<record>>
        +int Width
        +int Height
        +int MineCount
        +bool HasTripwires
        +bool HasProximityMines
        +int ProbeCharges
        +int Armor
        +int BeamLength
        +For(Difficulty d)$ DifficultySettings
    }

    class SandboxGenerator {
        -Random random
        -Solver solver
        +Generate(DifficultySettings settings) Minefield
    }

    class Solver {
        +IsSolvableWithoutGuessing(Minefield field, ILevelGoal goal) bool
    }

    class RecordTable {
        +GetBestTime(Difficulty d) double?
        +TrySetRecord(Difficulty d, double seconds) bool
    }

    class IRecordStorage {
        <<interface>>
        +Load() RecordTable
        +Save(RecordTable table)
    }

    class SessionFactory {
        <<static>>
        +FromLevel(LevelDefinition level) GameSession
        +FromSandbox(DifficultySettings settings, Minefield field) GameSession
    }

    LevelParser ..> LevelDefinition
    LevelParser ..> Minefield
    Campaign o-- "3" LevelDefinition
    Campaign --> "many" LevelResult
    DifficultySettings ..> Difficulty
    SandboxGenerator --> Solver
    SandboxGenerator ..> DifficultySettings
    SandboxGenerator ..> Minefield
    IRecordStorage ..> RecordTable
    RecordTable ..> Difficulty
    SessionFactory ..> LevelDefinition
    SessionFactory ..> DifficultySettings
    SessionFactory ..> GameSession
```

- Уровни хранятся в текстовых файлах в `Assets/Levels`: одна строка — ряд клеток, символ — рельеф или мина. `LevelParser.Parse` принимает уже прочитанный текст, а не путь к файлу. Файл читает WinForms-проект, поэтому тесты подают уровень строкой.
- `Solver` проходит поле одной логикой (цифры детектора плюс то, что видно в фонаре) и отвечает, можно ли победить без угадывания. Его используют тест «каждый уровень проходится» и `SandboxGenerator`, который перегенерирует поле, пока решатель не скажет «да».
- `Random` передаётся в генератор снаружи: в тестах с фиксированным зерном поле всегда одно и то же.
- `IRecordStorage` объявлен в модели, а реализован в WinForms-проекте (`JsonRecordStorage`), потому что работа с диском — это не правила игры.
- `SessionFactory` собирает `GameSession` из уровня или настроек песочницы: заряды щупа, бронепластины, длину луча, цель.

## Представление и контроллер (WinForms)

```mermaid
classDiagram
    direction TB

    class Form {
        <<WinForms>>
    }

    class MainForm {
        -Timer gameTimer
        -Stopwatch clock
        -ScreenManager screens
        -InputState input
        #OnPaint(PaintEventArgs e)
        #OnKeyDown(KeyEventArgs e)
        #OnKeyUp(KeyEventArgs e)
        -OnTick(object sender, EventArgs e)
    }

    class ScreenManager {
        +IScreen Current
        +Push(IScreen screen)
        +Pop()
        +Replace(IScreen screen)
    }

    class IScreen {
        <<interface>>
        +Update(double deltaSeconds, InputState input)
        +Draw(Graphics g, Size clientSize)
        +OnKeyPressed(Keys key)
    }

    class MenuScreen {
        -string[] items
        -int selected
    }
    class LevelSelectScreen
    class SandboxSetupScreen
    class NoteScreen
    class PauseScreen
    class LevelSummaryScreen
    class FinalScreen

    class GameScreen {
        -GameController controller
        -FieldRenderer fieldRenderer
        -FogRenderer fogRenderer
        -HudRenderer hudRenderer
        -EffectsLayer effects
    }

    class GameController {
        -GameSession session
        +HandleInput(InputState input, double deltaSeconds)
        +Tick(double deltaSeconds)
        +RestartLevel()
    }

    class InputState {
        +IsDown(Keys key) bool
        +WasPressed(Keys key) bool
        +KeyDown(Keys key)
        +KeyUp(Keys key)
        +EndFrame()
    }

    class FieldRenderer {
        +Draw(Graphics g, GameSession session, Point cameraOffset)
    }
    class FogRenderer {
        +Draw(Graphics g, VisibilityMap visibility, Point cameraOffset)
    }
    class HudRenderer {
        +Draw(Graphics g, GameSession session)
    }

    class EffectsLayer {
        +double ShakeTimeLeft
        +double VignetteAlpha
        +OnExploded(object sender, ExplosionEventArgs e)
        +Update(double deltaSeconds)
        +GetShakeOffset() Point
        +DrawOverlay(Graphics g, Size clientSize)
    }

    class SoundManager {
        -List~MediaPlayer~ effectPlayers
        -MediaPlayer music
        +double EffectsVolume
        +double MusicVolume
        +Load(string soundsFolder)
        +Subscribe(GameSession session)
        +Unsubscribe(GameSession session)
        +Play(string name)
        +PlayDetectorBeep(int reading)
        +StartLoop(string name)
        +StopLoop()
        +PlayMusic(string name)
        +Update(double deltaSeconds, GameSession session)
        +Dispose()
    }

    class MediaPlayer {
        <<WPF>>
    }

    class AssetLibrary {
        +GetSprite(string name) Image
        +LoadLevelText(string id) string
        +Dispose()
    }

    class JsonRecordStorage

    Form <|-- MainForm
    MainForm *-- ScreenManager
    MainForm *-- InputState
    ScreenManager o-- IScreen
    IScreen <|.. MenuScreen
    IScreen <|.. LevelSelectScreen
    IScreen <|.. SandboxSetupScreen
    IScreen <|.. NoteScreen
    IScreen <|.. PauseScreen
    IScreen <|.. LevelSummaryScreen
    IScreen <|.. FinalScreen
    IScreen <|.. GameScreen
    GameScreen *-- GameController
    GameScreen *-- FieldRenderer
    GameScreen *-- FogRenderer
    GameScreen *-- HudRenderer
    GameScreen *-- EffectsLayer
    GameController --> GameSession
    FieldRenderer ..> AssetLibrary
    HudRenderer ..> AssetLibrary
    MainForm *-- SoundManager
    SoundManager *-- "many" MediaPlayer
    SoundManager ..> GameSession
    IRecordStorage <|.. JsonRecordStorage
```

- `MainForm` — единственная форма. В конструкторе: `DoubleBuffered = true`, `KeyPreview = true`. Таймер `System.Windows.Forms.Timer` с `Interval = 16`; в `OnTick` берётся реальное время кадра из `Stopwatch`, вызывается `screens.Current.Update(...)`, затем `Invalidate()`. Рисование — только в `OnPaint`.
- Экраны из спецификации (меню, выбор уровня, выбор сложности, записка, пауза, итог, финал) — классы `IScreen`, а не отдельные формы. Так фокус клавиатуры всегда у `MainForm` и не теряется при переходах. `PauseScreen` кладётся поверх `GameScreen` через `Push` и рисует его под затемнением.
- `GameController` переводит клавиши в методы модели: стрелки и WASD → `Move`, Q → `UseProbe`, F → `ToggleFlag`, нажатие и отпускание E → `BeginDefuse`/`CancelDefuse`. Логики правил в нём нет.
- `InputState` помнит, какие клавиши зажаты: это нужно для плавного движения и удержания E, потому что `KeyDown` приходит с задержкой автоповтора.
- `EffectsLayer` и `SoundManager` подписаны на события модели. Тряска экрана, виньетка и звук живут только в представлении.
- `SoundManager` принадлежит `MainForm`, а не `GameScreen`, чтобы музыка не обрывалась при смене экрана. Звук играет `System.Windows.Media.MediaPlayer` (`<UseWPF>true</UseWPF>`): в отличие от `SoundPlayer`, он умеет накладывать звуки. Какой звук на какое событие и подводные камни — в [гайде по звуку](sound-guide.md).
- `AssetLibrary` загружает спрайты один раз по пути от `AppContext.BaseDirectory` (а не от текущей папки) и освобождает их в `Dispose`.

## Что проверяют тесты

Тесты в `MineFog.Tests` работают только с классами модели:

| Класс | Пример теста |
| --- | --- |
| `Minefield`, `MineDetector` | Клетка рядом с двумя обычными минами и растяжкой показывает 2. |
| `GameSession`, `Sapper` | Шаг на мину отнимает бронепластину, отбрасывает сапёра и вызывает `Exploded`. |
| `FlagPouch` | Флажок нельзя поставить, если флажки кончились. |
| `ProximityMine` | Через 3 секунды `Update` мина взрывается, если сапёр не ушёл. |
| `Probe`, `DefuseAction` | Щуп тратит заряд и через 1 секунду даёт точный ответ; отход отменяет разминирование. |
| `ReachExitGoal`, `ClearAllMinesGoal` | Уровень пройден, когда сапёр (и пёс) у выхода; песочница — когда обезврежена последняя мина. |
| `Solver`, `LevelParser` | Каждый файл уровня проходится без угадывания. |
| `SandboxGenerator` | С фиксированным зерном поле нужного размера и с нужным числом мин, и решатель его проходит. |
| `ScoreTracker` | Быстрое прохождение без ошибок даёт 3 звезды. |
