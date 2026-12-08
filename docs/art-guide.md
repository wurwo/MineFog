# Гайд по графике

Как выглядит «Сапёр в тумане», из каких спрайтов он собирается и как подключить их в WinForms. Механики и экраны описаны в [спецификации](specification.md), классы рендереров — в [диаграмме классов](class-diagram.md).

![Макет первого уровня](art/mockup_level1.png)

*Макет «Дороги к станции», собранный из готовых спрайтов: расчищенный зелёный проход со следом из цифр, белая метка щупа, флажок в тумане, луч фонаря вправо, в нём растяжка, рыхлая земля и камни.*

## Стиль

- **Пиксель-арт, вид сверху в три четверти.** Персонажей видно спереди и сбоку, землю — строго сверху.
- **Клетка 32×32 px, пиксель 2×2.** Каждый спрайт нарисован на сетке 16×16 и увеличен вдвое без сглаживания. Поэтому все пиксели в игре одного размера, и графика не выглядит сборной.
- **Контур одного цвета** (`outline`, почти чёрный с синевой) у всех персонажей, предметов и иконок. Рельеф без контура, чтобы клетки сливались в поле.
- **История в цвете.** Заминированное поле серо-бурое и холодное, туман тёмно-синий. Всё расчищенное становится ярко-зелёным, тёплые цвета (жёлтый, оранжевый, красный) остаются только для важного: опасности, цифр детектора, луча фонаря и звёзд.
- **Сапёр узнаётся с первого взгляда:** синяя каска с прозрачным забралом, синий бронежилет с жёлтой полосой и миноискатель в руке. Так выглядят группы гуманитарного разминирования, а не военные.

Графика целиком своя: её рисует скрипт [`tools/sprites/generate_sprites.py`](../tools/sprites/generate_sprites.py). Чужих лицензий и атрибуций не нужно, а любой спрайт можно поправить и пересобрать.

## Палитра

![Палитра](art/palette.png)

39 цветов, сгруппированных по материалам. Новые спрайты рисуются только ими; если цвета не хватает, он добавляется в `PALETTE` в скрипте и сюда.

| Группа | Цвета (тёмный → светлый) | Где используется |
| --- | --- | --- |
| Контур и туман | `outline` #1b1a24, `fog_deep` #141c30, `fog` #1d2b4a, `fog_light` #2c3e66 | контуры, туман, фон HUD |
| Земля | `ground_dark` #4f473d, `ground` #6b6152, `ground_light` #827764 | заминированное поле |
| Рыхлая земля | `loose_dark` #5a3f2a, `loose` #7a5638, `loose_light` #9a7350 | подсказка «здесь мина» |
| Камень | `stone_dark` #5f646b, `stone` #8a8f96, `stone_light` #b4b8bd | плиты, металл, проволока |
| Асфальт | `asphalt_dark` #2e3035, `asphalt` #3d3f45, `asphalt_light` #55585f | дорога, дым |
| Дерево | `wood_dark` #5e3b22, `wood` #8b5a33, `wood_light` #aa7444 | мостки, колышки, забор |
| Трава | `grass_dark` #3a7530, `grass` #4f9a3c, `grass_light` #74c04f | расчищенное поле, «обезврежено» |
| Олива | `olive_dark` #46512b, `olive` #5d6b3a, `olive_light` #7a8a4a | мины, форма, деревья |
| Синий | `blue_dark` #2f4a6b, `blue` #3a6ea5, `blue_light` #5f95cf, `visor` #a8d0ee | каска, жилет, бронепластины, цифра 1 |
| Кожа и шерсть | `skin_dark` #b97f58, `skin` #e0a77a, `fur` #9a6a3c, `fur_light` #c08f58 | люди, пёс |
| Акценты | `red_dark` #8e2723, `red` #d23c32, `orange` #f08a3c, `yellow` #f2c745 | флажок, взрыв, звёзды, цифры 3–8 |
| Светлые | `cream` #ece6d3, `white` #fbf8ef | текст, блики, бумага |

Цвета цифр детектора: 1 — `blue_light`, 2 — `grass_light`, 3 — `yellow`, 4 — `orange`, 5–8 — `red`. У каждой цифры тёмная обводка, поэтому её видно и на траве, и на асфальте.

## Набор спрайтов

![Все спрайты](art/sprite_sheet_preview.png)

Все файлы лежат в `src/MineFog.WinForms/Assets/Sprites/`. Имена в `snake_case`, номер в конце — кадр анимации или вариант. Спрайт клетки всегда 32×32 с прозрачным фоном, даже если сам предмет меньше: тогда его рисуют в координатах клетки без смещений.

