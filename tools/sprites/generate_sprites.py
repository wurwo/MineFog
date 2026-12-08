"""Генератор спрайтов «Сапёра в тумане» (пиксель-арт 32×32).

Каждый спрайт сначала рисуется фигурами на большом холсте, затем «пикселизуется»:
уменьшается до 32×32 логических пикселей, цвета приводятся к общей палитре без
градиентов, по силуэту ставится контур в 1 пиксель, а результат увеличивается
в 2 раза без сглаживания. На экране клетка 64×64. Вся графика своя.

Запуск из корня репозитория:
    python3 tools/sprites/generate_sprites.py [папка_вывода] [--themes]

Нужны Pillow и NumPy (pip install pillow numpy).
"""

from __future__ import annotations

import math
import random
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[2]
ARGS = [a for a in sys.argv[1:] if not a.startswith("--")]
if ARGS:
    OUT = Path(ARGS[0]) / "Sprites"
    PREVIEW = Path(ARGS[0]) / "_preview"
else:
    OUT = ROOT / "src" / "MineFog.WinForms" / "Assets" / "Sprites"
    PREVIEW = ROOT / "docs" / "art"

TILE = 48        # размер клетки в координатах рисования
HUD = 32         # размер иконки HUD в координатах рисования
SS = 4           # во сколько раз холст рисования крупнее координат
LOGICAL = 32     # логических пикселей в клетке
PIX = 2          # экранных пикселей в логическом
CELL = LOGICAL * PIX          # 64 px — клетка на экране
HUD_LOGICAL = 20              # иконка HUD: 20 логических = 40 px на экране
FONT_BOLD = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"

PALETTE: dict[str, str] = {
    "outline": "#1e1d29",
    "fog_deep": "#121a2e", "fog": "#1d2b4a", "fog_light": "#33466f",
    "ground_dark": "#4f473d", "ground": "#6b6152", "ground_light": "#877b67",
    "loose_dark": "#4e3624", "loose": "#7a5638", "loose_light": "#a07a55",
    "stone_dark": "#585d65", "stone": "#8a8f96", "stone_light": "#bfc3c8",
    "asphalt_dark": "#2a2c31", "asphalt": "#3b3d43", "asphalt_light": "#575a61",
    "wood_dark": "#56361f", "wood": "#8b5a33", "wood_light": "#b07a48",
    "grass_dark": "#356b2c", "grass": "#4f9a3c", "grass_light": "#7cc556",
    "olive_dark": "#3f4927", "olive": "#5d6b3a", "olive_light": "#83944f",
    "blue_dark": "#263f5e", "blue": "#3a6ea5", "blue_light": "#6aa0d8",
    "visor": "#a8d0ee",
    "skin": "#e8b08a", "skin_dark": "#c18762",
    "red_dark": "#8e2723", "red": "#d63b30", "orange": "#f28c3a", "yellow": "#f5c945",
    "cream": "#efe8d5", "white": "#fdfaf2",
    "fur_dark": "#6e4726", "fur": "#a2703f", "fur_light": "#cf9d62",
}


def c(name: str, alpha: int = 255) -> tuple[int, int, int, int]:
    h = PALETTE[name].lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), alpha)


def mix(a: str, b: str, t: float, alpha: int = 255) -> tuple[int, int, int, int]:
    ca, cb = c(a), c(b)
    return tuple(int(ca[i] + (cb[i] - ca[i]) * t) for i in range(3)) + (alpha,)


def blur_rgba(img: Image.Image, radius: float) -> Image.Image:
    """Размытие с премультипликацией альфы: без тёмного ореола по краям."""
    a = np.asarray(img, dtype=np.float32) / 255.0
    pre = a.copy()
    pre[..., :3] *= pre[..., 3:4]
    planes = [Image.fromarray((pre[..., i] * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(radius))
              for i in range(4)]
    out = np.stack([np.asarray(p, dtype=np.float32) / 255.0 for p in planes], axis=-1)
    alpha = out[..., 3:4]
    out[..., :3] = np.where(alpha > 1e-4, out[..., :3] / np.maximum(alpha, 1e-4), 0)
    return Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8), "RGBA")


# --------------------------------------------------------------- холст ----

class Canvas:
    """Холст в SS раз крупнее; координаты задаются в пикселях результата."""

    def __init__(self, size: int = TILE, base: tuple | None = None):
        self.size = size
        self.img = Image.new("RGBA", (size * SS, size * SS), base or (0, 0, 0, 0))

    @property
    def d(self) -> ImageDraw.ImageDraw:
        return ImageDraw.Draw(self.img)

    @staticmethod
    def s(*v: float) -> list[float]:
        return [x * SS for x in v]

    def ellipse(self, box, fill=None, outline=None, width=0.0):
        self.d.ellipse(self.s(*box), fill=fill, outline=outline, width=int(width * SS))

    def rect(self, box, fill=None, r=0.0, outline=None, width=0.0):
        self.d.rounded_rectangle(self.s(*box), radius=r * SS, fill=fill,
                                 outline=outline, width=int(width * SS))

    def poly(self, pts, fill=None):
        self.d.polygon([p * SS for xy in pts for p in xy], fill=fill)

    def line(self, pts, fill, width=1.0):
        self.d.line([p * SS for xy in pts for p in xy], fill=fill,
                    width=max(1, int(width * SS)), joint="curve")
        r = width * SS / 2
        for x, y in (pts[0], pts[-1]):  # скруглённые концы
            self.d.ellipse((x * SS - r, y * SS - r, x * SS + r, y * SS + r), fill=fill)

    def shadow(self, box, alpha=90, blur=1.6):
        """Мягкая тень-эллипс. Рисуется до предмета, поэтому оказывается под ним."""
        sh = Image.new("RGBA", self.img.size, (0, 0, 0, 0))
        ImageDraw.Draw(sh).ellipse(self.s(*box), fill=(10, 10, 20, alpha))
        self.img = Image.alpha_composite(self.img, blur_rgba(sh, blur * SS))

    def glow(self, box, color, blur=3.0):
        g = Image.new("RGBA", self.img.size, (0, 0, 0, 0))
        ImageDraw.Draw(g).ellipse(self.s(*box), fill=color)
        self.img = Image.alpha_composite(self.img, blur_rgba(g, blur * SS))

    def result(self) -> Image.Image:
        """Крупный исходник; в пиксели его переводит save()."""
        return self.img


def radial(cv: Canvas, box, inner: str, outer: str, steps: int = 14, focus=(-0.25, -0.3)):
    """Объёмный градиент: свет падает сверху слева."""
    x0, y0, x1, y1 = box
    cx, cy, rx, ry = (x0 + x1) / 2, (y0 + y1) / 2, (x1 - x0) / 2, (y1 - y0) / 2
    for i in range(steps):
        t = i / (steps - 1)
        k = 1 - t * 0.85
        ox, oy = focus[0] * rx * t, focus[1] * ry * t
        cv.ellipse((cx + ox - rx * k, cy + oy - ry * k, cx + ox + rx * k, cy + oy + ry * k),
                   fill=mix(outer, inner, t))


# ---------------------------------------------------------- пикселизация ----

def _ramp(*names: str) -> list[tuple[int, int, int]]:
    """Тёмный, основной, светлый цвет и промежуточные между ними."""
    out = []
    for a, b in zip(names, names[1:]):
        out += [c(a)[:3], mix(a, b, 0.5)[:3]]
    return out + [c(names[-1])[:3]]


RAMPS = [
    ("fog_deep", "fog", "fog_light"), ("ground_dark", "ground", "ground_light"),
    ("loose_dark", "loose", "loose_light"), ("stone_dark", "stone", "stone_light"),
    ("asphalt_dark", "asphalt", "asphalt_light"), ("wood_dark", "wood", "wood_light"),
    ("grass_dark", "grass", "grass_light"), ("olive_dark", "olive", "olive_light"),
    ("blue_dark", "blue", "blue_light", "visor"), ("skin_dark", "skin"),
    ("red_dark", "red", "orange", "yellow"), ("cream", "white"), ("fur_dark", "fur", "fur_light"),
]
EXTRA = ["#2b2438", "#4a3f5c", "#7a6a8c", "#3f6f6f", "#e6a0b4", "#b98ac4", "#d9c08a"]
PIXEL_PALETTE = sorted({c("outline")[:3], *[x for r in RAMPS for x in _ramp(*r)],
                        *[tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) for h in EXTRA]})
_PAL = np.array(PIXEL_PALETTE, dtype=np.float32)
_W = np.array([0.30, 0.59, 0.11], dtype=np.float32) * 3


