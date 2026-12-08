"""Генератор спрайтов «Сапёра в тумане».

Вся графика рисуется этим скриптом: пиксели задаются ASCII-картинками и простыми
фигурами на холсте 16×16, затем увеличиваются в 2 раза без сглаживания до 32×32.
Так все спрайты получаются в одной палитре и в одном масштабе пикселя, а графика
целиком своя (без чужих лицензий).

Запуск из корня репозитория:
    python3 tools/sprites/generate_sprites.py

Нужен Pillow (pip install pillow). Результат кладётся в
src/MineFog.WinForms/Assets/Sprites/, превью — в docs/art/.
"""

from __future__ import annotations

import math
import random
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "src" / "MineFog.WinForms" / "Assets" / "Sprites"
PREVIEW = ROOT / "docs" / "art"

SCALE = 2          # 1 логический пиксель = 2×2 экранных
LOGICAL = 16       # логический размер клетки
TILE = LOGICAL * SCALE  # 32 px, как в спецификации

# ---------------------------------------------------------------- палитра ----
# 39 цветов, сгруппированных по материалам. Те же названия — в docs/art-guide.md.
PALETTE: dict[str, str] = {
    "outline":      "#1b1a24",
    "fog_deep":     "#141c30",
    "fog":          "#1d2b4a",
    "fog_light":    "#2c3e66",
    "ground_dark":  "#4f473d",
    "ground":       "#6b6152",
    "ground_light": "#827764",
    "loose_dark":   "#5a3f2a",
    "loose":        "#7a5638",
    "loose_light":  "#9a7350",
    "stone_dark":   "#5f646b",
    "stone":        "#8a8f96",
    "stone_light":  "#b4b8bd",
    "asphalt_dark": "#2e3035",
    "asphalt":      "#3d3f45",
    "asphalt_light": "#55585f",
    "wood_dark":    "#5e3b22",
    "wood":         "#8b5a33",
    "wood_light":   "#aa7444",
    "grass_dark":   "#3a7530",
    "grass":        "#4f9a3c",
    "grass_light":  "#74c04f",
    "olive_dark":   "#46512b",
    "olive":        "#5d6b3a",
    "olive_light":  "#7a8a4a",
    "blue_dark":    "#2f4a6b",
    "blue":         "#3a6ea5",
    "blue_light":   "#5f95cf",
    "visor":        "#a8d0ee",
    "skin":         "#e0a77a",
    "skin_dark":    "#b97f58",
    "red":          "#d23c32",
    "red_dark":     "#8e2723",
    "orange":       "#f08a3c",
    "yellow":       "#f2c745",
    "cream":        "#ece6d3",
    "white":        "#fbf8ef",
    "fur":          "#9a6a3c",
    "fur_light":    "#c08f58",
}


def rgba(name: str, alpha: int = 255) -> tuple[int, int, int, int]:
    h = PALETTE[name].lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), alpha)


# Символы ASCII-картинок → цвета палитры. '.' — прозрачный пиксель.
KEY = {
    "k": "outline",
    "H": "blue", "h": "blue_light", "V": "visor", "W": "white",
    "S": "skin", "s": "skin_dark",
    "A": "blue_dark", "a": "blue",
    "Y": "yellow",
    "U": "olive", "u": "olive_light", "O": "olive_dark",
    "B": "wood_dark",
    "D": "stone_light", "d": "stone_dark", "g": "stone",
    "R": "red", "r": "red_dark",
    "T": "fur", "t": "fur_light",
    "C": "cream", "o": "orange",
    "G": "grass", "L": "grass_light", "N": "grass_dark",
    "w": "wood", "x": "wood_light",
    "m": "ground_dark", "n": "ground",
}


def from_ascii(rows: list[str], key: dict[str, str] | None = None,
               size: int = LOGICAL) -> Image.Image:
    key = {**KEY, **(key or {})}
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    if len(rows) > size:
        raise ValueError(f"слишком много строк: {len(rows)}")
    top = size - len(rows)  # картинки короче 16 строк прижимаются к низу
    for y, row in enumerate(rows):
        if len(row) > size:
            raise ValueError(f"строка {y} длиннее {size}: {row!r} ({len(row)})")
        for x, ch in enumerate(row):
            if ch != ".":
                img.putpixel((x, top + y), rgba(key[ch]))
    return img


def up(img: Image.Image, factor: int = SCALE) -> Image.Image:
    return img.resize((img.width * factor, img.height * factor), Image.NEAREST)


def mirror(img: Image.Image) -> Image.Image:
    return img.transpose(Image.FLIP_LEFT_RIGHT)


def blank(size: int = LOGICAL) -> Image.Image:
    return Image.new("RGBA", (size, size), (0, 0, 0, 0))


SAVED: dict[str, Image.Image] = {}


def save(name: str, img16: Image.Image, scale: int = SCALE) -> Image.Image:
    """Сохраняет спрайт: name вида 'tiles/stone' → Sprites/tiles/stone.png."""
    big = up(img16, scale)
    path = OUT / f"{name}.png"
    path.parent.mkdir(parents=True, exist_ok=True)
    big.save(path)
    SAVED[name] = big
    return big


# --------------------------------------------------------------- рельеф ----

def speckle(img: Image.Image, rnd: random.Random, colors: list[str], count: int) -> None:
    for _ in range(count):
        x, y = rnd.randrange(LOGICAL), rnd.randrange(LOGICAL)
        img.putpixel((x, y), rgba(rnd.choice(colors)))


def tile_ground(seed: int) -> Image.Image:
    rnd = random.Random(100 + seed)
    img = Image.new("RGBA", (LOGICAL, LOGICAL), rgba("ground"))
    speckle(img, rnd, ["ground_dark", "ground_light"], 26)
    # пара мелких камешков
    for _ in range(2):
        x, y = rnd.randrange(1, 14), rnd.randrange(1, 14)
        img.putpixel((x, y), rgba("stone"))
        img.putpixel((x + 1, y), rgba("stone_dark"))
    return img


