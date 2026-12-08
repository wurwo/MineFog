"""Генератор звуков для «Сапёра в тумане».

Все звуки синтезируются с нуля (без сэмплов): мягкие ретро-волны
(треугольник, пульс с фильтром, синус), шум и простая реверберация.
Результат — WAV PCM 16 бит, моно, 44,1 кГц: такой файл понимает
System.Media.SoundPlayer без дополнительных библиотек.

Запуск из корня репозитория:
    python3 tools/sounds/generate_sounds.py [--out ПАПКА] [--preview]

Нужен только NumPy (pip install numpy).

Два звука не синтезируются, а взяты из файлов, которые прислал автор
игры: dog_bark.wav (лай пса) и probe_mine.wav (щуп нашёл мину).
Скрипт их не трогает и не перезаписывает.
"""

import argparse
import os
import wave

import numpy as np

SR = 44100
RNG = np.random.default_rng(20261208)  # фиксированное зерно: файлы одинаковы при каждой сборке

# ---------------------------------------------------------------- основы


def secs(d):
    return int(round(d * SR))


def timeline(d):
    return np.arange(secs(d)) / SR


def note(name):
    """'A4' -> частота в Гц. Поддерживает диезы: 'C#5'."""
    names = {"C": -9, "D": -7, "E": -5, "F": -4, "G": -2, "A": 0, "B": 2}
    base = names[name[0]]
    rest = name[1:]
    if rest.startswith("#"):
        base += 1
        rest = rest[1:]
    elif rest.startswith("b"):
        base -= 1
        rest = rest[1:]
    octave = int(rest)
    return 440.0 * 2 ** ((base + (octave - 4) * 12) / 12)


def phase_of(freq, n):
    """Фаза (в оборотах) для постоянной частоты или массива частот."""
    if np.isscalar(freq):
        return (np.arange(n) * freq / SR) % 1.0
    return np.cumsum(freq / SR) % 1.0


def _poly_blep(ph, dt):
    out = np.zeros_like(ph)
    a = ph < dt
    x = ph[a] / dt[a] if not np.isscalar(dt) else ph[a] / dt
    out[a] = x + x - x * x - 1.0
    b = ph > 1.0 - dt
    x = (ph[b] - 1.0) / (dt[b] if not np.isscalar(dt) else dt)
    out[b] = x * x + x + x + 1.0
    return out


def sine(freq, n):
    return np.sin(2 * np.pi * phase_of(freq, n))


def triangle(freq, n):
    ph = phase_of(freq, n)
    return 4 * np.abs(ph - 0.5) - 1


def pulse(freq, n, duty=0.5):
    """Пульс без алиасинга (polyBLEP) — «чиптюн», но без визга."""
    ph = phase_of(freq, n)
    dt = (freq / SR) if np.isscalar(freq) else freq / SR
    sq = np.where(ph < duty, 1.0, -1.0)
    sq += _poly_blep(ph, dt)
    sq -= _poly_blep((ph - duty) % 1.0, dt)
    return sq


def noise(n):
    return RNG.uniform(-1, 1, n)


def lowpass(x, cutoff):
    """Однополюсный ФНЧ; cutoff — число или массив (Гц)."""
    c = np.broadcast_to(np.asarray(cutoff, dtype=float), x.shape)
    a = 1 - np.exp(-2 * np.pi * c / SR)
    y = np.empty_like(x)
    acc = 0.0
    for i in range(len(x)):
        acc += a[i] * (x[i] - acc)
        y[i] = acc
    return y


def lowpass2(x, cutoff):
    return lowpass(lowpass(x, cutoff), cutoff)


def highpass(x, cutoff):
    return x - lowpass(x, cutoff)


def bandpass(x, lo, hi):
    return lowpass(highpass(x, lo), hi)