def downsample(img: Image.Image, size: tuple[int, int]) -> np.ndarray:
    """Усреднение по площади с учётом прозрачности; возвращает float RGBA 0..1."""
    a = np.asarray(img.convert("RGBA"), dtype=np.float32) / 255.0
    pre = a.copy()
    pre[..., :3] *= pre[..., 3:4]
    chans = [np.asarray(Image.fromarray((pre[..., i] * 255).astype(np.uint8)).resize(size, Image.BOX),
                        dtype=np.float32) / 255.0 for i in range(4)]
    out = np.stack(chans, axis=-1)
    al = out[..., 3:4]
    out[..., :3] = np.where(al > 1e-3, out[..., :3] / np.maximum(al, 1e-3), 0)
    return np.clip(out, 0, 1)


def to_palette(rgb: np.ndarray) -> np.ndarray:
    flat = rgb.reshape(-1, 3) * 255
    dist = (((flat[:, None, :] - _PAL[None, :, :]) ** 2) * _W).sum(-1)
    return _PAL[dist.argmin(1)].reshape(rgb.shape)


def pixelize(img: Image.Image, size: tuple[int, int], outline: bool = True,
             opaque: bool = False) -> Image.Image:
    """Крупный исходник → пиксель-арт: палитра, жёсткая прозрачность, контур, ×PIX."""
    a = downsample(img, size)
    rgb = to_palette(a[..., :3])
    alpha = a[..., 3]
    out = np.zeros(a.shape, dtype=np.float32)
    out[..., :3] = rgb
    if opaque:
        out[..., 3] = 255
    else:
        lum = (a[..., :3] * [0.30, 0.59, 0.11]).sum(-1)
        solid = alpha >= 0.55
        soft = (alpha >= 0.16) & ~solid
        out[..., 3] = np.where(solid, 255, 0)
        shadow = soft & (lum < 0.25)
        out[shadow] = [10, 10, 20, 96]                       # тень — один полупрозрачный тон
        glow = soft & ~shadow
        out[glow, 3] = 150                                    # свечение — полупрозрачный цвет
        if outline:
            m = solid
            pad = np.pad(m, 1, constant_values=False)
            inner = pad[:-2, 1:-1] & pad[2:, 1:-1] & pad[1:-1, :-2] & pad[1:-1, 2:]
            edge = m & ~inner & (lum > 0.18)
            out[edge, :3] = c("outline")[:3]
    small = Image.fromarray(out.astype(np.uint8), "RGBA")
    return small.resize((size[0] * PIX, size[1] * PIX), Image.NEAREST)


SAVED: dict[str, Image.Image] = {}
HI: dict[str, Image.Image] = {}
NO_OUTLINE = ("tiles/", "readings/", "objects/tripwire_h", "objects/tripwire_v", "objects/explosion",
              "screens/note_paper")