def tile_grass(seed: int) -> Image.Image:
    rnd = random.Random(200 + seed)
    img = Image.new("RGBA", (LOGICAL, LOGICAL), rgba("grass"))
    speckle(img, rnd, ["grass_dark"], 14)
    for _ in range(7):  # пучки травы: светлая «галочка»
        x, y = rnd.randrange(1, 15), rnd.randrange(1, 15)
        img.putpixel((x, y), rgba("grass_light"))
        img.putpixel((x - 1, y + 1), rgba("grass_light"))
        img.putpixel((x + 1, y + 1), rgba("grass_dark"))
    if seed == 2:  # вариант с цветами
        for x, y in [(4, 4), (11, 9), (6, 12)]:
            img.putpixel((x, y), rgba("yellow"))
            img.putpixel((x + 1, y), rgba("white"))
    return img


def tile_loose() -> Image.Image:
    """Рыхлая земля: свежий бугорок — подсказка, что под ним мина."""
    rnd = random.Random(300)
    img = tile_ground(0)
    d = ImageDraw.Draw(img)
    d.ellipse((2, 3, 13, 12), fill=rgba("loose_dark"))
    d.ellipse((3, 3, 12, 10), fill=rgba("loose"))
    for _ in range(14):
        x, y = rnd.randrange(4, 12), rnd.randrange(4, 10)
        img.putpixel((x, y), rgba(rnd.choice(["loose_light", "loose_dark"])))
    for x, y in [(1, 6), (14, 9), (7, 13), (13, 4)]:  # разбросанные комья
        img.putpixel((x, y), rgba("loose_light"))
    return img


def tile_stone() -> Image.Image:
    """Каменная площадка: плиты, на них мину не закопать."""
    img = Image.new("RGBA", (LOGICAL, LOGICAL), rgba("stone_dark"))
    d = ImageDraw.Draw(img)
    slabs = [(0, 0, 6, 5), (8, 0, 15, 6), (0, 7, 8, 15), (10, 8, 15, 15)]
    for x0, y0, x1, y1 in slabs:
        d.rectangle((x0, y0, x1 - 1, y1 - 1), fill=rgba("stone"))
        d.line((x0, y0, x1 - 1, y0), fill=rgba("stone_light"))
        d.line((x0, y0, x0, y1 - 1), fill=rgba("stone_light"))
    img.putpixel((3, 10), rgba("stone_dark"))
    img.putpixel((12, 3), rgba("stone_dark"))
    return img


def tile_asphalt() -> Image.Image:
    rnd = random.Random(400)
    img = Image.new("RGBA", (LOGICAL, LOGICAL), rgba("asphalt"))
    speckle(img, rnd, ["asphalt_dark", "asphalt_light"], 30)
    crack = [(3, 2), (4, 3), (4, 4), (5, 5), (5, 6), (6, 7), (8, 7), (9, 8), (9, 9), (10, 10)]
    for x, y in crack:
        img.putpixel((x, y), rgba("asphalt_dark"))
    return img


def tile_boardwalk() -> Image.Image:
    img = Image.new("RGBA", (LOGICAL, LOGICAL), rgba("wood_dark"))
    d = ImageDraw.Draw(img)
    for i, y in enumerate((0, 4, 8, 12)):
        d.rectangle((0, y, 15, y + 2), fill=rgba("wood"))
        d.line((0, y, 15, y), fill=rgba("wood_light"))
        for nx in (2, 13):
            img.putpixel((nx, y + 1), rgba("outline"))
        seam = 6 if i % 2 == 0 else 10
        d.line((seam, y, seam, y + 2), fill=rgba("wood_dark"))
    return img


def tile_crater() -> Image.Image:
    img = tile_ground(1)
    d = ImageDraw.Draw(img)
    d.ellipse((1, 2, 14, 14), fill=rgba("ground_dark"))
    d.ellipse((3, 4, 12, 12), fill=rgba("outline"))
    d.ellipse((5, 5, 10, 9), fill=rgba("asphalt_dark"))
    for x, y in [(0, 5), (15, 9), (7, 0), (2, 15), (13, 1)]:
        img.putpixel((x, y), rgba("ground_dark"))
    return img


def tile_exit() -> Image.Image:
    """Выход: утоптанная тропа и белые колышки безопасного прохода."""
    img = tile_grass(1)
    d = ImageDraw.Draw(img)
    d.rectangle((5, 0, 10, 15), fill=rgba("ground_light"))
    speckle_rnd = random.Random(500)
    for _ in range(8):
        img.putpixel((speckle_rnd.randrange(5, 11), speckle_rnd.randrange(16)), rgba("ground"))
    for x in (2, 13):
        d.rectangle((x, 3, x, 12), fill=rgba("wood"))
        d.rectangle((x, 3, x, 5), fill=rgba("white"))
        img.putpixel((x, 13), rgba("outline"))
    return img


# -------------------------------------------------------------- объекты ----

def obj_landmine() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    d.ellipse((2, 4, 13, 13), fill=rgba("outline"))
    d.ellipse((3, 4, 12, 12), fill=rgba("olive"))
    d.ellipse((5, 6, 10, 10), fill=rgba("olive_dark"))
    d.rectangle((7, 7, 8, 8), fill=rgba("stone_light"))
    d.arc((3, 4, 12, 12), 200, 280, fill=rgba("olive_light"))
    return img