def env_exp(n, decay, attack=0.002):
    """Быстрая атака и экспоненциальный спад (decay — время до -60 дБ)."""
    t = np.arange(n) / SR
    e = np.exp(-6.9 * t / decay)
    na = max(1, secs(attack))
    e[:na] *= np.linspace(0, 1, na)
    return e


def env_adsr(n, a=0.005, d=0.05, s=0.7, r=0.08):
    e = np.full(n, s)
    na, nd, nr = secs(a), secs(d), secs(r)
    na = min(na, n)
    e[:na] = np.linspace(0, 1, na)
    nd = min(nd, n - na)
    e[na:na + nd] = np.linspace(1, s, nd)
    nr = min(nr, n)
    e[n - nr:] *= np.linspace(1, 0, nr)
    return e


def comb(x, delay_s, gain):
    d = secs(delay_s)
    y = x.copy()
    for start in range(d, len(y), d):
        end = min(start + d, len(y))
        y[start:end] += gain * y[start - d:end - d]
    return y


def reverb(x, mix=0.18, size=1.0, tail=0.6):
    """Маленькая «комната»: параллельные гребенчатые фильтры + ФНЧ."""
    x = np.concatenate([x, np.zeros(secs(tail))])
    wet = np.zeros_like(x)
    for dl, g in ((0.0297, 0.62), (0.0371, 0.58), (0.0411, 0.55), (0.0437, 0.52)):
        wet += comb(x, dl * size, g)
    wet = lowpass(wet / 4, 3500)
    return x * (1 - mix) + wet * mix


def place(buf, sig, at):
    i = secs(at)
    end = min(len(buf), i + len(sig))
    buf[i:end] += sig[:end - i]


def trim_tail(x, floor_db=-60.0):
    """Срезает тишину в конце (хвост реверба ниже floor_db)."""
    limit = np.max(np.abs(x)) * 10 ** (floor_db / 20)
    loud = np.nonzero(np.abs(x) > limit)[0]
    return x[:loud[-1] + secs(0.01)] if len(loud) else x