def save(name: str, img: Image.Image) -> Image.Image:
    """Пикселизует крупный исходник и сохраняет PNG; фоны экранов — отдельно."""
    HI[name] = img
    if name.startswith("screens/") and name != "screens/note_paper":
        px = pixelize_screen(img)
    elif name == "screens/note_paper":
        px = pixelize(img, (img.width // 2, img.height // 2), outline=False)
    else:
        logical = HUD_LOGICAL if name.startswith("hud/") else LOGICAL
        px = pixelize(img, (logical, logical), outline=not name.startswith(NO_OUTLINE),
                      opaque=name.startswith("tiles/"))
    path = OUT / f"{name}.png"
    path.parent.mkdir(parents=True, exist_ok=True)
    px.save(path, optimize=True)
    SAVED[name] = px
    return px


def pixelize_screen(img: Image.Image, colors: int = 96) -> Image.Image:
    """Фон 960×540 → 480×270 логических пикселей, своя палитра из 96 цветов,
    упорядоченный дизеринг на градиентах неба вместо полос, затем ×2."""
    w, h = img.width // PIX, img.height // PIX
    a = downsample(img, (w, h))[..., :3]
    small = Image.fromarray((a * 255).astype(np.uint8), "RGB")
    pal = small.quantize(colors=colors, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
    pal_rgb = np.array(pal.getpalette()[:colors * 3], dtype=np.float32).reshape(-1, 3)
    th = np.tile(BAYER4, (h // 4 + 1, w // 4 + 1))[:h, :w, None] - 0.5
    src = a * 255 + th * 14
    flat = src.reshape(-1, 3)
    out = np.empty_like(flat)
    for i in range(0, len(flat), 20000):
        chunk = flat[i:i + 20000]
        dist = (((chunk[:, None, :] - pal_rgb[None]) ** 2) * _W).sum(-1)
        out[i:i + 20000] = pal_rgb[dist.argmin(1)]
    res = Image.fromarray(out.reshape(h, w, 3).astype(np.uint8), "RGB").convert("RGBA")
    return res.resize((w * PIX, h * PIX), Image.NEAREST)


def upscaled(name: str) -> Image.Image:
    return HI[name]


# --------------------------------------------------------------- рельеф ----

def texture(base: str, spots, seed: int, blur: float = 0.6) -> Canvas:
    """Органическая текстура из пятен; пятна у края повторяются с другой стороны,
    поэтому соседние клетки стыкуются без шва."""
    rnd = random.Random(seed)
    cv = Canvas(base=c(base))
    for color, count, r0, r1 in spots:
        for _ in range(count):
            x, y, r = rnd.uniform(0, TILE), rnd.uniform(0, TILE), rnd.uniform(r0, r1)
            a = rnd.randint(110, 230)
            for dx in (-TILE, 0, TILE):
                for dy in (-TILE, 0, TILE):
                    cv.ellipse((x + dx - r, y + dy - r * 0.8, x + dx + r, y + dy + r * 0.8), fill=c(color, a))
    if blur:
        cv.img = cv.img.filter(ImageFilter.GaussianBlur(blur * SS))
    return cv


def pebble(cv: Canvas, x, y, r):
    cv.shadow((x - r, y - r * 0.3, x + r * 1.3, y + r), alpha=80, blur=0.6)
    cv.ellipse((x - r, y - r * 0.75, x + r, y + r * 0.75), fill=c("stone_dark"))
    cv.ellipse((x - r * 0.85, y - r * 0.75, x + r * 0.7, y + r * 0.45), fill=c("stone"))
    cv.ellipse((x - r * 0.6, y - r * 0.6, x - r * 0.05, y - r * 0.2), fill=c("stone_light", 200))


def tile_ground(seed: int) -> Image.Image:
    cv = texture("ground", [("ground_dark", 40, 1.2, 3.5), ("ground_light", 35, 1.0, 3.0),
                            ("loose_dark", 8, 1.5, 3.0)], 100 + seed)
    rnd = random.Random(150 + seed)
    for _ in range(3):
        pebble(cv, rnd.uniform(6, 42), rnd.uniform(6, 42), rnd.uniform(1.0, 2.0))
    for _ in range(2):  # сухие травинки
        x, y = rnd.uniform(5, 43), rnd.uniform(8, 44)
        cv.line([(x, y), (x - 1.5, y - 4)], c("olive_light", 180), 0.6)
        cv.line([(x + 1, y), (x + 2, y - 3.5)], c("olive", 180), 0.6)
    return cv.result()


def tile_grass(seed: int) -> Image.Image:
    cv = texture("grass", [("grass_dark", 30, 2, 5), ("grass_light", 20, 1.5, 4)], 200 + seed, blur=1.2)
    rnd = random.Random(250 + seed)
    for _ in range(70):
        x, y = rnd.uniform(0, TILE), rnd.uniform(3, TILE + 2)
        h, lean = rnd.uniform(2.5, 5), rnd.uniform(-1.5, 1.5)
        col = rnd.choice(["grass_light", "grass_dark", "grass_light", "olive_light"])
        cv.line([(x, y), (x + lean, y - h)], c(col, 220), 0.7)
    if seed == 2:  # вариант с цветами
        for x, y, col in [(10, 12, "yellow"), (34, 30, "white"), (18, 38, "yellow"), (40, 9, "white")]:
            for k in range(5):
                a = k * 2 * math.pi / 5
                px, py = x + 1.3 * math.cos(a), y + 1.3 * math.sin(a)
                cv.ellipse((px - 1, py - 1, px + 1, py + 1), fill=c(col))
            cv.ellipse((x - 0.8, y - 0.8, x + 0.8, y + 0.8), fill=c("orange"))
    return cv.result()


def tile_loose() -> Image.Image:
    """Рыхлая земля: свежий бугорок — подсказка, что под ним мина."""
    cv = Canvas()
    cv.img = upscaled("tiles/ground_0")
    rnd = random.Random(300)
    cv.shadow((7, 10, 43, 42), alpha=120, blur=2.0)
    radial(cv, (8, 8, 40, 38), "loose_light", "loose_dark")
    for _ in range(26):
        x, y, r = rnd.uniform(11, 37), rnd.uniform(11, 34), rnd.uniform(0.8, 2.0)
        cv.ellipse((x - r, y - r, x + r, y + r), fill=c("loose_dark", 220))
        cv.ellipse((x - r, y - r, x + r * 0.4, y + r * 0.3), fill=c("loose_light", 200))
    for x, y in [(4, 20), (44, 30), (22, 45), (40, 6)]:
        cv.ellipse((x - 1.2, y - 1, x + 1.2, y + 1), fill=c("loose"))
    return cv.result()


def tile_stone() -> Image.Image:
    """Каменные плиты: на них мину не закопать."""
    cv = Canvas(base=c("stone_dark"))
    rnd = random.Random(310)
    for x0, y0, x1, y1 in [(1, 1, 22, 17), (24, 1, 47, 20), (1, 19, 26, 47), (28, 22, 47, 47)]:
        cv.rect((x0 + 0.5, y0 + 1, x1 + 0.5, y1 + 1), fill=c("outline", 120), r=2.5)
        cv.rect((x0, y0, x1, y1), fill=c("stone"), r=2.5)
        cv.rect((x0 + 1, y0 + 1, x1 - 1.5, y1 - 1.5), fill=mix("stone", "stone_light", 0.35), r=2)
        for _ in range(10):
            x, y, r = rnd.uniform(x0 + 2, x1 - 2), rnd.uniform(y0 + 2, y1 - 2), rnd.uniform(0.6, 1.8)
            cv.ellipse((x - r, y - r, x + r, y + r), fill=c(rnd.choice(["stone", "stone_light"]), 140))
        cv.line([(x0 + 2, y0 + 1), (x1 - 2, y0 + 1)], c("stone_light", 200), 0.8)
    cv.line([(8, 26), (12, 31), (11, 36)], c("stone_dark"), 0.6)
    cv.ellipse((30, 30, 33, 32), fill=c("olive", 160))
    cv.ellipse((25.5, 18, 29, 21), fill=c("olive_light", 160))
    return cv.result()


def tile_asphalt() -> Image.Image:
    cv = texture("asphalt", [("asphalt_dark", 60, 0.6, 1.6), ("asphalt_light", 55, 0.5, 1.3)], 400, blur=0.3)
    cv.line([(8, 4), (12, 10), (11, 15), (17, 21), (22, 22), (26, 28), (25, 34)], c("asphalt_dark"), 1.0)
    cv.line([(17, 21), (14, 26)], c("asphalt_dark"), 0.7)
    cv.line([(9, 5), (13, 11)], c("asphalt_light", 140), 0.4)
    cv.ellipse((32, 36, 42, 42), fill=c("asphalt_dark", 200))
    cv.ellipse((33, 36, 41, 40), fill=c("fog", 120))
    return cv.result()


def tile_boardwalk() -> Image.Image:
    cv = Canvas(base=c("outline"))
    rnd = random.Random(420)
    for i in range(4):
        y0 = i * 12
        cv.rect((-2, y0 + 0.8, 50, y0 + 11.2), fill=c("wood_dark"), r=1.5)
        cv.rect((-2, y0 + 0.8, 50, y0 + 10), fill=c("wood"), r=1.5)
        for _ in range(4):
            yy = rnd.uniform(y0 + 2.5, y0 + 9)
            cv.line([(-1, yy), (49, yy + rnd.uniform(-0.8, 0.8))], c("wood_light", 120), 0.5)
        cv.line([(-1, y0 + 1.6), (49, y0 + 1.6)], c("wood_light", 200), 0.7)
        kx = rnd.uniform(10, 38)
        cv.ellipse((kx - 2, y0 + 4, kx + 2, y0 + 7), fill=c("wood_dark", 200))
        for nx in (4, 44):
            cv.ellipse((nx - 0.9, y0 + 5, nx + 0.9, y0 + 6.8), fill=c("stone_dark"))
            cv.ellipse((nx - 0.5, y0 + 5.2, nx + 0.3, y0 + 6.0), fill=c("stone_light"))
    return cv.result()


def tile_crater() -> Image.Image:
    cv = Canvas()
    cv.img = upscaled("tiles/ground_1")
    rnd = random.Random(500)
    cv.glow((2, 3, 46, 46), c("asphalt_dark", 200), blur=2.5)
    radial(cv, (8, 9, 40, 40), "outline", "ground_dark", focus=(0.15, 0.2))
    for _ in range(18):
        a, dist = rnd.uniform(0, 2 * math.pi), rnd.uniform(15, 22)
        x, y, r = 24 + dist * math.cos(a), 24.5 + dist * math.sin(a), rnd.uniform(0.8, 2.0)
        cv.ellipse((x - r, y - r, x + r, y + r), fill=c(rnd.choice(["ground_dark", "loose_dark", "stone_dark"])))
    return cv.result()


def tile_exit() -> Image.Image:
    """Выход: тропа со стрелкой и белые колышки безопасного прохода."""
    cv = Canvas()
    cv.img = upscaled("tiles/grass_1")
    path = texture("ground_light", [("ground", 25, 1, 3), ("cream", 10, 0.8, 2)], 510)
    mask = Image.new("L", cv.img.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle(Canvas.s(14, -4, 34, 52), radius=6 * SS, fill=255)
    cv.img.paste(path.img, (0, 0), mask.filter(ImageFilter.GaussianBlur(1.2 * SS)))
    for x in (6, 42):
        cv.shadow((x - 1.5, 36, x + 4, 40), alpha=100, blur=0.8)
        cv.rect((x - 1.3, 12, x + 1.3, 38), fill=c("wood"), r=0.8)
        cv.rect((x - 1.3, 12, x + 1.3, 20), fill=c("white"), r=0.8)
    cv.poly([(24, 8), (30, 15), (26.5, 15), (26.5, 22), (21.5, 22), (21.5, 15), (18, 15)], fill=c("white", 170))
    return cv.result()


# -------------------------------------------------------------- объекты ----

def obj_landmine() -> Image.Image:
    cv = Canvas()
    cv.shadow((10, 18, 40, 41), alpha=120, blur=1.5)
    cv.ellipse((10, 14, 38, 38), fill=c("outline"))
    radial(cv, (11, 14, 37, 37), "olive_light", "olive_dark")
    cv.ellipse((16, 19, 32, 33), fill=c("olive_dark"), outline=c("outline", 160), width=0.8)
    radial(cv, (19, 21.5, 29, 30.5), "stone_light", "stone_dark")
    cv.ellipse((21, 23, 24, 25.5), fill=c("white", 200))
    for k in range(8):
        a = k * math.pi / 4
        x, y = 24 + 11 * math.cos(a), 26 + 10.5 * math.sin(a)
        cv.ellipse((x - 0.9, y - 0.9, x + 0.9, y + 0.9), fill=c("olive_dark"))
    cv.ellipse((8, 33, 22, 41), fill=c("ground", 230))   # присыпано землёй
    cv.ellipse((26, 34, 41, 41), fill=c("ground_dark", 230))
    return cv.result()


def obj_landmine_defused() -> Image.Image:
    cv = Canvas()
    cv.shadow((10, 18, 40, 41), alpha=100, blur=1.5)
    cv.ellipse((10, 14, 38, 38), fill=c("outline"))
    radial(cv, (11, 14, 37, 37), "stone_light", "stone_dark")
    cv.ellipse((17, 20, 31, 32), fill=c("outline"))
    cv.shadow((35, 9, 44, 15), alpha=90, blur=0.6)
    radial(cv, (35, 5, 43, 12), "stone_light", "stone_dark")  # снятый взрыватель
    cv.ellipse((28, 26, 44, 42), fill=c("outline"))
    cv.ellipse((29, 27, 43, 41), fill=c("grass"))
    cv.line([(32, 34), (35, 37.5), (40.5, 30.5)], c("white"), 2.0)
    return cv.result()


def obj_proximity(lit: bool) -> Image.Image:
    cv = Canvas()
    cv.shadow((9, 22, 41, 43), alpha=120, blur=1.5)
    cv.line([(24, 18), (21, 4)], c("outline"), 1.4)
    cv.ellipse((19.5, 2.5, 22.5, 5.5), fill=c("red" if lit else "red_dark"))
    cv.rect((10, 16, 38, 40), fill=c("outline"), r=4)
    cv.rect((11, 16, 37, 38.5), fill=c("olive_dark"), r=3.5)
    cv.rect((12, 17, 36, 25), fill=c("olive"), r=3)
    cv.rect((17, 27, 31, 35), fill=c("outline"), r=2)
    cv.ellipse((21, 28.5, 27, 34.5), fill=c("red" if lit else "red_dark"))
    if lit:
        cv.glow((14, 22, 34, 41), c("red", 160), blur=3)
        cv.glow((16, 0, 26, 9), c("red", 160), blur=2)
        cv.ellipse((22.5, 29.5, 24.5, 31.5), fill=c("white"))
    return cv.result()


def obj_tripwire(horizontal: bool) -> Image.Image:
    cv = Canvas()
    pts = [(x, 23 + 2.5 * math.sin(math.pi * x / 48)) for x in range(-1, 50, 2)]
    if not horizontal:
        pts = [(25 - (y - 23), x) for x, y in pts]
    cv.line([(x + 1.5, y + 3) for x, y in pts], (10, 10, 20, 110), 1.6)
    cv.line(pts, c("stone_light"), 1.6)
    return cv.result()


def obj_tripwire_post() -> Image.Image:
    cv = Canvas()
    cv.shadow((20, 37, 34, 43), alpha=110, blur=1)
    cv.poly([(21, 14), (27, 14), (26, 40), (24, 43), (22, 40)], fill=c("wood_dark"))
    cv.poly([(21.5, 14), (24.5, 14), (24, 41), (22.5, 39.5)], fill=c("wood"))
    cv.ellipse((20.5, 12, 27.5, 16), fill=c("wood_light"))
    cv.ellipse((21, 36, 27, 42), fill=c("ground_dark", 200))
    cv.line([(25, 22), (49, 23.2)], c("stone_light"), 1.6)
    cv.ellipse((23, 20.5, 27, 24), fill=c("stone"))
    return cv.result()


def obj_flag(size: int = TILE) -> Image.Image:
    cv = Canvas(size)
    k = size / TILE
    S = lambda *v: [x * k for x in v]
    P = lambda pts: [tuple(S(*p)) for p in pts]
    cv.shadow(S(14, 38, 30, 44), alpha=110, blur=1 * k)
    cv.ellipse(S(13, 36, 26, 43), fill=c("ground_dark"))
    cv.rect(S(17, 6, 20, 41), fill=c("cream"), r=1.4 * k)
    cv.poly(P([(20, 7), (28, 5), (36, 9), (42, 8), (39, 14), (41, 20), (33, 20), (26, 23), (20, 21)]), fill=c("red_dark"))
    cv.poly(P([(20, 7), (28, 5), (36, 9), (42, 8), (39, 13), (32, 15), (26, 17), (20, 16)]), fill=c("red"))
    cv.poly(P([(22, 9), (28, 7.5), (33, 10), (27, 12), (22, 12)]), fill=mix("red", "orange", 0.5))
    cv.ellipse(S(16.5, 3.5, 20.5, 7.5), fill=c("yellow"))
    return cv.result()


def obj_probe_safe() -> Image.Image:
    cv = Canvas()
    cv.shadow((19, 36, 32, 42), alpha=110, blur=1)
    cv.ellipse((18, 35, 30, 41), fill=c("ground_dark"))
    cv.rect((22, 12, 26, 39), fill=c("white"), r=1.3)
    cv.line([(23, 14), (23, 37)], c("cream"), 0.6)
    cv.poly([(26, 14), (35, 12), (32, 16), (36, 20), (26, 19)], fill=c("grass"))
    cv.poly([(26, 14), (35, 12), (32, 15.5), (26, 16.5)], fill=c("grass_light"))
    return cv.result()


def obj_tree() -> Image.Image:
    cv = Canvas()
    cv.shadow((6, 14, 47, 48), alpha=130, blur=2.5)
    rnd = random.Random(600)
    blobs = [(24, 24, 18), (14, 20, 10), (33, 18, 10), (17, 32, 10), (32, 32, 10), (24, 13, 9)]
    for x, y, r in blobs:
        cv.ellipse((x - r, y - r, x + r, y + r), fill=c("olive_dark"))
    for x, y, r in blobs:
        cv.ellipse((x - r * 0.85 - 1, y - r * 0.85 - 1, x + r * 0.7 - 1, y + r * 0.7 - 1), fill=c("olive"))
    for x, y, r in blobs:
        cv.ellipse((x - r * 0.55 - 2, y - r * 0.55 - 2, x + r * 0.2 - 2, y + r * 0.2 - 2), fill=c("olive_light", 200))
    for _ in range(12):
        x, y = rnd.uniform(10, 38), rnd.uniform(10, 38)
        cv.ellipse((x - 1.2, y - 1, x + 1.2, y + 1), fill=c("olive_dark", 160))
    return cv.result()


def explosion(frame: int) -> Image.Image:
    cv = Canvas()
    rnd = random.Random(700 + frame)
    if frame == 0:
        cv.glow((10, 10, 38, 38), c("yellow", 230), blur=2.5)
        cv.ellipse((17, 17, 31, 31), fill=c("white"))
    elif frame == 1:
        cv.glow((2, 2, 46, 46), c("orange", 230), blur=3)
        radial(cv, (8, 8, 40, 40), "white", "yellow", focus=(0, 0))
        for _ in range(10):
            a = rnd.uniform(0, 2 * math.pi)
            cv.line([(24 + 14 * math.cos(a), 24 + 14 * math.sin(a)),
                     (24 + 22 * math.cos(a), 24 + 22 * math.sin(a))], c("yellow"), 1.2)
    elif frame == 2:
        cv.glow((0, 0, 48, 48), c("red", 200), blur=3)
        radial(cv, (4, 4, 44, 44), "yellow", "red", focus=(0, 0))
        for _ in range(8):
            a, r = rnd.uniform(0, 2 * math.pi), rnd.uniform(4, 7)
            x, y = 24 + 14 * math.cos(a), 24 + 14 * math.sin(a)
            cv.ellipse((x - r, y - r, x + r, y + r), fill=c("asphalt_light", 200))
    else:
        for _ in range(9):
            a, r = rnd.uniform(0, 2 * math.pi), rnd.uniform(6, 10)
            x, y = 24 + rnd.uniform(6, 14) * math.cos(a), 24 + rnd.uniform(6, 14) * math.sin(a)
            cv.ellipse((x - r, y - r, x + r, y + r), fill=c("stone_dark", 170))
            cv.ellipse((x - r * 0.7 - 1, y - r * 0.7 - 1, x + r * 0.3, y + r * 0.3), fill=c("stone", 120))
        cv.img = blur_rgba(cv.img, 0.8 * SS)
    return cv.result()


# ---------------------------------------------------------------- люди ----

def person(cv: Canvas, facing: str, step: int, look: dict) -> None:
    """Человек, вид сверху в три четверти. step: 0 — стоит, 1 и 2 — шаги."""
    bob = -0.8 if step else 0.0
    side = facing in ("left", "right")
    cv.shadow((13, 39, 35, 46), alpha=120, blur=1.3)
    lift = {0: (0, 0), 1: (-2.2, 1.5), 2: (1.5, -2.2)}[step]
    if side:
        for lx, dy in ((20.5, lift[0]), (25.5, lift[1])):
            sw = dy * 0.9
            cv.rect((lx + sw - 2.4, 32 + bob, lx + sw + 2.4, 43 + dy * 0.3), fill=c(look["legs"]), r=2)
            cv.rect((lx + sw - 2.8, 40.5 + dy * 0.3, lx + sw + 3.4, 44.5 + dy * 0.3), fill=c(look["boots"]), r=2)
    else:
        for lx, dy in ((19.5, lift[0]), (28.5, lift[1])):
            cv.rect((lx - 3, 32 + bob, lx + 3, 42.5 + dy), fill=c(look["legs"]), r=2.2)
            cv.rect((lx - 3.3, 39.5 + dy, lx + 3.3, 44 + dy), fill=c(look["boots"]), r=2)
    body = (16.5, 20 + bob, 30.5, 35 + bob) if side else (15, 20 + bob, 33, 35 + bob)
    cv.rect((body[0] - 0.6, body[1] - 0.6, body[2] + 0.6, body[3] + 0.8), fill=c("outline"), r=5)
    cv.rect(body, fill=c(look["shirt"]), r=4.5)
    cv.rect((body[0] + 1.2, body[1] + 1, body[2] - 2.5, body[1] + 5), fill=c(look["shirt_light"], 170), r=3)
    if look.get("vest"):
        cv.rect((body[0] + 1, body[1] + 6.5, body[2] - 1, body[1] + 9.5), fill=c("yellow"), r=1)
    if look.get("backpack") and facing == "up":
        cv.rect((18, 22 + bob, 30, 33 + bob), fill=c("olive_dark"), r=3)
        cv.rect((19, 23 + bob, 29, 26 + bob), fill=c("olive"), r=2)
    if side:
        hx = 14.5 if facing == "left" else 33.5
        cv.ellipse((hx - 2.6, 28 + bob, hx + 2.6, 33 + bob), fill=c("skin_dark"))
        cv.ellipse((hx - 2.0, 28.2 + bob, hx + 2.0, 32 + bob), fill=c("skin"))
    else:
        for hx in (13.5, 34.5):
            cv.rect((hx - 2.6, 22 + bob, hx + 2.6, 31 + bob), fill=c(look["shirt"]), r=2.4)
            cv.ellipse((hx - 2.5, 29 + bob, hx + 2.5, 34 + bob), fill=c("skin"))
    hy = 4 + bob
    hat = look.get("hat")
    cv.ellipse((14, hy + 1, 34, hy + 21), fill=c("outline"))
    if hat in ("hair", "kerchief"):  # волосы или платок — под лицом
        cv.ellipse((14.6, hy + 0.5, 33.4, hy + 20.4), fill=c(look["hair"]))
        if hat == "kerchief":
            cv.ellipse((17, hy + 2, 24, hy + 5.5), fill=c("white", 160))
            if facing == "down":
                cv.poly([(22, hy + 19), (26, hy + 19), (24, hy + 23)], fill=c(look["hair"]))
    if facing != "up":
        fx = {"down": 0, "left": -1.5, "right": 1.5}[facing]
        top = hy + (7 if hat in ("hair", "kerchief") else 2)
        cv.ellipse((14.9 + fx * 0.5, top, 33.1 + fx * 0.5, hy + 20.3), fill=c("skin"))
        ey = hy + 13
        eyes = (20, 28) if facing == "down" else ((18,) if facing == "left" else (30,))
        for ex in eyes:
            cv.ellipse((ex - 1.2, ey - 1.5, ex + 1.2, ey + 1.5), fill=c("outline"))
            cv.ellipse((ex - 0.6, ey - 1.1, ex + 0.2, ey - 0.2), fill=c("white"))
        if facing == "down":
            cv.line([(22.5, hy + 17), (25.5, hy + 17)], c("skin_dark"), 0.7)
    elif hat not in ("hair", "kerchief"):
        cv.ellipse((15, hy + 2, 33, hy + 20), fill=c("skin_dark"))
    if hat == "helmet":
        cv.ellipse((13, hy - 1.5, 35, hy + 13.5), fill=c("outline"))
        radial(cv, (14, hy - 1, 34, hy + 12.5), "blue_light", "blue_dark")
        cv.rect((13, hy + 8, 35, hy + 11), fill=c("blue_dark"), r=1.5)
        if facing != "up":
            vx0, vx1 = {"down": (16, 32), "left": (13.5, 26), "right": (22, 34.5)}[facing]
            cv.rect((vx0, hy + 10.5, vx1, hy + 16.5), fill=c("visor", 55), r=2.5)
            cv.line([(vx0 + 1.5, hy + 11.6), (vx0 + 5, hy + 11.6)], c("white", 200), 0.7)
        cv.ellipse((17, hy + 1, 22, hy + 4), fill=c("white", 140))
    if look.get("detector"):
        if facing == "down":
            cv.line([(35, 32 + bob), (39, 43)], c("stone_dark"), 1.4)
            cv.shadow((34, 43, 46, 47), alpha=90, blur=0.6)
            cv.ellipse((33.5, 40.5, 45.5, 46), fill=c("outline"))
            cv.ellipse((34.3, 40.8, 44.7, 45), fill=c("stone"))
            cv.ellipse((36, 41.3, 41, 43), fill=c("stone_light"))
        elif side:
            sgn = -1 if facing == "left" else 1
            cv.line([(24 + sgn * 9.5, 31 + bob), (24 + sgn * 18, 41)], c("stone_dark"), 1.4)
            dx = 24 + sgn * 18.5
            cv.shadow((dx - 6, 41, dx + 6, 46), alpha=90, blur=0.6)
            cv.ellipse((dx - 5.5, 38.5, dx + 5.5, 44), fill=c("outline"))
            cv.ellipse((dx - 4.8, 38.8, dx + 4.8, 43), fill=c("stone"))
            cv.ellipse((dx - 3, 39.3, dx + 1, 41), fill=c("stone_light"))


SAPPER = dict(legs="olive", boots="wood_dark", shirt="blue_dark", shirt_light="blue",
              vest=True, hat="helmet", detector=True, backpack=True, hair="wood_dark")
VILLAGERS = {
    "a": dict(legs="asphalt_light", boots="outline", shirt="red", shirt_light="orange", hat="hair", hair="wood_dark"),
    "b": dict(legs="olive_dark", boots="wood_dark", shirt="blue", shirt_light="blue_light", hat="kerchief", hair="cream"),
}


def sapper_frames() -> None:
    for facing in ("down", "up", "left", "right"):
        for step in range(3):
            cv = Canvas()
            person(cv, facing, step, SAPPER)
            save(f"sapper/sapper_{facing}_{step}", cv.result())


def villager_frames() -> None:
    for name, look in VILLAGERS.items():
        for step in range(2):
            cv = Canvas()
            person(cv, "down", step, look)
            save(f"characters/villager_{name}_{step}", cv.result())


def dog(step: int) -> Image.Image:
    """Пёс смотрит вправо."""
    cv = Canvas()
    cv.shadow((8, 37, 42, 45), alpha=120, blur=1.3)
    legs = [(14, 1), (19, 0), (30, 1), (35, 0)] if step == 0 else [(12, 0), (20, 1), (28, 1), (36, 0)]
    for lx, back in legs:
        cv.rect((lx - 2, 31, lx + 2, 41.5), fill=c("fur_dark" if back else "fur"), r=1.8)
        cv.ellipse((lx - 2.4, 39.5, lx + 2.8, 42.5), fill=c("fur_dark"))
    cv.line([(10, 27), (5, 20), (5.5, 15)], c("fur_dark"), 2.6)
    cv.ellipse((8, 22, 40, 36), fill=c("outline"))
    radial(cv, (9, 22.5, 39, 35), "fur_light", "fur")
    cv.ellipse((15, 28.5, 28, 35), fill=c("fur_light", 200))
    cv.ellipse((30, 11, 47, 27), fill=c("outline"))
    radial(cv, (30.8, 11.5, 46.2, 26.2), "fur_light", "fur")
    cv.ellipse((39, 18, 48, 25), fill=c("fur_light"))
    cv.ellipse((45, 18.5, 48.5, 21.5), fill=c("outline"))
    cv.ellipse((31, 12, 37, 22), fill=c("fur_dark"))  # висячее ухо
    cv.ellipse((38.5, 15, 41.5, 18.5), fill=c("outline"))
    cv.ellipse((39.3, 15.5, 40.3, 16.6), fill=c("white"))
    cv.rect((29, 24, 36, 26.5), fill=c("red"), r=1)
    return cv.result()


def dog_frames() -> None:
    for i in range(2):
        img = dog(i)
        save(f"characters/dog_right_{i}", img)
        save(f"characters/dog_left_{i}", img.transpose(Image.FLIP_LEFT_RIGHT))


# ---------------------------------------------------------------- цифры ----
DIGIT_COLORS = {1: "blue_light", 2: "grass_light", 3: "yellow", 4: "orange",
                5: "red", 6: "red", 7: "red", 8: "red"}


def digit_image(text: str, color, size_px: int, box: int, stroke: float = 3.0, dy: float = 0) -> Image.Image:
    cv = Canvas(box)
    font = ImageFont.truetype(FONT_BOLD, size_px * SS)
    d = cv.d
    cx, cy = box * SS / 2, box * SS / 2 + dy * SS
    if stroke:
        d.text((cx + SS, cy + 1.5 * SS), text, font=font, anchor="mm", fill=(0, 0, 0, 90),
               stroke_width=int(stroke * SS), stroke_fill=(0, 0, 0, 90))
    d.text((cx, cy), text, font=font, anchor="mm", fill=color,
           stroke_width=int(stroke * SS), stroke_fill=c("outline"))
    return cv.result()


def reading_sprites() -> None:
    for n in range(9):
        if n == 0:  # ноль — точка «вокруг чисто»
            cv = Canvas()
            cv.ellipse((21, 21, 27, 27), fill=c("outline", 200))
            cv.ellipse((22.3, 22.3, 25.7, 25.7), fill=c("cream"))
            img = cv.result()
        else:
            img = digit_image(str(n), c(DIGIT_COLORS[n]), 24, TILE, stroke=2.2)
        save(f"readings/reading_{n}", img)


def detector_bubble() -> None:
    cv = Canvas(HUD)
    cv.shadow((4, 6, 30, 30), alpha=80, blur=1)
    cv.rect((2, 2, 30, 24), fill=c("outline"), r=7)
    cv.poly([(12, 23), (20, 23), (16, 30)], fill=c("outline"))
    cv.rect((3.2, 3.2, 28.8, 22.8), fill=c("cream"), r=6)
    cv.poly([(13.5, 22), (18.5, 22), (16, 27.5)], fill=c("cream"))
    cv.rect((5, 4.5, 20, 8), fill=c("white", 200), r=2)
    save("hud/detector_bubble", cv.result())


# ------------------------------------------------------------------ HUD ----

def hud_icons() -> None:
    def plate(full: bool) -> Image.Image:
        cv = Canvas(HUD)
        shape = [(4, 3), (28, 3), (28, 17), (16, 30), (4, 17)]
        cv.poly([(x + 0.8, y + 1.2) for x, y in shape], fill=(0, 0, 0, 90))
        cv.poly(shape, fill=c("outline"))
        cv.poly([(5.5, 4.5), (26.5, 4.5), (26.5, 16.5), (16, 28), (5.5, 16.5)], fill=c("blue" if full else "fog"))
        cv.poly([(5.5, 4.5), (16, 4.5), (16, 28), (5.5, 16.5)], fill=c("blue_light" if full else "fog_light", 150))
        if full:
            cv.rect((9, 10, 23, 13), fill=c("yellow"), r=1)
        return cv.result()

    save("hud/armor_full", plate(True))
    save("hud/armor_empty", plate(False))
    save("hud/flag", obj_flag(HUD))

    cv = Canvas(HUD)
    cv.line([(7, 26), (12, 21)], c("outline"), 4.5)
    cv.line([(7, 26), (12, 21)], c("wood"), 3)
    cv.line([(12, 21), (27, 6)], c("outline"), 2.2)
    cv.line([(12, 21), (27, 6)], c("stone_light"), 1.2)
    save("hud/probe", cv.result())

    cv = Canvas(HUD)
    cv.ellipse((3, 4, 29, 30), fill=c("outline"))
    radial(cv, (4.5, 5.5, 27.5, 28.5), "white", "cream")
    cv.line([(16, 17), (16, 9)], c("outline"), 1.6)
    cv.line([(16, 17), (21, 19)], c("outline"), 1.6)
    cv.ellipse((14.8, 15.8, 17.2, 18.2), fill=c("red"))
    cv.rect((14, 1, 18, 4), fill=c("outline"), r=1)
    save("hud/clock", cv.result())

    save("hud/mine", obj_landmine().resize((HUD * SS, HUD * SS), Image.LANCZOS))

    cv = Canvas(HUD)
    cv.line([(8, 5), (20, 21)], c("outline"), 2.4)
    cv.line([(8, 5), (20, 21)], c("stone_dark"), 1.2)
    cv.rect((5, 3, 11, 9), fill=c("yellow"), r=1.5, outline=c("outline"), width=1)
    cv.ellipse((12, 19, 30, 28), fill=c("outline"))
    cv.ellipse((13.2, 19.6, 28.8, 26.6), fill=c("stone"))
    cv.ellipse((15, 20.5, 23, 23), fill=c("stone_light"))
    save("hud/detector", cv.result())

    def star(full: bool) -> Image.Image:
        cv = Canvas(HUD)
        pts = []
        for i in range(10):
            a = -math.pi / 2 + i * math.pi / 5
            r = 14 if i % 2 == 0 else 6.2
            pts.append((16 + r * math.cos(a), 17 + r * math.sin(a)))
        cv.poly([(x + 0.8, y + 1.2) for x, y in pts], fill=(0, 0, 0, 90))
        cv.poly(pts, fill=c("outline"))
        inner = [(16 + (x - 16) * 0.86, 17 + (y - 17) * 0.86) for x, y in pts]
        cv.poly(inner, fill=c("yellow" if full else "fog"))
        cv.poly([inner[9], inner[0], inner[1], (16, 17)], fill=c("white" if full else "fog_light", 150))
        cv.poly([inner[5], inner[6], inner[7], (16, 17)], fill=c("orange" if full else "fog_deep", 160))
        return cv.result()

    save("hud/star_full", star(True))
    save("hud/star_empty", star(False))

    cv = Canvas(HUD)
    cv.rect((2, 4, 30, 30), fill=c("outline"), r=5)
    cv.rect((3, 5, 29, 28.5), fill=c("stone"), r=4)
    cv.rect((4, 5.5, 28, 24.5), fill=c("cream"), r=3.5)
    cv.rect((5, 6.5, 20, 9), fill=c("white", 200), r=1.5)
    save("hud/keycap", cv.result())


# --------------------------------------------------------------- экраны ----

def village_scene(alive: bool) -> Image.Image:
    """Фон меню (деревня в тумане) и финала (ожившая деревня), 960×540."""
    w, h, k = 960, 540, 2
    W, H = w * k, h * k
    img = Image.new("RGBA", (W, H))
    d = ImageDraw.Draw(img)
    rnd = random.Random(7)
    top, bot = ((92, 156, 214), (196, 226, 240)) if alive else ((24, 30, 48), (78, 84, 104))
    for y in range(H):
        t = min(y / (H * 0.6), 1)
        d.line((0, y, W, y), fill=tuple(int(top[i] + (bot[i] - top[i]) * t) for i in range(3)) + (255,))
    if alive:
        sun = Image.new("RGBA", img.size, (0, 0, 0, 0))
        ImageDraw.Draw(sun).ellipse((1500, 60, 1720, 280), fill=(255, 240, 180, 255))
        img = Image.alpha_composite(img, sun.filter(ImageFilter.GaussianBlur(40)))
        ImageDraw.Draw(img).ellipse((1550, 110, 1670, 230), fill=(255, 250, 225, 255))
        for cx, cy, s in [(300, 150, 1.0), (1100, 110, 1.3), (700, 220, 0.8)]:
            cl = Image.new("RGBA", img.size, (0, 0, 0, 0))
            cd = ImageDraw.Draw(cl)
            for dx, dy, r in [(-70, 10, 50), (0, -10, 70), (80, 10, 55), (20, 30, 60)]:
                cd.ellipse((cx + (dx - r) * s, cy + (dy - r) * s, cx + (dx + r) * s, cy + (dy + r) * s),
                           fill=(255, 255, 255, 220))
            img = Image.alpha_composite(img, cl.filter(ImageFilter.GaussianBlur(6)))

    def hills(y0, amp, col, seed, blur=0):
        layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
        ph = random.Random(seed).uniform(0, 6)
        pts = [(x, y0 + amp * math.sin(x * 0.004 + ph) + amp * 0.4 * math.sin(x * 0.011 + ph * 2))
               for x in range(0, W + 20, 20)]
        ImageDraw.Draw(layer).polygon(pts + [(W, H), (0, H)], fill=col)
        return layer.filter(ImageFilter.GaussianBlur(blur)) if blur else layer

    img = Image.alpha_composite(img, hills(560, 30, (64, 110, 70, 255) if alive else (48, 54, 70, 255), 1, 3))
    img = Image.alpha_composite(img, hills(610, 20, (70, 120, 60, 255) if alive else (56, 60, 72, 255), 2, 1))
    d = ImageDraw.Draw(img)
    horizon = 640
    house_w, roof_c, win_c = ((239, 232, 213), (160, 52, 44), (245, 201, 69)) if alive else \
        ((96, 98, 110), (62, 60, 70), (30, 30, 40))
    shade = lambda col, f: tuple(int(v * f) for v in col) + (255,)
    for hx, hw, hh in [(180, 170, 110), (440, 140, 95), (870, 200, 125), (1180, 150, 100), (1530, 180, 115)]:
        y_top = horizon - hh
        if alive:
            d.rectangle((hx + hw - 45, y_top - 60, hx + hw - 25, y_top), fill=shade(roof_c, 0.9))
        d.rectangle((hx, y_top, hx + hw, horizon + 10), fill=house_w + (255,))
        d.rectangle((hx + hw * 0.6, y_top, hx + hw, horizon + 10), fill=shade(house_w, 0.85))
        d.polygon([(hx - 20, y_top + 4), (hx + hw / 2, y_top - 70), (hx + hw + 20, y_top + 4)], fill=roof_c + (255,))
        d.polygon([(hx + hw / 2, y_top - 70), (hx + hw + 20, y_top + 4), (hx + hw / 2, y_top + 4)], fill=shade(roof_c, 0.8))
        for wx in (hx + 25, hx + hw - 55):
            d.rectangle((wx, y_top + 30, wx + 30, y_top + 62), fill=(40, 36, 40, 255))
            d.rectangle((wx + 3, y_top + 33, wx + 27, y_top + 59), fill=win_c + (255,))
            d.line((wx + 15, y_top + 33, wx + 15, y_top + 59), fill=(40, 36, 40, 255), width=3)
        if alive:  # дым из трубы
            sm = Image.new("RGBA", img.size, (0, 0, 0, 0))
            smd = ImageDraw.Draw(sm)
            for i in range(5):
                r = 12 + i * 5
                x0, y0 = hx + hw - 35 + i * 12, y_top - 80 - i * 30
                smd.ellipse((x0 - r, y0 - r, x0 + r, y0 + r), fill=(240, 240, 240, 150 - i * 25))
            img = Image.alpha_composite(img, sm.filter(ImageFilter.GaussianBlur(5)))
            d = ImageDraw.Draw(img)
    d.rectangle((700, horizon - 230, 724, horizon), fill=roof_c + (255,))  # водонапорная башня
    d.rectangle((660, horizon - 290, 764, horizon - 225), fill=house_w + (255,))
    d.polygon([(650, horizon - 290), (712, horizon - 340), (774, horizon - 290)], fill=roof_c + (255,))
    fc = ((79, 154, 60), (53, 107, 44), (124, 197, 86)) if alive else ((107, 97, 82), (79, 71, 61), (135, 123, 103))
    field = Image.new("RGBA", img.size, (0, 0, 0, 0))
    fd = ImageDraw.Draw(field)
    fd.rectangle((0, horizon, W, H), fill=fc[0] + (255,))
    for _ in range(2500):
        y = rnd.uniform(horizon, H)
        sc = 0.3 + 1.7 * (y - horizon) / (H - horizon)
        x = rnd.uniform(0, W)
        if alive:
            fd.line((x, y, x + rnd.uniform(-3, 3) * sc, y - 8 * sc), fill=rnd.choice(fc[1:]) + (255,),
                    width=max(1, int(2 * sc)))
        else:
            r = rnd.uniform(1, 4) * sc
            fd.ellipse((x - r, y - r * 0.6, x + r, y + r * 0.6), fill=rnd.choice(fc[1:]) + (200,))
    img = Image.alpha_composite(img, field)
    d = ImageDraw.Draw(img)
    d.polygon([(800, H), (1120, H), (985, horizon), (935, horizon)],
              fill=(180, 160, 130, 255) if alive else (60, 62, 68, 255))
    for px in range(20, W, 110):  # забор
        d.rectangle((px, 820, px + 14, 930), fill=(86, 54, 31, 255))
        d.rectangle((px + 2, 820, px + 6, 925), fill=(139, 90, 51, 255))
    d.rectangle((0, 845, W, 857), fill=(86, 54, 31, 255))
    d.rectangle((0, 845, W, 849), fill=(139, 90, 51, 255))
    if not alive:
        for px in (290, 1420):  # таблички «Мины!»
            d.polygon([(px, 780), (px + 90, 780), (px + 45, 860)], fill=(30, 29, 41, 255))
            d.polygon([(px + 8, 785), (px + 82, 785), (px + 45, 850)], fill=c("red"))
            d.rectangle((px + 40, 795, px + 50, 825), fill=c("white"))
            d.ellipse((px + 40, 832, px + 50, 842), fill=c("white"))
        for fy, alpha, bl in [(540, 140, 40), (700, 170, 30), (980, 130, 40)]:
            fog = Image.new("RGBA", img.size, (0, 0, 0, 0))
            fgd = ImageDraw.Draw(fog)
            for _ in range(14):
                x = rnd.uniform(-200, W)
                fgd.ellipse((x, fy - 40, x + rnd.uniform(400, 800), fy + 60), fill=(120, 136, 170, alpha))
            img = Image.alpha_composite(img, fog.filter(ImageFilter.GaussianBlur(bl)))
    else:
        for i, (vx, vy, sz) in enumerate([(930, 820, 130), (975, 720, 95), (945, 650, 70)]):
            v = SAVED[f"characters/villager_{'a' if i % 2 == 0 else 'b'}_0"].resize((sz, sz), Image.LANCZOS)
            img.alpha_composite(v, (vx, vy))
    return img.resize((w, h), Image.LANCZOS)


def note_paper() -> Image.Image:
    w, h = 320, 192
    cv = Image.new("RGBA", (w * 2, h * 2), (0, 0, 0, 0))
    sh = Image.new("RGBA", cv.size, (0, 0, 0, 0))
    ImageDraw.Draw(sh).rounded_rectangle((14, 18, w * 2 - 6, h * 2 - 4), 10, fill=(0, 0, 0, 120))
    cv = Image.alpha_composite(cv, sh.filter(ImageFilter.GaussianBlur(6)))
    d = ImageDraw.Draw(cv)
    d.rounded_rectangle((8, 8, w * 2 - 14, h * 2 - 14), 8, fill=c("cream"))
    for y in range(60, h * 2 - 20, 34):
        d.line((24, y, w * 2 - 30, y), fill=(190, 200, 215, 255), width=2)
    d.line((70, 16, 70, h * 2 - 22), fill=(222, 150, 140, 255), width=2)
    d.rectangle((w - 50, 0, w + 50, 26), fill=(230, 222, 190, 200))
    return cv.resize((w, h), Image.LANCZOS)


FINAL_THEME = "golden"


def make_person(look: dict, facing: str, step: int) -> Image.Image:
    cv = Canvas()
    person(cv, facing, step, look)
    return cv.result()


def screens() -> None:
    from final_scene import THEMES, final_scene
    save("screens/menu_background", village_scene(False))
    save("screens/final_background", final_scene(FINAL_THEME, SAVED, make_person))
    if "--themes" in sys.argv:  # все варианты гаммы финала — для сравнения
        for name in THEMES:
            final_scene(name, SAVED, make_person).save(PREVIEW / f"final_{name}.png")
    save("screens/note_paper", note_paper())


def app_icon() -> None:
    big = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    big.alpha_composite(obj_landmine().resize((256, 256), Image.LANCZOS), (0, 20))
    big.alpha_composite(obj_flag().resize((200, 200), Image.LANCZOS), (60, -10))
    icon = pixelize(big, (32, 32)).resize((256, 256), Image.NEAREST)
    icon.save(OUT.parent / "app.ico", sizes=[(16, 16), (32, 32), (48, 48), (64, 64), (256, 256)])
    icon.resize((128, 128), Image.NEAREST).save(PREVIEW / "app_icon.png")


# -------------------------------------------------------------- превью ----

def contact_sheet() -> None:
    zoom, pad, cols = 1, 10, 12
    cell = CELL * zoom + pad
    rows = []
    for g in ("tiles", "objects", "sapper", "characters", "readings", "hud"):
        names = [n for n in SAVED if n.startswith(g + "/")]
        rows += [names[i:i + cols] for i in range(0, len(names), cols)]
    sheet = Image.new("RGBA", (cols * cell + pad, len(rows) * cell + pad), c("fog_deep"))
    bg = Image.new("RGBA", (CELL * zoom, CELL * zoom), (52, 58, 72, 255))
    for r, names in enumerate(rows):
        for i, n in enumerate(names):
            spr = SAVED[n]
            s = spr.resize((spr.width * zoom, spr.height * zoom), Image.NEAREST)
            x, y = pad + i * cell, pad + r * cell
            sheet.alpha_composite(bg, (x, y))
            sheet.alpha_composite(s, (x + (CELL * zoom - s.width) // 2, y + (CELL * zoom - s.height) // 2))
    sheet.save(PREVIEW / "sprite_sheet_preview.png")


def palette_preview() -> None:
    sw, cols = 24, 16
    rows = math.ceil(len(PIXEL_PALETTE) / cols)
    img = Image.new("RGBA", (cols * sw, rows * sw), c("outline"))
    d = ImageDraw.Draw(img)
    for i, rgb in enumerate(PIXEL_PALETTE):
        x, y = (i % cols) * sw, (i // cols) * sw
        d.rectangle((x + 2, y + 2, x + sw - 3, y + sw - 3), fill=tuple(int(v) for v in rgb) + (255,))
    img.save(PREVIEW / "palette.png")


MOCK_MAP = [
    "SSAAAA........",
    "SSAAAA..L.....",
    "GGGGG........E",
    "GGGGG...SS...E",
    "SGGGG..L......",
    "SSGGG.........",
    "SS.GG.....BB..",
    "SS..G.....BB..",
    "AA..X.........",
    "AAAA..........",
]


# Пиксельный шрифт 5×7 для цифр HUD (рисуется в логических пикселях).
GLYPHS = {
    "0": ["01110", "10001", "10011", "10101", "11001", "10001", "01110"],
    "1": ["00100", "01100", "00100", "00100", "00100", "00100", "01110"],
    "2": ["01110", "10001", "00001", "00110", "01000", "10000", "11111"],
    "3": ["11110", "00001", "00001", "01110", "00001", "00001", "11110"],
    "4": ["00010", "00110", "01010", "10010", "11111", "00010", "00010"],
    "5": ["11111", "10000", "11110", "00001", "00001", "10001", "01110"],
    "6": ["00110", "01000", "10000", "11110", "10001", "10001", "01110"],
    "7": ["11111", "00001", "00010", "00100", "01000", "01000", "01000"],
    "8": ["01110", "10001", "10001", "01110", "10001", "10001", "01110"],
    "9": ["01110", "10001", "10001", "01111", "00001", "00010", "01100"],
    ":": ["0", "1", "1", "0", "1", "1", "0"],
}


def pixel_text(text: str, color: str, outlined: bool = True) -> Image.Image:
    """Текст пиксельным шрифтом с контуром, уже увеличенный ×PIX."""
    w = sum(len(GLYPHS[ch][0]) + 1 for ch in text) + 1
    img = Image.new("RGBA", (w, 9), (0, 0, 0, 0))
    x = 1
    pts = []
    for ch in text:
        g = GLYPHS[ch]
        pts += [(x + gx, 1 + gy) for gy, row in enumerate(g) for gx, v in enumerate(row) if v == "1"]
        x += len(g[0]) + 1
    for px, py in pts if outlined else []:
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                img.putpixel((px + dx, py + dy), c("outline"))
    for px, py in pts:
        img.putpixel((px, py), c(color))
    return img.resize((img.width * PIX, img.height * PIX), Image.NEAREST)


BAYER4 = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]], dtype=np.float32) / 16


def pixel_fog(alpha_cells: np.ndarray, color: str) -> Image.Image:
    """Туман: прозрачность по клеткам → плавно на логические пиксели →
    4 уровня с упорядоченным дизерингом → ×PIX. Так же его можно строить в игре."""
    rows, cols = alpha_cells.shape
    small = Image.fromarray(alpha_cells).resize((cols * LOGICAL, rows * LOGICAL), Image.BILINEAR)
    a = np.asarray(small, dtype=np.float32) / 255.0
    levels = 4
    th = np.tile(BAYER4, (rows * LOGICAL // 4, cols * LOGICAL // 4))
    q = np.floor(a * levels + th) / levels
    q = np.clip(q, 0, 1) * 0.94
    rgba = np.zeros((rows * LOGICAL, cols * LOGICAL, 4), dtype=np.uint8)
    rgba[..., :3] = c(color)[:3]
    rgba[..., 3] = (q * 255).astype(np.uint8)
    img = Image.fromarray(rgba, "RGBA")
    return img.resize((img.width * PIX, img.height * PIX), Image.NEAREST)


def mockup() -> None:
    """Склейка экрана игры в том порядке слоёв, в котором его рисуют рендереры."""
    cols, rows = len(MOCK_MAP[0]), len(MOCK_MAP)
    hud_h, W, H = 56, cols * CELL, rows * CELL
    scene = Image.new("RGBA", (W, H + hud_h), c("outline"))
    oy = hud_h
    terrain = {"S": "tiles/stone", "A": "tiles/asphalt", "B": "tiles/boardwalk",
               "L": "tiles/loose_ground", "E": "tiles/exit", "X": "tiles/crater"}
    for y, row in enumerate(MOCK_MAP):
        for x, ch in enumerate(row):
            v = (x * 7 + y * 13) % 3
            name = {".": f"tiles/ground_{v}", "G": f"tiles/grass_{v}"}.get(ch) or terrain[ch]
            scene.alpha_composite(SAVED[name], (x * CELL, oy + y * CELL))

    def place(name, x, y, dx=0, dy=0):
        scene.alpha_composite(SAVED[name], (x * CELL + dx, oy + y * CELL + dy))

    place("objects/flag", 7, 6)
    place("objects/landmine_defused", 4, 8)
    place("objects/probe_safe", 5, 4)
    place("objects/tripwire_post", 7, 2)
    place("objects/tripwire_h", 8, 2)
    place("objects/tree", 11, 7)
    sx, sy = 5, 3
    place("characters/dog_right_0", 4, 2)
    place("sapper/sapper_right_1", sx, sy)

    visible = {(sx + dx, sy + dy) for dx in (-1, 0, 1) for dy in (-1, 0, 1)}
    beam = {(sx + i, sy + j) for i in range(1, 5) for j in (-1, 0, 1) if abs(j) <= i // 2}
    trail = {(1, 2): 0, (2, 2): 1, (3, 2): 1, (4, 3): 2, (4, 4): 1, (3, 5): 1, (4, 6): 2,
             (4, 7): 1, (2, 3): 0, (3, 4): 0}
    remembered = set(trail) | {(x, y) for y, r in enumerate(MOCK_MAP) for x, ch in enumerate(r) if ch == "G"}
    alpha = np.full((rows, cols), 255, dtype=np.uint8)
    for (x, y) in remembered:
        alpha[y, x] = 160
    for (x, y) in beam:
        alpha[y, x] = 50 if max(abs(x - sx), abs(y - sy)) >= 3 else 0
    for (x, y) in visible:
        alpha[y, x] = 0
    scene.alpha_composite(pixel_fog(alpha, "fog_deep"), (0, oy))
    # тёплый луч фонаря: полупрозрачный клин в логических пикселях
    glow = Image.new("RGBA", (W // PIX, H // PIX), (0, 0, 0, 0))
    L = LOGICAL
    cx, cy = (sx + 0.75) * L, (sy + 0.55) * L
    ImageDraw.Draw(glow).polygon([(cx, cy - 3), (cx + 4.25 * L, cy - 1.5 * L),
                                  (cx + 4.25 * L, cy + 1.5 * L), (cx, cy + 3)], fill=(255, 214, 120, 34))
    scene.alpha_composite(glow.resize((W, H), Image.NEAREST), (0, oy))
    for (x, y), n in trail.items():
        place(f"readings/reading_{n}", x, y)
    bubble = SAVED["hud/detector_bubble"].copy()
    digit = pixel_text("2", "outline", outlined=False)
    bubble.alpha_composite(digit, ((bubble.width - digit.width) // 2, 6))
    scene.alpha_composite(bubble, (sx * CELL + 34, oy + sy * CELL - 28))
    # HUD
    hud = Image.new("RGBA", (W // PIX, hud_h // PIX), c("fog_deep"))
    hd = ImageDraw.Draw(hud)
    hd.rectangle((0, hud.height - 1, hud.width, hud.height), fill=c("fog_light"))
    hd.rectangle((0, 0, hud.width, 3), fill=c("fog"))
    scene.alpha_composite(hud.resize((W, hud_h), Image.NEAREST), (0, 0))
    x = 12
    for i in range(3):
        scene.alpha_composite(SAVED["hud/armor_full" if i < 2 else "hud/armor_empty"], (x, 8))
        x += 44
    for icon, value in (("hud/flag", "4"), ("hud/probe", "2"), ("hud/mine", "7"), ("hud/clock", "0:47")):
        x += 26
        scene.alpha_composite(SAVED[icon], (x, 8))
        x += 46
        t = pixel_text(value, "cream")
        scene.alpha_composite(t, (x, 18))
        x += t.width
    scene.save(PREVIEW / "mockup_level1.png")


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
    screens()
    app_icon()
    contact_sheet()
    palette_preview()
    mockup()
    print(f"готово: {len(SAVED)} спрайтов в {OUT}")


if __name__ == "__main__":
    main()