def obj_landmine_defused() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    d.ellipse((2, 4, 13, 13), fill=rgba("outline"))
    d.ellipse((3, 4, 12, 12), fill=rgba("stone_dark"))
    d.ellipse((5, 6, 10, 10), fill=rgba("outline"))
    # снятый взрыватель лежит рядом
    d.rectangle((12, 1, 14, 3), fill=rgba("stone_light"))
    img.putpixel((13, 2), rgba("outline"))
    # зелёная галочка: обезврежено
    for x, y in [(5, 8), (6, 9), (7, 10), (8, 9), (9, 8), (10, 7)]:
        img.putpixel((x, y), rgba("grass_light"))
    return img


def obj_proximity(lit: bool) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    d.rectangle((3, 5, 12, 13), fill=rgba("outline"))
    d.rectangle((4, 5, 11, 12), fill=rgba("stone_dark"))
    d.line((4, 5, 11, 5), fill=rgba("stone"))
    d.line((7, 1, 7, 5), fill=rgba("outline"))  # антенна датчика
    d.rectangle((6, 8, 9, 10), fill=rgba("outline"))
    lamp = "red" if lit else "red_dark"
    d.rectangle((7, 9, 8, 9), fill=rgba(lamp))
    if lit:
        for x, y in [(6, 7), (9, 7), (5, 9), (10, 9), (6, 11), (9, 11)]:
            img.putpixel((x, y), rgba("orange"))
        img.putpixel((7, 0), rgba("red"))
    return img


def obj_tripwire(horizontal: bool) -> Image.Image:
    img = blank()
    for i in range(LOGICAL):
        sag = 1 if 4 <= i <= 11 else 0  # проволока чуть провисает
        p = (i, 7 + sag) if horizontal else (8 - sag, i)
        img.putpixel(p, rgba("stone_light"))
        if i % 5 == 2:  # блики на проволоке
            img.putpixel(p, rgba("white"))
    return img


def obj_tripwire_post() -> Image.Image:
    rows = [
        "................",
        "................",
        "................",
        "......kkk.......",
        "......kgDDDDDDDD",
        "......kgk.......",
        "......kgk.......",
        "......kgk.......",
        "......kgk.......",
        "......kdk.......",
        ".....kkdkk......",
        "....kmmmmmk.....",
        ".....kkkkk......",
    ]
    return from_ascii(rows)


def obj_flag() -> Image.Image:
    rows = [
        "................",
        ".....kk.........",
        ".....kWkkkk.....",
        ".....kWRRRRkk...",
        ".....kWRRRRRRkk.",
        ".....kWRrRRRRRRk",
        ".....kWRrrRRRkk.",
        ".....kWRRRkkk...",
        ".....kWkkk......",
        ".....kWk........",
        ".....kWk........",
        ".....kWk........",
        "....kkWkk.......",
        "...kmmmmmk......",
        "....kkkkk.......",
    ]
    return from_ascii(rows)


def obj_probe_safe() -> Image.Image:
    """Метка щупа «здесь чисто»: белый колышек с зелёной лентой."""
    rows = [
        "................",
        "................",
        "................",
        ".......kk.......",
        "......kWWk......",
        "......kLLkk.....",
        "......kGGkLk....",
        "......kWWk.Lk...",
        "......kWWk......",
        "......kWWk......",
        "......kWWk......",
        ".....kmmmmk.....",
        "......kkkk......",
    ]
    return from_ascii(rows)


def obj_tree() -> Image.Image:
    """Крона дерева для «Старого сада» (вид сверху, декор)."""
    img = blank()
    d = ImageDraw.Draw(img)
    d.ellipse((1, 2, 15, 15), fill=rgba("outline"))
    d.ellipse((1, 1, 14, 14), fill=rgba("olive_dark"))
    d.ellipse((2, 1, 12, 11), fill=rgba("olive"))
    d.ellipse((4, 2, 9, 7), fill=rgba("olive_light"))
    for x, y in [(10, 9), (6, 11), (3, 8)]:
        img.putpixel((x, y), rgba("olive_dark"))
    return img


def explosion(frame: int) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    c = 7.5
    if frame == 0:
        d.ellipse((4, 4, 11, 11), fill=rgba("yellow"))
        d.ellipse((6, 6, 9, 9), fill=rgba("white"))
    elif frame == 1:
        d.ellipse((1, 1, 14, 14), fill=rgba("orange"))
        d.ellipse((3, 3, 12, 12), fill=rgba("yellow"))
        d.ellipse((6, 6, 9, 9), fill=rgba("white"))
    elif frame == 2:
        d.ellipse((0, 0, 15, 15), fill=rgba("red"))
        d.ellipse((2, 2, 13, 13), fill=rgba("orange"))
        d.ellipse((5, 5, 10, 10), fill=rgba("yellow"))
    else:
        for i in range(8):
            a = i * math.pi / 4
            x, y = c + 5 * math.cos(a), c + 5 * math.sin(a)
            d.ellipse((x - 2.5, y - 2.5, x + 2.5, y + 2.5), fill=rgba("stone_dark", 220))
        d.ellipse((5, 5, 10, 10), fill=rgba("asphalt_light", 200))
    return img


# ---------------------------------------------------------------- сапёр ----
# Вид сверху в три четверти. Синяя каска и бронежилет — форма гуманитарного
# разминирования, жёлтая полоса на жилете, оливковые штаны, миноискатель.

SAPPER_DOWN = [
    "....kkkkkkkk....",
    "...khhhhhhhhk...",
    "..khHHHHHHHHHk..",
    "..kHHHHHHHHHHk..",
    "..kVWVVVVVVVVk..",
    "...kSkSSSSkSk...",
    "...ksSSSSSSsk...",
    "..kkAAAAAAAAkk..",
    ".kuAAAYYYYAAAuk.",
    ".kuAAAAAAAAAAuk.",
    ".kSaAAAAAAAAaSk.",
    "..kUUUUUUUUUUkd.",
    "...kUUUkkUUUk.d.",
    "...kUUUkkUUUk.d.",
    "...kBBBkkBBBkDDD",
    "...kkkkkkkkkkkkk",
]
SAPPER_DOWN_LEGS = [
    None,
    {13: "...kBBBkkUUUk.d.", 14: "...kkkkkkBBBkDDD", 15: "........kkkkkkkk"},
    {13: "...kUUUkkBBBk.d.", 14: "...kBBBkkkkkkDDD", 15: "...kkkkk.....kkk"},
]