def finish(x, peak_db=-3.0, fade=0.004):
    x = np.asarray(x, dtype=float)
    x = x - np.mean(x)
    if fade:
        x = trim_tail(x)
    nf = min(secs(fade), len(x) // 2)
    if nf:
        x[:nf] *= np.linspace(0, 1, nf)
        x[-nf:] *= np.linspace(1, 0, nf)
    peak = np.max(np.abs(x)) or 1.0
    return x / peak * 10 ** (peak_db / 20)


def soft_clip(x, drive=1.5):
    return np.tanh(x * drive) / np.tanh(drive)


# ---------------------------------------------------------------- инструменты


def blip(freq, dur, wave_fn=triangle, decay=None, cutoff=None):
    n = secs(dur)
    s = wave_fn(freq, n)
    if cutoff:
        s = lowpass(s, cutoff)
    return s * env_exp(n, decay or dur)


def soft_pulse(freq, dur, duty=0.25, cutoff=2600, decay=None):
    n = secs(dur)
    s = lowpass(pulse(freq, n, duty), cutoff)
    return s * (env_exp(n, decay) if decay else env_adsr(n, 0.004, 0.06, 0.6, min(0.05, dur / 3)))


def bell(freq, dur, bright=1.0):
    """Мягкий «колокольчик»: синус + слабые негармонические обертоны."""
    n = secs(dur)
    s = sine(freq, n) * env_exp(n, dur)
    s += 0.35 * bright * sine(freq * 2.0, n) * env_exp(n, dur * 0.5)
    s += 0.18 * bright * sine(freq * 3.01, n) * env_exp(n, dur * 0.25)
    return s


def thump(dur=0.07, cutoff=700, pitch=110):
    n = secs(dur)
    body = sine(pitch * np.exp(-np.arange(n) / SR * 25), n) * env_exp(n, dur * 0.8)
    grit = lowpass(noise(n), cutoff) * env_exp(n, dur * 0.5)
    return body * 0.7 + grit * 1.4


# ---------------------------------------------------------------- звуки игры

PENTA = ["A4", "C5", "D5", "E5", "G5", "A5", "C6", "D6"]  # показания 1..8


def detector(reading):
    """Писк миноискателя: чем больше мин рядом, тем выше нота.
    0 — мягкое низкое «буп» (чисто), 5+ — двойной писк."""
    if reading == 0:
        n = secs(0.16)
        f = note("E4") * np.linspace(1.0, 0.92, n)
        s = sine(f, n) * 0.8 + triangle(f, n) * 0.2
        return reverb(s * env_exp(n, 0.16, 0.006), 0.12, tail=0.2)
    f = note(PENTA[reading - 1])
    one = soft_pulse(f, 0.09, duty=0.5, cutoff=1800 + 300 * reading, decay=0.11) * 0.55
    one += blip(f, 0.09, sine, 0.12) * 0.6
    out = np.zeros(secs(0.32))
    place(out, one, 0)
    if reading >= 5:
        place(out, one * 0.8, 0.12)
    return reverb(out, 0.14, tail=0.2)


def step_soil():
    n = secs(0.09)
    s = lowpass2(noise(n), 900) * env_exp(n, 0.07, 0.004) * 1.6
    place(s, thump(0.08, 500, 90) * 0.5, 0)
    return s


def step_stone():
    n = secs(0.07)
    s = bandpass(noise(n), 700, 3000) * env_exp(n, 0.04, 0.001)
    s += sine(420, n) * env_exp(n, 0.03) * 0.25
    return s


def probe_start():
    """Щуп входит в землю: шорох + короткий металлический «дзынь»."""
    out = np.zeros(secs(0.5))
    n = secs(0.25)
    scrape = bandpass(noise(n), 600, 2600) * env_adsr(n, 0.03, 0.08, 0.5, 0.1) * 0.7
    place(out, scrape, 0)
    place(out, bell(1180, 0.25, 0.6) * 0.35, 0.18)
    return reverb(out, 0.15)


def probe_safe():
    out = np.zeros(secs(0.45))
    place(out, blip(note("E5"), 0.16, triangle, 0.2), 0)
    place(out, blip(note("A5"), 0.26, triangle, 0.3), 0.1)
    return reverb(out, 0.2)



def flag_place():
    out = np.zeros(secs(0.35))
    n = secs(0.16)
    cutoff = np.linspace(600, 3000, n)
    swish = lowpass(highpass(noise(n), 300), cutoff) * env_adsr(n, 0.05, 0.05, 0.6, 0.06) * 0.9
    place(out, swish, 0)
    place(out, thump(0.06, 1400, 220) * 0.6, 0.13)
    place(out, blip(note("G5"), 0.12, triangle, 0.12) * 0.25, 0.15)
    return reverb(out, 0.12)


def flag_remove():
    out = np.zeros(secs(0.3))
    n = secs(0.14)
    cutoff = np.linspace(3000, 600, n)
    swish = lowpass(highpass(noise(n), 300), cutoff) * env_adsr(n, 0.02, 0.05, 0.6, 0.06) * 0.9
    place(out, swish, 0.02)
    place(out, blip(note("D5"), 0.1, triangle, 0.1) * 0.22, 0.0)
    return reverb(out, 0.12)


def defuse_work():
    """Петля на время удержания E: щелчки отвёртки и тихий скрежет. 1 с, бесшовно."""
    out = np.zeros(secs(1.0))
    hits = [0.0, 0.13, 0.25, 0.5, 0.63, 0.75]
    for i, t in enumerate(hits):
        n = secs(0.03)
        click = bandpass(noise(n), 1200, 4000) * env_exp(n, 0.02, 0.0005)
        click += sine(2400 + 300 * (i % 3), n) * env_exp(n, 0.015) * 0.3
        place(out, click * (0.8 if i % 3 else 1.0), t)
    n = len(out)
    scrape = bandpass(noise(n), 400, 1500) * (0.5 + 0.5 * np.sin(2 * np.pi * 2 * np.arange(n) / SR)) * 0.12
    return out + scrape


def defuse_done():
    out = np.zeros(secs(1.1))
    place(out, thump(0.06, 2000, 300) * 0.5, 0)  # щёлк — крышка снята
    for i, nm in enumerate(["C5", "E5", "G5", "C6"]):
        place(out, blip(note(nm), 0.3, triangle, 0.35) * 0.55, 0.07 + i * 0.07)
    place(out, bell(note("C6"), 0.7) * 0.3, 0.28)
    return reverb(out, 0.22)


def wire_cut():
    """Перерезанная растяжка: щелчок кусачек и «дзынь» ослабшей проволоки."""
    out = np.zeros(secs(0.7))
    n = secs(0.025)
    snip = highpass(noise(n), 2500) * env_exp(n, 0.02, 0.0005)
    place(out, snip, 0)
    n = secs(0.5)
    vib = 1 + 0.01 * np.sin(2 * np.pi * 9 * np.arange(n) / SR)
    f = 860 * np.linspace(1.0, 0.97, n) * vib
    twang = (sine(f, n) + 0.3 * sine(f * 2.7, n)) * env_exp(n, 0.45)
    place(out, twang * 0.45, 0.01)
    return reverb(out, 0.15)


def proximity_arm():
    out = np.zeros(secs(0.45))
    place(out, soft_pulse(note("E5"), 0.07, 0.25, 2200) * 0.7, 0)
    place(out, soft_pulse(note("B5"), 0.1, 0.25, 2400) * 0.7, 0.09)
    return reverb(out, 0.12)


def proximity_tick():
    """Один тик таймера; код проигрывает его всё чаще за 3 секунды."""
    out = np.zeros(secs(0.12))
    n = secs(0.04)
    t = soft_pulse(1500, 0.04, 0.5, 4000, decay=0.03) * 0.6
    t += bandpass(noise(n), 2000, 7000) * env_exp(n, 0.01, 0.0005) * 0.6
    place(out, t, 0)
    return out


def explosion():
    """Глухой взрыв «из-за тумана»: мощный низ, без режущих верхов."""
    d = 1.8
    n = secs(d)
    tt = np.arange(n) / SR
    sub = sine(70 * np.exp(-tt * 3.0) + 28, n) * env_exp(n, 0.9, 0.003)
    cutoff = 3500 * np.exp(-tt * 4.0) + 150
    roar = lowpass2(noise(n), cutoff) * env_exp(n, 1.5, 0.004) * 3.0
    crack = lowpass(noise(secs(0.03)), 5000) * env_exp(secs(0.03), 0.03, 0.0005)
    s = sub * 1.1 + roar
    place(s, crack * 0.8, 0)
    # падающие комья земли
    for _ in range(14):
        at = RNG.uniform(0.25, 1.2)
        m = secs(0.03)
        clod = lowpass(noise(m), RNG.uniform(600, 1500)) * env_exp(m, 0.03)
        place(s, clod * RNG.uniform(0.15, 0.35) * np.exp(-at * 1.5), at)
    return reverb(soft_clip(s, 1.8), 0.2, size=1.6, tail=0.6)


def armor_lost():
    """Удар по бронепластине: короткий металлический лязг."""
    n = secs(0.6)
    s = np.zeros(n)
    for f, a, d in ((523, 1.0, 0.5), (1347, 0.5, 0.25), (2213, 0.3, 0.15), (3170, 0.15, 0.08)):
        s += a * sine(f, n) * env_exp(n, d, 0.001)
    place(s, thump(0.05, 1500, 180), 0)
    return reverb(s, 0.18)


def level_won():
    out = np.zeros(secs(2.4))
    beat = 0.14
    melody = [("C5", 0, 1), ("E5", 1, 1), ("G5", 2, 1), ("C6", 3, 2), ("A5", 5, 1), ("B5", 6, 1), ("C6", 7, 6)]
    for nm, b, l in melody:
        place(out, soft_pulse(note(nm), beat * l + 0.05, 0.25, 2600) * 0.45, b * beat)
        place(out, blip(note(nm), beat * l + 0.1, triangle, beat * l + 0.2) * 0.35, b * beat)
    for nm, b, l in (("C3", 0, 3), ("G3", 3, 2), ("F3", 5, 2), ("C3", 7, 6)):
        place(out, blip(note(nm), beat * l, triangle, beat * l + 0.1) * 0.6, b * beat)
    place(out, bell(note("G6"), 0.9, 0.5) * 0.2, 7 * beat)
    return reverb(out, 0.25, tail=0.8)


def level_lost():
    out = np.zeros(secs(2.0))
    beat = 0.2
    for nm, b, l in (("E5", 0, 1), ("D5", 1, 1), ("C5", 2, 1), ("A4", 3, 4)):
        place(out, blip(note(nm), beat * l + 0.1, triangle, beat * l + 0.25) * 0.6, b * beat)
    for nm, b, l in (("A2", 0, 3), ("F2", 3, 4)):
        place(out, blip(note(nm), beat * l, triangle, beat * l + 0.2) * 0.6, b * beat)
    return reverb(out, 0.25, tail=0.8)


def star(index):
    """Звезда на экране итога; каждая следующая — выше."""
    base = note(["E6", "G6", "C7"][index - 1])
    out = np.zeros(secs(0.8))
    place(out, bell(base, 0.7, 0.8) * 0.6, 0)
    place(out, bell(base * 1.5, 0.4, 0.5) * 0.25, 0.05)
    return reverb(out, 0.3)


def ui_move():
    return blip(note("A5"), 0.05, triangle, 0.06) * 0.6 + blip(note("A5"), 0.05, sine, 0.05) * 0.4


def ui_select():
    out = np.zeros(secs(0.3))
    place(out, soft_pulse(note("E5"), 0.07, 0.25, 2400, 0.08) * 0.6, 0)
    place(out, soft_pulse(note("A5"), 0.12, 0.25, 2600, 0.15) * 0.6, 0.06)
    return reverb(out, 0.15)


def ui_back():
    out = np.zeros(secs(0.3))
    place(out, soft_pulse(note("A5"), 0.07, 0.25, 2200, 0.08) * 0.6, 0)
    place(out, soft_pulse(note("E5"), 0.12, 0.25, 2000, 0.15) * 0.6, 0.06)
    return reverb(out, 0.15)


def pause():
    out = np.zeros(secs(0.45))
    place(out, blip(note("C5"), 0.15, triangle, 0.2) * 0.5, 0)
    place(out, blip(note("G4"), 0.25, triangle, 0.3) * 0.5, 0.1)
    return reverb(out, 0.25)


def paper():
    """Записка между уровнями: шелест бумаги."""
    n = secs(0.45)
    tt = np.arange(n) / SR
    am = np.clip(np.sin(2 * np.pi * 7 * tt) * 0.5 + 0.5 + noise(n) * 0.0, 0, 1) ** 2
    s = bandpass(noise(n), 900, 4500) * am * env_adsr(n, 0.05, 0.1, 0.7, 0.15)
    return s



# ---------------------------------------------------------------- музыка и фон


def render_loop(length, draw, tail=1.2, mix=0.22):
    """Рисует петлю длиной length, хвост реверба переносит в начало — шва нет."""
    buf = np.zeros(secs(length + tail))
    draw(buf)
    buf = reverb(buf, mix, tail=0.0)
    loop = buf[:secs(length)].copy()
    rest = buf[secs(length):]
    loop[:len(rest)] += rest
    return loop


def music_menu():
    """Меню: спокойная тёплая тема, Am – F – C – G, 84 уд/мин, 8 тактов."""
    bpm = 84
    beat = 60 / bpm
    chords = [("A2", ["A3", "C4", "E4"]), ("F2", ["F3", "A3", "C4"]),
              ("C3", ["C4", "E4", "G4"]), ("G2", ["G3", "B3", "D4"])] * 2
    melody = [  # (нота, доля от начала, длина в долях)
        ("E5", 0, 1.5), ("D5", 1.5, 0.5), ("C5", 2, 1), ("A4", 3, 1),
        ("C5", 4, 1.5), ("D5", 5.5, 0.5), ("E5", 6, 2),
        ("G5", 8, 1.5), ("E5", 9.5, 0.5), ("D5", 10, 1), ("C5", 11, 1),
        ("D5", 12, 3), ("B4", 15, 1),
        ("E5", 16, 1.5), ("D5", 17.5, 0.5), ("C5", 18, 1), ("A4", 19, 1),
        ("C5", 20, 1.5), ("E5", 21.5, 0.5), ("A5", 22, 2),
        ("G5", 24, 1), ("E5", 25, 1), ("D5", 26, 1), ("E5", 27, 1),
        ("D5", 28, 2), ("B4", 30, 2),
    ]

    def draw(buf):
        for bar, (bass, tri) in enumerate(chords):
            t0 = bar * 4 * beat
            for q in range(4):
                place(buf, blip(note(bass) * (2 if q == 2 else 1), beat * 0.9, triangle, beat) * 0.5, t0 + q * beat)
            for e in range(8):  # мягкое арпеджио восьмыми
                nm = tri[[0, 1, 2, 1][e % 4]]
                place(buf, soft_pulse(note(nm), beat * 0.45, 0.25, 1500, 0.35) * 0.16, t0 + e * beat / 2)
        for nm, b, l in melody:
            n = secs(l * beat)
            tt = np.arange(n) / SR
            f = note(nm) * (1 + 0.006 * np.sin(2 * np.pi * 5 * tt) * np.clip(tt / 0.25, 0, 1))
            s = triangle(f, n) * 0.8 + lowpass(pulse(f, n, 0.5), 1800) * 0.15
            place(buf, s * env_adsr(n, 0.01, 0.1, 0.7, 0.08) * 0.42, b * beat)

    return render_loop(32 * beat, draw)


def music_final():
    """Финал: ожившая деревня, F – C – Dm – Bb, 100 уд/мин, светлый мажор."""
    bpm = 100
    beat = 60 / bpm
    chords = [("F2", ["F4", "A4", "C5"]), ("C3", ["E4", "G4", "C5"]),
              ("D3", ["D4", "F4", "A4"]), ("A#2", ["D4", "F4", "A#4"])] * 2
    melody = [
        ("A5", 0, 1), ("G5", 1, 0.5), ("F5", 1.5, 0.5), ("G5", 2, 1), ("C6", 3, 1),
        ("G5", 4, 2), ("E5", 6, 1), ("G5", 7, 1),
        ("F5", 8, 1), ("A5", 9, 1), ("D6", 10, 1.5), ("C6", 11.5, 0.5),
        ("A#5", 12, 2), ("A5", 14, 1), ("G5", 15, 1),
        ("A5", 16, 1), ("G5", 17, 0.5), ("F5", 17.5, 0.5), ("G5", 18, 1), ("C6", 19, 1),
        ("E6", 20, 2), ("D6", 22, 1), ("C6", 23, 1),
        ("D6", 24, 1.5), ("C6", 25.5, 0.5), ("A5", 26, 2),
        ("A#5", 28, 1), ("A5", 29, 1), ("G5", 30, 2),
    ]

    def draw(buf):
        for bar, (bass, tri) in enumerate(chords):
            t0 = bar * 4 * beat
            for q, mul in enumerate((1, 2, 1.5, 2)):
                place(buf, blip(note(bass) * mul, beat * 0.8, triangle, beat) * 0.5, t0 + q * beat)
            for q in (1, 3):  # аккорд на слабые доли — «гитара»
                for k, nm in enumerate(tri):
                    place(buf, soft_pulse(note(nm), beat * 0.5, 0.25, 2000, 0.4) * 0.12, t0 + q * beat + k * 0.012)
            place(buf, lowpass(noise(secs(0.04)), 4000) * env_exp(secs(0.04), 0.03) * 0.06, t0)  # лёгкий «шейкер»
        for nm, b, l in melody:
            place(buf, bell(note(nm), l * beat + 0.3, 0.6) * 0.32, b * beat)
            n = secs(l * beat)
            place(buf, triangle(note(nm), n) * env_adsr(n, 0.01, 0.1, 0.5, 0.06) * 0.18, b * beat)

    return render_loop(32 * beat, draw)


def ambient_field():
    """Фон поля: ветер в тумане, бесшовная петля 12 с."""
    length = 12.0
    n = secs(length)
    tt = np.arange(n) / SR
    gust = 0.55 + 0.25 * np.sin(2 * np.pi * tt / length) + 0.2 * np.sin(2 * np.pi * 3 * tt / length + 1.0)
    wind = lowpass2(noise(n), 250 + 350 * gust) * gust
    whistle = bandpass(noise(n), 700, 900) * (0.5 + 0.5 * np.sin(2 * np.pi * 2 * tt / length)) * 0.15
    s = wind * 2.5 + whistle
    # склейка концов: перекрёстное затухание по 0,5 с
    x = secs(0.5)
    head = s[:x].copy()
    s[-x:] = s[-x:] * np.linspace(1, 0, x) + head * np.linspace(0, 1, x)
    return s[x:]


SOUNDS = {
    **{f"detector_{i}": (lambda i=i: detector(i)) for i in range(9)},
    "step_soil": step_soil,
    "step_stone": step_stone,
    "probe_start": probe_start,
    "probe_safe": probe_safe,
    "flag_place": flag_place,
    "flag_remove": flag_remove,
    "defuse_work": defuse_work,
    "defuse_done": defuse_done,
    "wire_cut": wire_cut,
    "proximity_arm": proximity_arm,
    "proximity_tick": proximity_tick,
    "explosion": explosion,
    "armor_lost": armor_lost,
    "level_won": level_won,
    "level_lost": level_lost,
    **{f"star_{i}": (lambda i=i: star(i)) for i in (1, 2, 3)},
    "ui_move": ui_move,
    "ui_select": ui_select,
    "ui_back": ui_back,
    "pause": pause,
    "paper": paper,
}

LOOPS = {
    "music_menu": music_menu,
    "music_final": music_final,
    "ambient_field": ambient_field,
}

# громкость относительно друг друга: интерфейс и шаги тише, взрыв громче
LEVELS = {
    "step_soil": -14, "step_stone": -15, "ui_move": -12, "defuse_work": -10,
    "proximity_tick": -8, "proximity_arm": -7, "paper": -9, "explosion": -1, "music_menu": -8,
    "music_final": -8, "ambient_field": -12,
}


def write_wav(path, x):
    pcm = (np.clip(x, -1, 1) * 32767).astype("<i2")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default="src/MineFog.WinForms/Assets/Sounds")
    ap.add_argument("--only", nargs="*", help="собрать только эти звуки")
    args = ap.parse_args()
    os.makedirs(args.out, exist_ok=True)
    for name, fn in {**SOUNDS, **LOOPS}.items():
        if args.only and name not in args.only:
            continue
        is_loop = name in LOOPS
        x = fn()
        x = finish(x, LEVELS.get(name, -4), fade=0.0 if is_loop else 0.004)
        write_wav(os.path.join(args.out, name + ".wav"), x)
        print(f"{name}.wav  {len(x) / SR:5.2f} c")


if __name__ == "__main__":
    main()