| Папка | Файлы | Что это |
| --- | --- | --- |
| `tiles/` | `ground_0..2`, `grass_0..2`, `loose_ground`, `stone`, `asphalt`, `boardwalk`, `crater`, `exit` | Рельеф по `TerrainType`. Варианты земли и травы выбираются по координатам клетки, например `(x * 7 + y * 13) % 3`, чтобы поле не было однообразным и не мерцало между кадрами. `grass_*` рисуется вместо `ground_*` на расчищенных клетках, `crater` — на месте взрыва |
| `objects/` | `landmine`, `landmine_defused`, `proximity_mine_0..1`, `tripwire_h`, `tripwire_v`, `tripwire_post`, `flag`, `probe_safe`, `tree`, `explosion_0..3` | Мины (видны после проверки щупом, взрыва или конца уровня), растяжка из столбиков и проволоки, флажок, метка щупа «чисто», дерево для сада, 4 кадра взрыва |
| `sapper/` | `sapper_{down,up,left,right}_{0,1,2}` | Сапёр: 4 направления, кадр 0 — стоит, 1 и 2 — шаги |
| `characters/` | `dog_{left,right}_{0,1}`, `villager_{a,b}_{0,1}` | Пёс из третьего уровня, жители для финала |
| `readings/` | `reading_0..8` | Показания детектора, которые остаются на клетке. Ноль — маленькая точка «вокруг чисто» |
| `hud/` | `armor_full`, `armor_empty`, `flag`, `probe`, `clock`, `mine`, `detector`, `detector_bubble`, `star_full`, `star_empty`, `keycap` | Иконки HUD, облачко с показанием над сапёром, звёзды итога, клавиша для подсказок (букву пишет код поверх) |
| `fog/` | `fog_full`, `fog_half`, `fog_light` | Три плотности тумана с пиксельным дизерингом |
| `screens/` | `menu_background`, `final_background` (960×540), `note_paper` (320×192) | Деревня в тумане для меню и ожившая деревня для финала, листок для записки между уровнями |
| `Assets/app.ico` | — | Иконка окна и exe: мина с флажком |

Шрифт для текста меню и записок пока системный (например, `Consolas` или `Segoe UI` полужирный): у бесплатных пиксельных шрифтов редко есть кириллица. Цифры HUD можно рисовать спрайтами `reading_*` или тем же шрифтом.

## Порядок слоёв

`FieldRenderer`, `FogRenderer` и `HudRenderer` рисуют слои в таком порядке (так собран макет выше):

1. Рельеф: `tiles/*` по `TerrainType`, `grass_*` на расчищенных клетках.
2. Предметы на земле: открытые мины, растяжки, флажки, метки щупа, воронки.
3. Персонажи: пёс, затем сапёр с кадром по направлению и фазе шага.
4. Туман по `VisibilityMap`: ничего на видимых клетках, `fog_light` на дальнем конце луча, `fog_half` на уже исследованных клетках, `fog_full` на остальных.
5. Луч фонаря: полупрозрачная жёлтая заливка клеток луча, `Color.FromArgb(28, 242, 199, 69)`.
6. След из цифр `readings/*` — **после** тумана, чтобы его было видно в темноте: игроку не нужно держать цифры в голове.
7. Облачко `detector_bubble` с текущим показанием над головой сапёра.
8. Эффекты (`EffectsLayer`): взрыв `explosion_0..3` по 0,08 с на кадр, красная виньетка, тряска — сдвиг всей сцены перед шагом 1.
9. HUD поверх всего: полоса 40 px сверху с бронепластинами, флажками, щупом и таймером.

Анимации считаются в представлении от времени, модель о кадрах не знает. Шаг сапёра: кадры `1, 0, 2, 0` по 0,12 с, пока он двигается, и `0`, когда стоит. Мина с датчиком мигает: `proximity_mine_1` при тиканье каждые 0,25 с, при последней секунде — каждые 0,1 с.

## Подключение в WinForms

### Копирование в папку сборки

Спрайты должны попасть рядом с exe, иначе игра запустится из Visual Studio, но не из папки `bin`. В `MineFog.WinForms.csproj`:

```xml
<ItemGroup>
  <None Update="Assets\**\*" CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
<PropertyGroup>
  <ApplicationIcon>Assets\app.ico</ApplicationIcon>
</PropertyGroup>
```

В Visual Studio то же самое: выделить файлы в Solution Explorer → Properties → **Copy to Output Directory: Copy if newer**. Для иконки окна в свойствах `MainForm` задать `Icon` или в конструкторе загрузить `new Icon(path)`.

### Загрузка спрайтов