SAPPER_UP = [
    "....kkkkkkkk....",
    "...khhhhhhhhk...",
    "..khHHHHHHHHHk..",
    "..kHHHHHHHHHHk..",
    "..kHHHHHHHHHHk..",
    "...kHHHHHHHHk...",
    "...ksSSSSSSsk...",
    "..kkAAAAAAAAkk..",
    ".kuAAAYYYYAAAuk.",
    ".kuAAAYYYYAAAuk.",
    ".kSaAAAAAAAAaSk.",
    "..kUUUUUUUUUUk..",
    "...kUUUkkUUUk...",
    "...kUUUkkUUUk...",
    "...kBBBkkBBBk...",
    "...kkkkkkkkkk...",
]
SAPPER_UP_LEGS = [
    None,
    {13: "...kBBBkkUUUk...", 14: "...kkkkkkBBBk...", 15: "........kkkkk..."},
    {13: "...kUUUkkBBBk...", 14: "...kBBBkkkkkk...", 15: "...kkkkk........"},
]

SAPPER_LEFT = [
    ".....kkkkkk.....",
    "....khhhhhhk....",
    "...khHHHHHHHk...",
    "..kHHHHHHHHHk...",
    "..kVVWHHHHHHk...",
    "..kSSkSSHHHk....",
    "...kSSSSsk......",
    "....kAAAAAk.....",
    "...kSAAAYAAk....",
    "..dkSaAAYAAk....",
    ".d..kAAAAAAk....",
    ".d..kUUUUUUk....",
    "d...kUUkkUUk....",
    "DDD.kUUkkUUk....",
    "DDD.kBBkkBBk....",
    "kkk.kkkkkkkk....",
]
SAPPER_LEFT_LEGS = [
    None,
    {13: "DDD.kBBkkUUk....", 14: "DDD.kkkkkBBk....", 15: "kkk.....kkkk...."},
    {13: "DDD.kUUkkBBk....", 14: "DDD.kBBkkkkk....", 15: "kkk.kkkk........"},
]


def with_legs(base: list[str], legs: dict[int, str] | None) -> list[str]:
    rows = list(base)
    for i, row in (legs or {}).items():
        rows[i] = row
    return rows


def sapper_frames() -> None:
    for frame, legs in enumerate(SAPPER_DOWN_LEGS):
        save(f"sapper/sapper_down_{frame}", from_ascii(with_legs(SAPPER_DOWN, legs)))
    for frame, legs in enumerate(SAPPER_UP_LEGS):
        save(f"sapper/sapper_up_{frame}", from_ascii(with_legs(SAPPER_UP, legs)))
    for frame, legs in enumerate(SAPPER_LEFT_LEGS):
        left = from_ascii(with_legs(SAPPER_LEFT, legs))
        save(f"sapper/sapper_left_{frame}", left)
        save(f"sapper/sapper_right_{frame}", mirror(left))


DOG = [
    "...........kk.k.",
    "..........ktTktk",
    "..k.......kTTTTk",
    ".kTk.....kTTkTTk",
    "..kTkkkkkkTTTTTk",
    "...kTTTTTTTTTkkk",
    "...kTtttttTTTk..",
    "...kTTTTTTTTTk..",
    "...kTkkTkkTkTk..",
    "...kTk.kk.kTkk..",
    "...kk......kk...",
]
DOG_STEP = {8: "...kTkkTkkTkTk..", 9: "..kTk..kTk.kTk..", 10: "..kk...kk..kk..."}


def dog_frames() -> None:
    f0 = from_ascii(DOG)
    rows = list(DOG)
    for i, r in DOG_STEP.items():
        rows[i] = r
    f1 = from_ascii(rows)
    for i, img in enumerate((f0, f1)):
        save(f"characters/dog_right_{i}", img)
        save(f"characters/dog_left_{i}", mirror(img))


VILLAGER = [
    "....kkkkkk......",
    "...kPPPPPPk.....",
    "..kPPPPPPPPk....",
    "..kPSSSSSSPk....",
    "..kSkSSSSkSk....",
    "...kSSSSSSk.....",
    "..kkQQQQQQkk....",
    ".kSQQQQQQQQSk...",
    ".kSQqQQQQqQSk...",
    "..kQQQQQQQQk....",
    "..kUUUUUUUUk....",
    "...kUUkkUUk.....",
    "...kUUkkUUk.....",
    "...kBBkkBBk.....",
    "...kkkkkkkk.....",
]


def villager_frames() -> None:
    variants = {
        "a": {"P": "wood_dark", "Q": "red", "q": "red_dark"},       # мужчина в красном
        "b": {"P": "cream", "Q": "blue_light", "q": "blue"},        # бабушка в платке
    }
    for name, colors in variants.items():
        key = {**colors}
        rows0 = VILLAGER
        rows1 = list(VILLAGER)
        rows1[12] = "...kBBkkUUk....."
        rows1[13] = "...kkkkkBBk....."
        rows1[14] = ".......kkkk....."
        for i, rows in enumerate((rows0, rows1)):
            save(f"characters/villager_{name}_{i}", from_ascii(rows, key))
        # подмена цветов через ключи палитры
    return None


