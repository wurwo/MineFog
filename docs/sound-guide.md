# Гайд по звуку

Звуки «Сапёра в тумане»: какой у них стиль, какие файлы есть, когда каждый звучит и как подключить их в Windows Forms через `MediaPlayer`.

## Стиль

Тёплое ретро в духе 8-битной приставки, но без резкого писка: мягкие треугольные и пульсовые волны, фильтр, срезающий верхи, и лёгкое эхо маленькой комнаты. Так звук подходит к вечерней пиксельной палитре из [гайда по графике](art-guide.md).

- **Миноискатель звучит музыкально.** Показания 1–8 — ноты пентатоники ля минор, поэтому след из писков складывается в мелодию, а не раздражает. Ноль — мягкое низкое «буп».
- **Опасность — ниже и громче, успех — выше и мягче.** Обезвреженная мина и звёзды — восходящие арпеджио и колокольчик, взрыв — глухой низкий удар без режущих верхов.
- **Интерфейс и шаги тихие**, чтобы не забивать миноискатель, на который игрок опирается.

Почти все звуки синтезирует скрипт [`tools/sounds/generate_sounds.py`](../tools/sounds/generate_sounds.py), без чужих сэмплов. Два звука, `dog_bark.wav` и `probe_mine.wav`, записаны отдельно; скрипт их не создаёт и не перезаписывает.

## Формат

WAV PCM, 16 бит, моно, 44,1 кГц. Файлы лежат в `src/MineFog.WinForms/Assets/Sounds/`, имена в нижнем регистре. Эффекты короткие, обычно меньше секунды. Музыка и фон — бесшовные петли.

## Список звуков

| Файл | Когда звучит | Источник в коде |
| --- | --- | --- |
| `detector_0.wav` … `detector_8.wav` | Сапёр вошёл в новую клетку, нота = показание детектора | `CellEntered` |
| `step_soil.wav` | Шаг по земле и рыхлой земле, раз в ~0,3 с при движении | `SoundManager.Update` по пройденному пути |
| `step_stone.wav` | Шаг по камню, асфальту, мосткам | то же |
| `probe_start.wav` | Q: щуп входит в землю | `ProbeStarted` |
| `probe_safe.wav` | Щуп: мины нет | `ProbeFinished`, ответ `false` |
| `probe_mine.wav` | Щуп: мина! (3 с) | `ProbeFinished`, ответ `true` |
| `flag_place.wav` / `flag_remove.wav` | F: флажок поставлен или снят | `FlagToggled` |
| `defuse_work.wav` | Петля 1 с, пока идёт разминирование | `DefuseStarted` → `DefuseCancelled` или `MineDefused` |
| `defuse_done.wav` | Мина обезврежена | `MineDefused` (обычная мина и мина с датчиком) |
| `wire_cut.wav` | Растяжка перерезана | `MineDefused`, мина — `Tripwire` |
| `proximity_arm.wav` | Мина с датчиком начала отсчёт | `ProximityArmed` |
| `proximity_tick.wav` | Тик, всё чаще за 3 с (от 0,33 до 0,1 с между тиками) | `SoundManager.Update` по `ProximityMine.TimeLeft` |
| `explosion.wav` | Подрыв | `Exploded` |
| `armor_lost.wav` | Через 0,5 с после взрыва: удар по бронепластине | `ArmorLost` |
| `level_won.wav` / `level_lost.wav` | Уровень пройден / пластины кончились | `LevelWon` / `LevelLost` |
| `star_1.wav` … `star_3.wav` | Экран итога: каждая звезда, по порядку | `LevelSummaryScreen` |
| `ui_move.wav`, `ui_select.wav`, `ui_back.wav` | Стрелки, Enter, Esc в меню | экраны меню |
| `pause.wav` | Esc во время игры | `GameScreen` |
| `paper.wav` | Записка между уровнями | `NoteScreen` |
| `dog_bark.wav` | Уровень 3: пёс найден и идёт за сапёром | `DogJoined` |
| `music_menu.wav` | Петля 23 с: меню, выбор уровня и сложности | экраны меню |
| `ambient_field.wav` | Петля 12 с: ветер, фон всех уровней | `GameScreen` |
| `music_final.wav` | Петля 19 с: финальный экран, ожившая деревня | `FinalScreen` |

## Почему `MediaPlayer`, а не `SoundPlayer`

`System.Media.SoundPlayer` играет только один звук за раз: каждый новый `Play()` обрывает предыдущий. С ним музыка замолкала бы при каждом писке детектора. `System.Windows.Media.MediaPlayer` входит в .NET (сборка `PresentationCore`), дополнительных пакетов не нужно. Каждый экземпляр играет свой звук, поэтому эффекты накладываются на музыку и друг на друга, а громкость задаётся отдельно.