```csharp
public sealed class AssetLibrary : IDisposable
{
    private readonly string spritesRoot =
        Path.Combine(AppContext.BaseDirectory, "Assets", "Sprites");
    private readonly Dictionary<string, Image> cache = new();

    // name вида "tiles/stone" или "sapper/sapper_left_1"
    public Image GetSprite(string name)
    {
        if (cache.TryGetValue(name, out var image))
            return image;
        var path = Path.Combine(spritesRoot, name.Replace('/', Path.DirectorySeparatorChar) + ".png");
        using var stream = File.OpenRead(path);
        using var loaded = Image.FromStream(stream);
        image = new Bitmap(loaded);   // копия в памяти: файл не остаётся заблокированным
        cache[name] = image;
        return image;
    }

    public void Dispose()
    {
        foreach (var image in cache.Values)
            image.Dispose();
        cache.Clear();
    }
}
```

### Рисование

```csharp
protected override void OnPaint(PaintEventArgs e)
{
    var g = e.Graphics;
    g.InterpolationMode = InterpolationMode.NearestNeighbor; // пиксели не размываются
    g.PixelOffsetMode = PixelOffsetMode.Half;                // без сдвига на полпикселя
    g.DrawImage(assets.GetSprite("tiles/stone"), new Rectangle(x * 32, y * 32, 32, 32));
}
```

## Подводные камни

- **Относительные пути.** `Image.FromFile("Assets/...")` ищет файл от текущей папки процесса, а она бывает другой (запуск из ярлыка, из IDE, из Wine). Путь всегда строится от `AppContext.BaseDirectory`, как в `AssetLibrary`.
- **Copy to Output Directory.** Без него файлов нет в `bin/Debug/...`, и игра падает с `FileNotFoundException` при первом кадре. Проверка: после сборки открыть папку сборки и найти там `Assets/Sprites`.
- **Регистр букв в путях.** На Windows `Tiles/Stone.png` и `tiles/stone.png` — один файл, на Linux (сборка на Debian) — разные. Все имена в нижнем регистре, в коде так же.
- **Заблокированные файлы.** `Image.FromFile` держит файл открытым, пока жив `Image`. Загрузка через поток и копию `Bitmap` это убирает.
- **Загрузка в `OnPaint`.** Каждый спрайт грузится один раз и кэшируется; в `OnPaint` только `DrawImage`. Иначе — тормоза и утечка памяти.
- **Освобождение ресурсов.** `AssetLibrary` освобождается в `MainForm.Dispose` или в `FormClosed`. Кисти и перья, созданные в `OnPaint` (например, для луча и виньетки), — в `using` или один раз полями формы.
- **Размытые пиксели и масштаб DPI.** `DrawImage(image, x, y)` масштабирует картинку по её DPI. Всегда передавать прямоугольник с размером, ставить `NearestNeighbor` и `PixelOffsetMode.Half`. Если на ноутбуке с масштабом 125–150 % окно выглядит мыльным, в `Program.cs` вызвать `Application.SetHighDpiMode(HighDpiMode.SystemAware)`.
- **Мерцание.** `DoubleBuffered = true` в конструкторе `MainForm`; фон перерисовывается целиком в `OnPaint`, без `CreateGraphics()`.
- **Мелькание вариантов земли.** Вариант `ground_0..2` выбирается по координатам клетки, а не через `Random` при каждой отрисовке.

## Как менять графику

1. Поправить ASCII-картинку или функцию спрайта в [`tools/sprites/generate_sprites.py`](../tools/sprites/generate_sprites.py). Персонажи нарисованы символами: каждая буква — цвет из палитры, `.` — прозрачность.
2. Запустить из корня репозитория: `python3 tools/sprites/generate_sprites.py` (нужен `pip install pillow`).
3. Посмотреть `docs/art/sprite_sheet_preview.png` и `docs/art/mockup_level1.png`, закоммитить и PNG, и скрипт: `art: ...` или `feat(art): ...`.

Можно рисовать и вручную, например в [Aseprite](https://www.aseprite.org/) или бесплатном [LibreSprite](https://libresprite.github.io/): холст 16×16, только цвета палитры, экспорт с масштабом 200 %. Такие файлы не перезаписываются скриптом, если убрать их из `main()`.

## Что ещё не нарисовано

- Звуки (`.wav` для `SoundPlayer`): писк детектора, тиканье, взрыв, щелчок щупа.
- Кадры разминирования (сапёр на коленях) и прогресс удержания E — пока прогресс рисуется кодом кольцом или полоской.
- Рисунок ребёнка для записки и отдельные экраны выбора уровня — пока они собираются кодом из `note_paper`, `keycap` и фонов.