# ---------------------------------------------------------------- цифры ----
# Пиксельный шрифт 5×7 для показаний миноискателя.
DIGITS = {
    "0": ["01110", "10001", "10011", "10101", "11001", "10001", "01110"],
    "1": ["00100", "01100", "00100", "00100", "00100", "00100", "01110"],
    "2": ["01110", "10001", "00001", "00110", "01000", "10000", "11111"],
    "3": ["11110", "00001", "00001", "01110", "00001", "00001", "11110"],
    "4": ["00010", "00110", "01010", "10010", "11111", "00010", "00010"],
    "5": ["11111", "10000", "11110", "00001", "00001", "10001", "01110"],
    "6": ["00110", "01000", "10000", "11110", "10001", "10001", "01110"],
    "7": ["11111", "00001", "00010", "00100", "01000", "01000", "01000"],
    "8": ["01110", "10001", "10001", "01110", "10001", "10001", "01110"],
}
DIGIT_COLORS = {
    1: "blue_light", 2: "grass_light", 3: "yellow", 4: "orange",
    5: "red", 6: "red", 7: "red", 8: "red",
}


def stamp_digit(img: Image.Image, digit: str, ox: int, oy: int, color: str,
                outlined: bool = True) -> None:
    glyph = DIGITS[digit]
    pts = [(ox + x, oy + y) for y, row in enumerate(glyph) for x, c in enumerate(row) if c == "1"]
    for x, y in pts if outlined else []:  # обводка со всех сторон — цифру видно на любом рельефе
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                if 0 <= x + dx < img.width and 0 <= y + dy < img.height:
                    img.putpixel((x + dx, y + dy), rgba("outline"))
    for x, y in pts:
        img.putpixel((x, y), rgba(color))


def reading_sprites() -> None:
    """Показания, которые остаются на клетке (след из цифр).

    Цифра рисуется в настоящих экранных пикселях 32×32 (а не в логических),
    иначе 5×7 при ×2 занимает почти всю клетку и закрывает рельеф.
    """
    for n in range(9):
        img = Image.new("RGBA", (TILE, TILE), (0, 0, 0, 0))
        if n == 0:  # ноль — маленькая точка: «вокруг чисто»
            d = ImageDraw.Draw(img)
            d.rectangle((14, 14, 17, 17), fill=rgba("outline"))
            d.rectangle((15, 15, 16, 16), fill=rgba("cream"))
        else:
            big = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
            stamp_digit(big, str(n), 5, 4, DIGIT_COLORS[n])
            img = up(big)
        path = OUT / f"readings/reading_{n}.png"
        path.parent.mkdir(parents=True, exist_ok=True)
        img.save(path)
        SAVED[f"readings/reading_{n}"] = img


def detector_bubble() -> None:
    """Облачко над головой сапёра; цифру рисует HudRenderer тем же шрифтом."""
    rows = [
        "................",
        "...kkkkkkkkkk...",
        "..kCCCCCCCCCCk..",
        "..kCCCCCCCCCCk..",
        "..kCCCCCCCCCCk..",
        "..kCCCCCCCCCCk..",
        "..kCCCCCCCCCCk..",
        "..kCCCCCCCCCCk..",
        "..kCCCCCCCCCCk..",
        "..kCCCCCCCCCCk..",
        "...kkkkCkkkkk...",
        "......kCk.......",
        ".......k........",
    ]
    save("hud/detector_bubble", from_ascii(rows))


# ------------------------------------------------------------------ HUD ----

def hud_icons() -> None:
    plate = [
        "................",
        "..kkkkkkkkkkkk..",
        "..khhhhhhhhhak..",
        "..khaaaaaaaaAk..",
        "..khaaaaaaaaAk..",
        "..khaaYYYYaaAk..",
        "..khaaaaaaaaAk..",
        "..khaaaaaaaaAk..",
        "..khaaaaaaaaAk..",
        "...khaaaaaaAk...",
        "....khaaaaAk....",
        ".....kkAAkk.....",
        ".......kk.......",
    ]
    save("hud/armor_full", from_ascii(plate, {"h": "blue_light", "a": "blue", "A": "blue_dark"}))
    empty = [r.replace("Y", "a") for r in plate]
    save("hud/armor_empty", from_ascii(empty, {"h": "fog_light", "a": "fog", "A": "fog_deep"}))

    save("hud/flag", obj_flag())

    probe = [
        "................",
        "............kk..",
        "...........kDk..",
        "..........kDk...",
        ".........kDk....",
        "........kDk.....",
        ".......kDk......",
        "......kDk.......",
        ".....kwk........",
        "....kwxk........",
        "...kwxk.........",
        "..kwxk..........",
        "..kwk...........",
        "..kk............",
    ]
    save("hud/probe", from_ascii(probe))

    clock = blank()
    d = ImageDraw.Draw(clock)
    d.ellipse((1, 1, 14, 14), fill=rgba("outline"))
    d.ellipse((2, 2, 13, 13), fill=rgba("cream"))
    d.line((7, 4, 7, 8), fill=rgba("outline"))
    d.line((8, 8, 10, 8), fill=rgba("outline"))
    clock.putpixel((7, 2), rgba("red"))
    save("hud/clock", clock)

    save("hud/mine", obj_landmine())

    detector = [
        "................",
        "..kkk...........",
        "..kYk...........",
        "..kdkk..........",
        "...kdgk.........",
        "....kdgk........",
        ".....kdgk.......",
        "......kdgk......",
        ".......kdgk.....",
        "........kdkkkk..",
        ".......kkDDDDDk.",
        "......kDDggggDk.",
        "......kdddddddk.",
        ".......kkkkkkk..",
    ]
    save("hud/detector", from_ascii(detector))

    star = [
        ".......kk.......",
        "......kYYk......",
        "......kYYk......",
        ".....kYYYYk.....",
        "kkkkkkYWYYkkkkkk",
        "kYYYYYWYYYYYYYok",
        ".kYYYYYYYYYYYok.",
        "..kYYYYYYYYYok..",
        "...kYYYYYYYok...",
        "...kYYYYYYYok...",
        "..kYYYYkkYYYok..",
        "..kYYYk..kYYok..",
        ".kYYok....kYok..",
        ".kkkk......kkk..",
    ]
    save("hud/star_full", from_ascii(star))
    star_empty = [r.replace("Y", "f").replace("W", "f").replace("o", "F") for r in star]
    save("hud/star_empty", from_ascii(star_empty, {"f": "fog_light", "F": "fog"}))

    keycap = [
        "................",
        "..kkkkkkkkkkkk..",
        ".kCCCCCCCCCCCCk.",
        ".kCCCCCCCCCCCCk.",
        ".kCCCCCCCCCCCCk.",
        ".kCCCCCCCCCCCCk.",
        ".kCCCCCCCCCCCCk.",
        ".kCCCCCCCCCCCCk.",
        ".kCCCCCCCCCCCCk.",
        ".kCCCCCCCCCCCCk.",
        ".kggggggggggggk.",
        ".kddddddddddddk.",
        "..kkkkkkkkkkkk..",
    ]
    save("hud/keycap", from_ascii(keycap))