Подключение — одна строка в `MineFog.WinForms.csproj` рядом с `UseWindowsForms`:

```xml
<PropertyGroup>
  <TargetFramework>net11.0-windows</TargetFramework>
  <UseWindowsForms>true</UseWindowsForms>
  <UseWPF>true</UseWPF>
</PropertyGroup>
<ItemGroup>
  <None Update="Assets\Sounds\*.wav" CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
```

## Как устроен `SoundManager`

`SoundManager` живёт в WinForms-проекте и принадлежит `MainForm`, чтобы музыка не обрывалась при смене экрана. Модель о нём не знает: он подписывается на события `GameSession` (см. [диаграмму классов](class-diagram.md)).

- **Пул плееров.** Для каждого эффекта при запуске создаётся 2–3 `MediaPlayer`, и каждый сразу открывает файл через `Open`. `Play(name)` берёт следующий плеер пула по кругу, ставит `Position = TimeSpan.Zero` и вызывает `Play()`. Так один и тот же писк может звучать дважды подряд, не обрываясь.
- **Петли.** Для музыки, ветра и `defuse_work` по событию `MediaEnded` ставится `Position = TimeSpan.Zero` и снова вызывается `Play()`.
- **Громкость.** Отдельно для эффектов и музыки (`Volume` от 0 до 1). Музыка тише эффектов, примерно 0,4.
- **Тиканье и шаги** считаются в `Update(deltaSeconds)`, который вызывает `GameScreen` каждый кадр: он читает `ProximityMine.TimeLeft` и пройденный сапёром путь. Это только чтение состояния модели, правила остаются в модели.

```csharp
public void Play(string name)
{
    MediaPlayer[] pool = pools[name];
    int index = nextIndex[name];
    nextIndex[name] = (index + 1) % pool.Length; // по кругу: самый старый звук уступает место новому
    MediaPlayer player = pool[index];
    player.Volume = EffectsVolume;
    player.Position = TimeSpan.Zero;
    player.Play();
}

private void OnExploded(object? sender, ExplosionEventArgs e) => Play("explosion");
```

## Подводные камни

- **Путь к файлу.** `MediaPlayer.Open` принимает `Uri`, и он должен быть абсолютным: `new Uri(Path.Combine(AppContext.BaseDirectory, "Assets", "Sounds", name + ".wav"))`. Относительный путь от текущей папки ломается так же, как у спрайтов.
- **Ошибки не бросаются исключением.** Если файла нет или кодек не найден, `MediaPlayer` молчит и вызывает событие `MediaFailed`. На него стоит подписаться и писать в `Debug.WriteLine`, иначе пропажу файла не заметить.
- **Поток.** `MediaPlayer` создаётся и вызывается только из UI-потока, то есть из конструктора формы, обработчиков клавиш и `OnTick`. Обработчики событий модели и так вызываются там, потому что модель двигает `Timer` формы.
- **Задержка первого звука.** `Open` загружает файл не сразу. Все плееры открываются при запуске игры, а не в момент первого `Play`.
- **Освобождение.** У каждого плеера в `MainForm.Dispose` или `FormClosed` вызывается `Close()`, иначе файлы остаются открытыми.
- **Отписка от событий.** При выходе с уровня `SoundManager.Unsubscribe(session)`, иначе старая сессия держится в памяти и звенит из ниоткуда.
- **Wine.** `MediaPlayer` работает через Windows Media Foundation, а в Wine её может не быть, и тогда звука нет совсем. Это не ошибка кода: звук надо проверять на Windows. Игра без звука должна оставаться рабочей.

## Как менять звуки

1. Поправить функцию звука в [`tools/sounds/generate_sounds.py`](../tools/sounds/generate_sounds.py). Каждый звук — отдельная функция, громкость относительно других — в словаре `LEVELS`.
2. Запустить из корня репозитория: `python3 tools/sounds/generate_sounds.py` (нужен `pip install numpy`). Флаг `--only explosion step_soil` пересобирает только названные звуки.
3. Послушать файлы в `src/MineFog.WinForms/Assets/Sounds/`, закоммитить и WAV, и скрипт: `feat(sound): ...` или `fix(sound): ...`.

Звук, записанный вручную, кладётся в ту же папку с именем из таблицы. Если такой звук уже есть в скрипте, его функцию нужно убрать из словаря `SOUNDS`, иначе следующая сборка перезапишет файл.