# ---------------------------------------------------------------- туман ----

def fog_tiles() -> None:
    """Три плотности тумана, полупрозрачные клетки 32×32.

    Дизеринг шахматкой даёт «пиксельный» туман без градиентов GDI+.
    """
    full = Image.new("RGBA", (LOGICAL, LOGICAL), rgba("fog_deep", 245))
    half = Image.new("RGBA", (LOGICAL, LOGICAL), (0, 0, 0, 0))
    light = Image.new("RGBA", (LOGICAL, LOGICAL), (0, 0, 0, 0))
    for y in range(LOGICAL):
        for x in range(LOGICAL):
            half.putpixel((x, y), rgba("fog", 215) if (x + y) % 2 == 0 else rgba("fog_light", 120))
            if (x % 2 == 0 and y % 2 == 0):
                light.putpixel((x, y), rgba("fog_light", 150))
    save("fog/fog_full", full)
    save("fog/fog_half", half)
    save("fog/fog_light", light)


# --------------------------------------------------------------- экраны ----

def village_scene(alive: bool) -> Image.Image:
    """Фон меню (серая деревня в тумане) и финала (ожившая деревня)."""
    w, h = 240, 135
    img = Image.new("RGBA", (w, h))
    rnd = random.Random(7)
    if alive:
        sky = [(118, 176, 222), (150, 198, 232), (186, 220, 238)]
        field, field_d, field_l = rgba("grass"), rgba("grass_dark"), rgba("grass_light")
        house, roof, win = rgba("cream"), rgba("red_dark"), rgba("yellow")
    else:
        sky = [(36, 44, 66), (52, 60, 82), (70, 76, 94)]
        field, field_d, field_l = rgba("ground"), rgba("ground_dark"), rgba("ground_light")
        house, roof, win = (88, 90, 100, 255), (60, 58, 66, 255), rgba("outline")
    d = ImageDraw.Draw(img)
    horizon = 78
    # небо полосами с дизерингом на стыках
    band = horizon // len(sky)
    for y in range(horizon):
        i = min(y // band, len(sky) - 1)
        k = y % band - (band - 4)  # последние 4 строки полосы — переход дизерингом
        for x in range(w):
            mix = i + 1 < len(sky) and k >= 0 and (x + 2 * (y % 2)) % 4 <= k
            d.point((x, y), fill=sky[i + 1 if mix else i] + (255,))
    if alive:
        d.ellipse((190, 10, 210, 30), fill=rgba("yellow"))
        d.ellipse((194, 14, 206, 26), fill=rgba("white"))
    # дальний лес
    for x in range(0, w, 3):
        th = 6 + int(4 * math.sin(x * 0.21) + 3 * math.sin(x * 0.07))
        col = rgba("olive_dark") if alive else (46, 50, 60, 255)
        d.rectangle((x, horizon - th, x + 3, horizon), fill=col)
    # домики
    for hx, hw, hh in [(28, 22, 14), (62, 18, 12), (112, 26, 16), (150, 20, 13), (196, 24, 15)]:
        top = horizon - hh
        d.rectangle((hx, top, hx + hw, horizon), fill=house)
        d.polygon([(hx - 3, top), (hx + hw // 2, top - 9), (hx + hw + 3, top)], fill=roof)
        d.rectangle((hx + 4, top + 4, hx + 7, top + 7), fill=win)
        d.rectangle((hx + hw - 8, top + 4, hx + hw - 5, top + 7), fill=win)
        if alive:  # дымок из трубы
            d.rectangle((hx + hw - 6, top - 8, hx + hw - 4, top - 2), fill=roof)
            for k in range(3):
                d.point((hx + hw - 5 + k, top - 10 - 2 * k), fill=(230, 230, 230, 255))
    # водонапорная башня — силуэт деревни
    d.rectangle((88, horizon - 30, 92, horizon), fill=roof)
    d.rectangle((84, horizon - 38, 96, horizon - 30), fill=house)
    d.polygon([(83, horizon - 38), (90, horizon - 44), (97, horizon - 38)], fill=roof)
    # поле
    d.rectangle((0, horizon, w, h), fill=field)
    for _ in range(900):
        x, y = rnd.randrange(w), rnd.randrange(horizon, h)
        d.point((x, y), fill=rnd.choice([field_d, field_l]))
    # дорога к деревне
    d.polygon([(100, h), (140, h), (124, horizon), (116, horizon)],
              fill=rgba("ground_light") if alive else rgba("asphalt"))
    # забор и таблички
    for px in range(8, w, 14):
        d.rectangle((px, 100, px + 1, 112), fill=rgba("wood_dark"))
    d.line((0, 104, w, 104), fill=rgba("wood_dark"))
    if not alive:  # красные треугольники «Мины!» на заборе
        for px in (36, 176):
            d.polygon([(px, 95), (px + 10, 95), (px + 5, 104)], fill=rgba("red"))
            d.point((px + 5, 97), fill=rgba("white"))
            d.point((px + 5, 98), fill=rgba("white"))
            d.point((px + 5, 100), fill=rgba("white"))
        # полосы тумана
        for fy, alpha in [(60, 120), (84, 150), (118, 110)]:
            fog = Image.new("RGBA", (w, h), (0, 0, 0, 0))
            fd = ImageDraw.Draw(fog)
            for x in range(w):
                off = int(3 * math.sin(x * 0.09 + fy))
                for y in range(fy + off, fy + off + 10):
                    if (x + y) % 2 == 0 or y < fy + off + 6:
                        fd.point((x, y), fill=rgba("fog_light", alpha))
            img = Image.alpha_composite(img, fog)
            d = ImageDraw.Draw(img)
    else:
        # жители идут по дороге
        for i, (vx, vy) in enumerate([(118, 112), (126, 96), (121, 86)]):
            name = "villager_a_0" if i % 2 == 0 else "villager_b_0"
            v = Image.open(OUT / f"characters/{name}.png").resize((8, 8), Image.NEAREST)
            img.alpha_composite(v, (vx, vy))
    return img


def note_paper() -> None:
    w, h = 160, 96
    img = Image.new("RGBA", (w, h), rgba("cream"))
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, w - 1, h - 1), outline=rgba("wood_light"))
    for y in range(14, h - 6, 10):  # линейки тетради
        d.line((8, y, w - 8, y), fill=(200, 194, 176, 255))
    d.line((18, 4, 18, h - 4), fill=(222, 150, 140, 255))
    d.rectangle((70, 0, 90, 5), fill=(220, 214, 190, 200))  # скотч
    path = OUT / "screens/note_paper.png"
    up(img).save(path)
    SAVED["screens/note_paper"] = up(img)


def screens() -> None:
    (OUT / "screens").mkdir(parents=True, exist_ok=True)
    for name, alive in (("menu_background", False), ("final_background", True)):
        big = up(village_scene(alive), 4)  # 960×540
        big.save(OUT / f"screens/{name}.png")
        SAVED[f"screens/{name}"] = big
    note_paper()


def app_icon() -> None:
    icon = blank()
    icon.alpha_composite(obj_landmine())
    icon.alpha_composite(obj_flag().crop((3, 0, 16, 16)), (4, -2))
    path = ROOT / "src" / "MineFog.WinForms" / "Assets" / "app.ico"
    up(icon, 4).save(path, sizes=[(16, 16), (32, 32), (48, 48), (64, 64)])
    up(icon, 4).save(PREVIEW / "app_icon.png")


# -------------------------------------------------------------- превью ----

def contact_sheet() -> None:
    groups: dict[str, list[str]] = {}
    for name in SAVED:
        if name.startswith("screens/"):
            continue
        groups.setdefault(name.split("/")[0], []).append(name)
    cell, zoom, cols = TILE * 2 + 8, 2, 12
    rows_needed = sum(math.ceil(len(v) / cols) for v in groups.values())
    sheet = Image.new("RGBA", (cols * cell + 16, rows_needed * cell + len(groups) * 10 + 16),
                      rgba("fog_deep"))
    y = 8
    checker = Image.new("RGBA", (TILE * zoom, TILE * zoom))
    cd = ImageDraw.Draw(checker)
    for cy in range(0, TILE * zoom, 8):
        for cx in range(0, TILE * zoom, 8):
            c = (58, 62, 74, 255) if (cx + cy) // 8 % 2 == 0 else (68, 72, 86, 255)
            cd.rectangle((cx, cy, cx + 7, cy + 7), fill=c)
    for group in ("tiles", "objects", "sapper", "characters", "readings", "hud", "fog"):
        names = groups.get(group, [])
        for i, name in enumerate(names):
            x = 8 + (i % cols) * cell
            yy = y + (i // cols) * cell
            sprite = SAVED[name]
            sprite = sprite.resize((sprite.width * zoom, sprite.height * zoom), Image.NEAREST)
            sheet.alpha_composite(checker, (x, yy))
            sheet.alpha_composite(sprite, (x, yy))
        y += math.ceil(len(names) / cols) * cell + 10
    sheet.save(PREVIEW / "sprite_sheet_preview.png")


def palette_preview() -> None:
    sw = 40
    cols = 8
    rows = math.ceil(len(PALETTE) / cols)
    img = Image.new("RGBA", (cols * sw, rows * sw), rgba("outline"))
    d = ImageDraw.Draw(img)
    for i, name in enumerate(PALETTE):
        x, y = (i % cols) * sw, (i // cols) * sw
        d.rectangle((x + 2, y + 2, x + sw - 3, y + sw - 3), fill=rgba(name))
    img.save(PREVIEW / "palette.png")


MOCK_MAP = [
    # S камень, A асфальт, B мостки, L рыхлая, . земля, G расчищено, E выход, X воронка
    "SSAAAA........",
    "SSAAAA..L.....",
    "GGGGG........E",
    "GGGGG...SS...E",
    "SGGGG..L......",
    "SSGGG..L......",
    "SS.GG.....BB..",
    "SS..G.....BB..",
    "AA..X.........",
    "AAAA..........",
]


def mockup() -> None:
    """Склейка экрана игры: так рендереры кладут слои друг на друга."""
    cols, rows = len(MOCK_MAP[0]), len(MOCK_MAP)
    hud_h = 40
    scene = Image.new("RGBA", (cols * TILE, rows * TILE + hud_h), rgba("outline"))
    oy = hud_h
    rnd = random.Random(3)
    terrain = {"S": "tiles/stone", "A": "tiles/asphalt", "B": "tiles/boardwalk",
               "L": "tiles/loose_ground", "G": None, "E": "tiles/exit", "X": "tiles/crater"}
    # 1. рельеф
    for y, row in enumerate(MOCK_MAP):
        for x, ch in enumerate(row):
            if ch == ".":
                name = f"tiles/ground_{rnd.randrange(3)}"
            elif ch == "G":
                name = f"tiles/grass_{rnd.randrange(3)}"
            else:
                name = terrain[ch]
            scene.alpha_composite(SAVED[name], (x * TILE, oy + y * TILE))
    # 2. объекты
    place = lambda name, x, y: scene.alpha_composite(SAVED[name], (x * TILE, oy + y * TILE))
    place("objects/flag", 7, 5)
    place("objects/landmine_defused", 4, 8)
    place("objects/probe_safe", 5, 4)
    place("objects/tripwire_post", 7, 2)
    place("objects/tripwire_h", 8, 2)
    place("objects/tripwire_post", 9, 2)
    # 3. след из цифр миноискателя
    trail = {(1, 2): 0, (2, 2): 1, (3, 2): 1, (4, 3): 2, (4, 4): 1, (3, 5): 1, (4, 6): 2,
             (4, 7): 1, (2, 3): 0, (3, 4): 0}
    # 4. сапёр смотрит вправо, рядом пёс
    sx, sy = 5, 3
    place("sapper/sapper_right_1", sx, sy)
    place("characters/dog_right_0", 4, 2)
    # 5. туман: видно соседей сапёра и луч фонаря на 4 клетки вправо
    visible = {(sx + dx, sy + dy) for dx in (-1, 0, 1) for dy in (-1, 0, 1)}
    beam = {(sx + i, sy + j) for i in range(1, 5) for j in (-1, 0, 1) if abs(j) <= i // 2}
    remembered = set(trail) | {(x, y) for y, r in enumerate(MOCK_MAP) for x, c in enumerate(r) if c == "G"}
    for y in range(rows):
        for x in range(cols):
            if (x, y) in visible or (x, y) in beam:
                if (x, y) in beam and (x, y) not in visible and max(abs(x - sx), abs(y - sy)) >= 3:
                    place("fog/fog_light", x, y)
                continue
            place("fog/fog_half" if (x, y) in remembered else "fog/fog_full", x, y)
    # тёплый луч фонаря поверх тумана
    glow = Image.new("RGBA", scene.size, (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    for (x, y) in beam:
        gd.rectangle((x * TILE, oy + y * TILE, x * TILE + TILE - 1, oy + y * TILE + TILE - 1),
                     fill=(242, 199, 69, 28))
    scene = Image.alpha_composite(scene, glow)
    # след из цифр рисуется ПОСЛЕ тумана, чтобы его было видно и в темноте
    for (x, y), n in trail.items():
        place(f"readings/reading_{n}", x, y)
    # пузырь с показанием над сапёром
    bubble = SAVED["hud/detector_bubble"].copy()
    digit = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    stamp_digit(digit, "2", 5, 5, "outline", outlined=False)
    bubble.alpha_composite(up(digit), (0, 0))
    scene.alpha_composite(bubble, (sx * TILE + 12, oy + sy * TILE - 26))
    # 6. HUD
    d = ImageDraw.Draw(scene)
    d.rectangle((0, 0, scene.width, hud_h - 1), fill=rgba("fog_deep"))
    d.line((0, hud_h - 1, scene.width, hud_h - 1), fill=rgba("fog_light"))
    x = 6
    for i in range(3):
        scene.alpha_composite(SAVED["hud/armor_full" if i < 2 else "hud/armor_empty"], (x, 4))
        x += 28
    for icon, value in (("hud/flag", "4"), ("hud/probe", "2"), ("hud/clock", "47")):
        x += 20
        scene.alpha_composite(SAVED[icon], (x, 4))
        x += 36
        for ch in value:
            g = Image.new("RGBA", (8, 10), (0, 0, 0, 0))
            stamp_digit(g, ch, 1, 1, "cream")
            scene.alpha_composite(up(g), (x, 10))
            x += 12
    up(scene).save(PREVIEW / "mockup_level1.png")


# ----------------------------------------------------------------- main ----

def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    PREVIEW.mkdir(parents=True, exist_ok=True)

    for i in range(3):
        save(f"tiles/ground_{i}", tile_ground(i))
        save(f"tiles/grass_{i}", tile_grass(i))
    save("tiles/loose_ground", tile_loose())
    save("tiles/stone", tile_stone())
    save("tiles/asphalt", tile_asphalt())
    save("tiles/boardwalk", tile_boardwalk())
    save("tiles/crater", tile_crater())
    save("tiles/exit", tile_exit())

    save("objects/landmine", obj_landmine())
    save("objects/landmine_defused", obj_landmine_defused())
    save("objects/proximity_mine_0", obj_proximity(False))
    save("objects/proximity_mine_1", obj_proximity(True))
    save("objects/tripwire_h", obj_tripwire(True))
    save("objects/tripwire_v", obj_tripwire(False))
    save("objects/tripwire_post", obj_tripwire_post())
    save("objects/flag", obj_flag())
    save("objects/probe_safe", obj_probe_safe())
    save("objects/tree", obj_tree())
    for f in range(4):
        save(f"objects/explosion_{f}", explosion(f))

    sapper_frames()
    dog_frames()
    villager_frames()
    reading_sprites()
    detector_bubble()
    hud_icons()
    fog_tiles()
    screens()
    app_icon()

    contact_sheet()
    palette_preview()
    mockup()
    print(f"готово: {len(SAVED)} спрайтов в {OUT.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
