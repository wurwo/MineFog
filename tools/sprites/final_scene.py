"""Финальный фон: ожившая деревня после разминирования (960×540).

Сцена рисуется в 2 раза крупнее, затем generate_sprites.save() переводит её в пиксели 480×270. Цвета берутся
из темы (THEMES), поэтому одну и ту же сцену можно собрать в разных гаммах.
Персонажи — те же спрайты, что и в игре (функция person из generate_sprites).
"""

from __future__ import annotations

import math
import random
from typing import Callable

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

W, H, K = 960, 540, 2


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
WW, HH = W * K, H * K


def hexc(h: str, a: int = 255) -> tuple[int, int, int, int]:
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3)) + (255,)


THEMES: dict[str, dict] = {
    # Тёплый вечер: золотистый свет, мягкие сиреневые тени.
    "golden": dict(
        sky=["#7088ab", "#c2b4b4", "#f1cc96"], sun="#fff0c8", sun_glow="#ffc978",
        cloud="#fbe8d2", cloud_shade="#cfa9a6",
        hills=["#a39a95", "#8c9a6c", "#77904f"], haze="#efcfa6",
        fields=["#d9b866", "#a7b85f", "#c99f55", "#8fae5a"],
        grass="#7a9446", grass_dark="#566f37", grass_light="#aeb964",
        road="#d0aa7a", road_dark="#a8835c",
        walls=["#efe2c8", "#e8c9a0", "#c9d6d8", "#f0d2bd", "#e6dcc0"],
        roofs=["#b5553f", "#8f5a3c", "#5f7d80", "#a8673f", "#7b4f45"],
        window="#ffd77a", frame="#5a4636", shutters=["#5f8a8b", "#8a5a44", "#6f7f4f"],
        tree_dark="#46683a", tree="#5f8547", tree_light="#8cab5c", trunk="#6b4a33",
        fence="#a98763", fence_dark="#7a5e44", smoke="#f3ece3",
        flowers=["#e8735c", "#f2c45a", "#f3ede0", "#b98ac4", "#e6a0b4"],
        shadow=(70, 40, 90, 80), light=(255, 196, 120, 70), vignette=(90, 50, 60, 90),
    ),
    # Мягкий день: пастель, чуть приглушённая версия прошлого фона.
    "soft_day": dict(
        sky=["#86aecf", "#b4cfe0", "#e4ecee"], sun="#fffbea", sun_glow="#fff1c2",
        cloud="#ffffff", cloud_shade="#d6e0e8",
        hills=["#9fb7b5", "#86a883", "#719a5c"], haze="#e3ebe8",
        fields=["#d7c47c", "#9fbf6a", "#c8b070", "#88b064"],
        grass="#72a050", grass_dark="#557d3e", grass_light="#9cc56e",
        road="#cdb897", road_dark="#ad9878",
        walls=["#f1ead8", "#e9d3b0", "#cddde3", "#f3dccb", "#e5e0cc"],
        roofs=["#bb5b48", "#94654a", "#62858d", "#b0744d", "#80585a"],
        window="#f7d779", frame="#5b4a3d", shutters=["#628f95", "#8f6450", "#73865a"],
        tree_dark="#4c7340", tree="#66924e", tree_light="#94bb68", trunk="#6e4f38",
        fence="#b09170", fence_dark="#81664d", smoke="#f5f5f2",
        flowers=["#e57a68", "#f0cc62", "#ffffff", "#b596d0", "#eba9bd"],
        shadow=(40, 50, 80, 55), light=(255, 245, 220, 20), vignette=(40, 50, 60, 50),
    ),
    # Тихое утро ранней осени: прохладный воздух, охра и оливковая зелень.
    "autumn_morning": dict(
        sky=["#7f9bb3", "#b3c2cc", "#e8dcc6"], sun="#fff6e0", sun_glow="#f6dcae",
        cloud="#f4efe6", cloud_shade="#c9c6c8",
        hills=["#9aa3a2", "#8d987a", "#7f8f5c"], haze="#e6ddcc",
        fields=["#d2ae62", "#b49a58", "#a3a95f", "#c68a4c"],
        grass="#86915a", grass_dark="#636f40", grass_light="#b4b46e",
        road="#c4aa86", road_dark="#a08766",
        walls=["#ece1cb", "#dcc3a0", "#c4cfcf", "#e8cdb8", "#ddd3bb"],
        roofs=["#a24f3c", "#7d5338", "#56717a", "#9a5f3a", "#6c4a44"],
        window="#f9d48a", frame="#55443a", shutters=["#56807f", "#7f533f", "#6a7646"],
        tree_dark="#7d5f32", tree="#b0843c", tree_light="#d9b25a", trunk="#614533",
        fence="#a18466", fence_dark="#735b45", smoke="#efebe6",
        flowers=["#d9684e", "#e9b54c", "#efe6d6", "#a07cb5", "#d98a5a"],
        shadow=(50, 45, 70, 65), light=(255, 225, 180, 26), vignette=(50, 45, 50, 65),
    ),
}


class Scene:
    def __init__(self, theme: dict):
        self.t = theme
        self.img = Image.new("RGBA", (WW, HH))
        self.rnd = random.Random(42)

    @property
    def d(self):
        return ImageDraw.Draw(self.img)

    def col(self, key, a=255):
        return hexc(self.t[key], a)

    def blurred(self, draw_fn: Callable[[ImageDraw.ImageDraw], None], blur: float):
        layer = Image.new("RGBA", self.img.size, (0, 0, 0, 0))
        draw_fn(ImageDraw.Draw(layer))
        self.img = Image.alpha_composite(self.img, blur_rgba(layer, blur) if blur else layer)

    def shadow_ellipse(self, box, blur=6):
        self.blurred(lambda d: d.ellipse(box, fill=self.t["shadow"]), blur)

    # ------------------------------------------------------------ небо ---
    def sky(self):
        stops = [hexc(c) for c in self.t["sky"]]
        d = self.d
        horizon = 600
        for y in range(HH):
            t = min(y / horizon, 1)
            c = lerp(stops[0], stops[1], t * 2) if t < 0.5 else lerp(stops[1], stops[2], (t - 0.5) * 2)
            d.line((0, y, WW, y), fill=c)
        sx, sy = 1540, 230
        self.blurred(lambda d: d.ellipse((sx - 260, sy - 260, sx + 260, sy + 260), fill=self.col("sun_glow", 150)), 90)
        self.blurred(lambda d: d.ellipse((sx - 90, sy - 90, sx + 90, sy + 90), fill=self.col("sun_glow", 220)), 25)
        self.d.ellipse((sx - 58, sy - 58, sx + 58, sy + 58), fill=self.col("sun"))
        for cx, cy, s in [(260, 150, 1.0), (820, 95, 0.8), (1180, 190, 1.2), (560, 300, 0.55), (1800, 90, 0.7)]:
            self.cloud(cx, cy, s)
        for bx, by, s in [(640, 230, 1), (680, 250, 0.8), (720, 220, 0.9), (1300, 330, 0.7), (1330, 345, 0.6)]:
            d = self.d
            d.line([(bx - 12 * s, by - 6 * s), (bx, by), (bx + 12 * s, by - 6 * s)], fill=(70, 70, 80, 200),
                   width=max(2, int(3 * s)), joint="curve")

    def cloud(self, cx, cy, s):
        puffs = [(-90, 20, 55), (-30, -10, 75), (45, -20, 70), (110, 15, 55), (10, 30, 70)]

        def base(d):
            for dx, dy, r in puffs:
                d.ellipse((cx + (dx - r * 0.9) * s, cy + (dy - r * 0.6 + 14) * s, cx + (dx + r * 0.9) * s,
                           cy + (dy + r * 0.9 + 6) * s), fill=self.col("cloud_shade", 230))

        def top(d):
            for dx, dy, r in puffs:
                d.ellipse((cx + (dx - r) * s, cy + (dy - r) * s, cx + (dx + r) * s, cy + (dy + r * 0.8) * s),
                          fill=self.col("cloud", 245))

        self.blurred(base, 4)
        self.blurred(top, 2.5)

    # ------------------------------------------------------- даль -----
    def hill(self, y0, amp, color, seed, blur=0, freq=0.004):
        ph = random.Random(seed).uniform(0, 6)
        pts = [(x, y0 + amp * math.sin(x * freq + ph) + amp * 0.45 * math.sin(x * freq * 2.7 + ph * 2))
               for x in range(-20, WW + 40, 16)]
        self.blurred(lambda d: d.polygon(pts + [(WW, HH), (0, HH)], fill=color), blur)
        return pts

    def far_landscape(self):
        hz = self.col("haze")
        h0 = lerp(hexc(self.t["hills"][0]), hz, 0.35)
        self.hill(520, 35, h0, 1, blur=3)
        # дальние рощи
        for i in range(26):
            x = self.rnd.uniform(0, WW)
            y = 545 + self.rnd.uniform(-12, 12)
            r = self.rnd.uniform(14, 26)
            c = lerp(hexc(self.t["tree_dark"]), hz, 0.5)
            self.d.ellipse((x - r, y - r, x + r, y + r * 0.8), fill=c)
        h1 = lerp(hexc(self.t["hills"][1]), hz, 0.2)
        self.hill(575, 22, h1, 2, blur=1.5)
        # лоскуты полей на склоне
        fields = self.t["fields"]
        for i in range(9):
            x0 = i * 230 - 60 + self.rnd.uniform(-30, 30)
            c = lerp(hexc(fields[i % len(fields)]), hz, 0.25)
            self.d.polygon([(x0, 600), (x0 + 240, 592), (x0 + 270, 630), (x0 - 10, 638)], fill=c)
            for k in range(5):  # борозды
                yy = 604 + k * 6
                self.d.line((x0 + 5, yy, x0 + 250, yy - 3), fill=lerp(c, (0, 0, 0), 0.08), width=2)
        self.hill(632, 10, hexc(self.t["hills"][2]), 3, blur=0.8, freq=0.003)

    # ------------------------------------------------------- деревня ---
    def tree(self, x, y, r, kind="round", fruit=None):
        self.shadow_ellipse((x - r * 1.1, y + r * 0.9, x + r * 1.3, y + r * 1.35), blur=5)
        d = self.d
        d.rectangle((x - r * 0.12, y, x + r * 0.12, y + r * 1.15), fill=self.col("trunk"))
        if kind == "poplar":
            for col, sx, sy in (("tree_dark", 0, 0), ("tree", -0.12, -0.05), ("tree_light", -0.25, -0.15)):
                f = 1 - abs(sx) * 2
                d.ellipse((x - r * 0.45 * f + sx * r, y - r * 2.4 + sy * r, x + r * 0.45 * f + sx * r, y + r * 0.4),
                          fill=self.col(col))
            return
        blobs = [(0, -0.55, 0.75), (-0.5, -0.15, 0.55), (0.5, -0.2, 0.55), (0, 0.05, 0.6), (-0.2, -0.9, 0.45)]
        for key, shrink, off in (("tree_dark", 1.0, 0), ("tree", 0.85, -0.08), ("tree_light", 0.5, -0.22)):
            for bx, by, br in blobs:
                rr = br * r * shrink
                cx, cy = x + bx * r + off * r, y + by * r + off * r
                d.ellipse((cx - rr, cy - rr, cx + rr, cy + rr), fill=self.col(key))
        if fruit:
            rnd = random.Random(int(x))
            for _ in range(9):
                fx, fy = x + rnd.uniform(-0.8, 0.8) * r, y + rnd.uniform(-1.1, 0.3) * r
                d.ellipse((fx - 5, fy - 5, fx + 5, fy + 5), fill=hexc(fruit))
                d.ellipse((fx - 3, fy - 4, fx, fy - 1), fill=(255, 255, 255, 120))

    def house(self, x, ground, w, h, i):
        t = self.t
        wall = hexc(t["walls"][i % len(t["walls"])])
        roof = hexc(t["roofs"][i % len(t["roofs"])])
        shut = hexc(t["shutters"][i % len(t["shutters"])])
        dark = lambda c, f: tuple(int(v * f) for v in c[:3]) + (255,)
        top = ground - h
        self.shadow_ellipse((x - 20, ground - 18, x + w + 60, ground + 22), blur=8)
        d = self.d
        # труба и дым
        chx = x + w * 0.72
        d.rectangle((chx, top - 78, chx + 22, top - 10), fill=dark(roof, 0.75))
        d.rectangle((chx - 3, top - 84, chx + 25, top - 76), fill=dark(roof, 0.6))

        def smoke(dd):
            for k in range(6):
                r = 9 + k * 5
                cx = chx + 11 + math.sin(k * 0.9) * 8 + k * 8
                cy = top - 92 - k * 24
                dd.ellipse((cx - r, cy - r, cx + r, cy + r), fill=self.col("smoke", 140 - k * 22))

        self.blurred(smoke, 5)
        d = self.d
        d.rectangle((x, top, x + w, ground), fill=wall)
        d.rectangle((x + w * 0.62, top, x + w, ground), fill=dark(wall, 0.88))
        d.rectangle((x, ground - 14, x + w, ground), fill=dark(wall, 0.8))  # цоколь
        d.polygon([(x - 22, top + 6), (x + w / 2, top - 78), (x + w + 22, top + 6)], fill=roof)
        d.polygon([(x + w / 2, top - 78), (x + w + 22, top + 6), (x + w / 2, top + 6)], fill=dark(roof, 0.82))
        for k in range(1, 5):  # ряды черепицы
            yy = top - 78 + k * 17
            span = (yy - (top - 78)) / 84
            d.line((x + w / 2 - (w / 2 + 22) * span, yy, x + w / 2 + (w / 2 + 22) * span, yy), fill=dark(roof, 0.7), width=2)
        # окна со ставнями и цветами
        wins = [x + w * 0.16, x + w * 0.58] if w > 150 else [x + w * 0.3]
        for wx in wins:
            wy = top + 34
            d.rectangle((wx - 14, wy, wx - 2, wy + 40), fill=shut)
            d.rectangle((wx + 38, wy, wx + 50, wy + 40), fill=shut)
            d.rectangle((wx, wy, wx + 36, wy + 40), fill=hexc(t["frame"]))
            d.rectangle((wx + 3, wy + 3, wx + 33, wy + 37), fill=hexc(t["window"]))
            d.rectangle((wx + 3, wy + 3, wx + 15, wy + 16), fill=(255, 255, 255, 110))
            d.line((wx + 18, wy + 3, wx + 18, wy + 37), fill=hexc(t["frame"]), width=3)
            d.line((wx + 3, wy + 20, wx + 33, wy + 20), fill=hexc(t["frame"]), width=3)
            d.rectangle((wx - 4, wy + 40, wx + 40, wy + 48), fill=dark(roof, 0.7))  # ящик с цветами
            for k in range(7):
                fx = wx - 1 + k * 6.5
                d.ellipse((fx - 4, wy + 34, fx + 4, wy + 42), fill=hexc(t["flowers"][(k + i) % len(t["flowers"])]))
        # дверь
        if w > 150:
            dx = x + w * 0.42
            d.rectangle((dx, ground - 62, dx + 30, ground), fill=hexc(t["frame"]))
            d.rectangle((dx + 3, ground - 59, dx + 27, ground), fill=dark(shut, 0.9))
            d.ellipse((dx + 20, ground - 32, dx + 24, ground - 28), fill=hexc(t["window"]))

    def water_tower(self, x, ground):
        roof = hexc(self.t["roofs"][0])
        wall = hexc(self.t["walls"][0])
        d = self.d
        d.rectangle((x - 12, ground - 250, x + 12, ground), fill=tuple(int(v * 0.8) for v in roof[:3]) + (255,))
        d.rectangle((x - 54, ground - 315, x + 54, ground - 245), fill=wall)
        d.rectangle((x + 10, ground - 315, x + 54, ground - 245), fill=tuple(int(v * 0.88) for v in wall[:3]) + (255,))
        d.polygon([(x - 64, ground - 315), (x, ground - 368), (x + 64, ground - 315)], fill=roof)
        d.line((x - 54, ground - 280, x + 54, ground - 280), fill=tuple(int(v * 0.8) for v in wall[:3]) + (255,), width=3)

    def village(self):
        ground = 660
        self.tree(90, 600, 60, "poplar")
        self.tree(1880, 590, 66, "poplar")
        self.tree(395, 610, 48)
        self.tree(1120, 605, 44, "poplar")
        self.water_tower(700, ground)
        houses = [(150, 190, 120), (470, 150, 100), (840, 220, 135), (1180, 160, 105), (1500, 200, 125)]
        for i, (hx, hw, hh) in enumerate(houses):
            self.house(hx, ground + i % 2 * 6, hw, hh, i)
        self.tree(1420, 640, 46, fruit=self.t["flowers"][0])
        self.tree(780, 650, 40, fruit=self.t["flowers"][1])

    # ------------------------------------------------------- ближний план
    def meadow(self):
        top = 655
        d = self.d
        g0, g1 = hexc(self.t["grass"]), hexc(self.t["grass_dark"])
        for y in range(top, HH):
            d.line((0, y, WW, y), fill=lerp(g0, g1, (y - top) / (HH - top) * 0.6))
        # дорога
        rd, rdd = self.col("road"), self.col("road_dark")
        d.polygon([(760, HH), (1180, HH), (990, top), (950, top)], fill=rd)
        d.polygon([(760, HH), (800, HH), (955, top), (950, top)], fill=rdd)
        for _ in range(300):
            y = self.rnd.uniform(top, HH)
            sc = (y - top) / (HH - top)
            half = 20 + sc * 190
            x = 970 + self.rnd.uniform(-half, half)
            r = 1 + sc * 3
            d.ellipse((x - r, y - r * 0.6, x + r, y + r * 0.6), fill=rdd)
        # белые колышки вдоль расчищенной дороги
        for k in range(6):
            t = k / 5
            y = top + 20 + t * (HH - top - 60)
            for side in (-1, 1):
                x = 970 + side * (30 + t * 240)
                hgt = 14 + t * 40
                d.rectangle((x - 2 - t * 3, y - hgt, x + 2 + t * 3, y), fill=self.col("fence"))
                d.rectangle((x - 2 - t * 3, y - hgt, x + 2 + t * 3, y - hgt * 0.6), fill=(250, 248, 240, 255))
        # грядки слева
        for k in range(5):
            y = 720 + k * 26
            d.rounded_rectangle((180 + k * 8, y, 520 - k * 6, y + 14), 7, fill=hexc(self.t["fields"][2]))
            for j in range(12):
                cx = 200 + k * 8 + j * 26
                d.ellipse((cx - 9, y - 10, cx + 9, y + 6), fill=self.col("tree"))
                d.ellipse((cx - 5, y - 9, cx + 3, y - 2), fill=self.col("tree_light"))
        # трава и цветы
        for _ in range(3200):
            y = self.rnd.uniform(top, HH)
            sc = 0.3 + 1.8 * (y - top) / (HH - top)
            x = self.rnd.uniform(0, WW)
            if 760 - 40 < x < 1180 + 40 and abs(x - 970) < 25 + (y - top) / (HH - top) * 215:
                continue
            c = self.rnd.choice([self.t["grass_dark"], self.t["grass_light"], self.t["grass_light"]])
            d.line((x, y, x + self.rnd.uniform(-3, 3) * sc, y - 9 * sc), fill=hexc(c), width=max(1, int(2 * sc)))
        for _ in range(420):
            y = self.rnd.uniform(top + 20, HH)
            sc = 0.4 + 1.6 * (y - top) / (HH - top)
            x = self.rnd.uniform(0, WW)
            if abs(x - 970) < 40 + (y - top) / (HH - top) * 230:
                continue
            fc = hexc(self.rnd.choice(self.t["flowers"]))
            r = 2.5 * sc
            d.ellipse((x - r, y - r, x + r, y + r), fill=fc)

    def fence(self):
        d = self.d
        f, fd = self.col("fence"), self.col("fence_dark")
        for px in range(0, WW, 46):
            if 700 < px < 1240:
                continue
            d.polygon([(px, 838), (px + 8, 828), (px + 16, 838), (px + 16, 930), (px, 930)], fill=fd)
            d.polygon([(px + 2, 838), (px + 8, 831), (px + 12, 838), (px + 12, 928), (px + 2, 928)], fill=f)
        for y in (858, 900):
            for x0, x1 in ((0, 720), (1220, WW)):
                d.rectangle((x0, y, x1, y + 10), fill=fd)
                d.rectangle((x0, y, x1, y + 4), fill=f)
        # подсолнухи и мальвы у забора
        for k, x in enumerate([40, 150, 260, 1300, 1420, 1690, 1800]):
            stem = 800 - (k % 3) * 25
            d.line((x, 930, x, stem), fill=self.col("tree_dark"), width=5)
            d.ellipse((x - 12, stem + 40, x, stem + 52), fill=self.col("tree"))
            if k % 2 == 0:
                for a in range(12):
                    ang = a * math.pi / 6
                    d.ellipse((x + 20 * math.cos(ang) - 9, stem + 20 * math.sin(ang) - 9,
                               x + 20 * math.cos(ang) + 9, stem + 20 * math.sin(ang) + 9), fill=hexc(self.t["flowers"][1]))
                d.ellipse((x - 13, stem - 13, x + 13, stem + 13), fill=self.col("trunk"))
            else:
                for j in range(4):
                    yy = stem + j * 18
                    d.ellipse((x - 10, yy - 10, x + 10, yy + 10), fill=hexc(self.t["flowers"][4 if k % 4 == 1 else 0]))
                    d.ellipse((x - 3, yy - 3, x + 3, yy + 3), fill=(255, 240, 200, 255))

    def laundry(self):
        d = self.d
        p1, p2 = (1330, 700), (1640, 690)
        for x, y in (p1, p2):
            d.rectangle((x - 4, y - 110, x + 4, y), fill=self.col("trunk"))
        pts = [(p1[0] + (p2[0] - p1[0]) * t, p1[1] - 104 + (p2[1] - p1[1]) * t + 22 * math.sin(math.pi * t))
               for t in [i / 30 for i in range(31)]]
        d.line(pts, fill=(80, 70, 60, 255), width=2)
        clothes = [(0.12, "shirt"), (0.3, "sheet"), (0.52, "dress"), (0.72, "shirt"), (0.88, "sock")]
        cols = [self.t["shutters"][0], "#f6f1e6", self.t["flowers"][0], self.t["flowers"][1], self.t["flowers"][3]]
        for (t, kind), colr in zip(clothes, cols):
            x, y = pts[int(t * 30)]
            c = hexc(colr)
            if kind == "shirt":
                d.polygon([(x - 18, y), (x + 18, y), (x + 26, y + 12), (x + 16, y + 16), (x + 14, y + 44), (x - 14, y + 44),
                           (x - 16, y + 16), (x - 26, y + 12)], fill=c)
            elif kind == "sheet":
                d.polygon([(x - 34, y), (x + 34, y + 2), (x + 30, y + 58), (x - 30, y + 56)], fill=c)
                d.line((x - 32, y + 20, x + 32, y + 22), fill=(220, 215, 205, 255), width=2)
            elif kind == "dress":
                d.polygon([(x - 10, y), (x + 10, y), (x + 24, y + 50), (x - 24, y + 50)], fill=c)
            else:
                d.rectangle((x - 5, y, x + 5, y + 22), fill=c)
                d.rectangle((x - 5, y + 16, x + 12, y + 24), fill=c)
            d.rectangle((x - 3, y - 4, x + 3, y + 4), fill=(120, 90, 60, 255))

    def well_and_bench(self):
        x, g = 95, 800
        self.shadow_ellipse((x - 60, g - 16, x + 70, g + 18), blur=6)
        d = self.d
        stone, stone_d = (160, 155, 150, 255), (120, 115, 112, 255)
        d.rounded_rectangle((x - 46, g - 56, x + 46, g), 8, fill=stone_d)
        d.rounded_rectangle((x - 46, g - 56, x + 46, g - 8), 8, fill=stone)
        for k in range(3):
            d.line((x - 46, g - 42 + k * 14, x + 46, g - 42 + k * 14), fill=stone_d, width=2)
        d.rectangle((x - 40, g - 130, x - 32, g - 50), fill=self.col("trunk"))
        d.rectangle((x + 32, g - 130, x + 40, g - 50), fill=self.col("trunk"))
        d.polygon([(x - 62, g - 120), (x, g - 160), (x + 62, g - 120)], fill=hexc(self.t["roofs"][1]))
        d.line((x, g - 120, x, g - 80), fill=(80, 70, 60, 255), width=2)
        d.rounded_rectangle((x - 9, g - 82, x + 9, g - 64), 3, fill=self.col("fence_dark"))
        # скамейка
        bx, by = 560, 812
        self.shadow_ellipse((bx - 10, by - 6, bx + 170, by + 20), blur=6)
        d = self.d
        d.rectangle((bx + 10, by - 30, bx + 18, by), fill=self.col("fence_dark"))
        d.rectangle((bx + 142, by - 30, bx + 150, by), fill=self.col("fence_dark"))
        d.rounded_rectangle((bx, by - 40, bx + 160, by - 28), 4, fill=self.col("fence"))
        d.rounded_rectangle((bx, by - 74, bx + 160, by - 62), 4, fill=self.col("fence"))
        d.rectangle((bx + 12, by - 74, bx + 18, by - 40), fill=self.col("fence_dark"))
        d.rectangle((bx + 142, by - 74, bx + 148, by - 40), fill=self.col("fence_dark"))

    def kite(self):
        d = self.d
        kx, ky = 1260, 330
        c1, c2 = hexc(self.t["flowers"][0]), hexc(self.t["flowers"][1])
        d.polygon([(kx, ky - 40), (kx + 28, ky), (kx, ky + 50), (kx - 28, ky)], fill=c1)
        d.polygon([(kx, ky - 40), (kx + 28, ky), (kx, ky)], fill=c2)
        d.polygon([(kx, ky + 50), (kx - 28, ky), (kx, ky)], fill=c2)
        tail = [(kx + math.sin(i * 0.8) * 14, ky + 50 + i * 16) for i in range(8)]
        d.line(tail, fill=(90, 80, 80, 220), width=2)
        for i, (tx, ty) in enumerate(tail[1::2]):
            d.polygon([(tx - 7, ty - 4), (tx + 7, ty - 4), (tx, ty + 6)], fill=c1 if i % 2 else c2)
        # нитка тянется к ребёнку
        d.line([(kx, ky + 10), (1210, 520), (1150, 700), (1108, 795)], fill=(80, 70, 70, 160), width=2)

    def chickens(self, pts):
        d = self.d
        for x, y, s in pts:
            self.shadow_ellipse((x - 16 * s, y + 6 * s, x + 18 * s, y + 16 * s), blur=3)
            d = self.d
            d.ellipse((x - 16 * s, y - 14 * s, x + 14 * s, y + 10 * s), fill=(246, 240, 228, 255))
            d.ellipse((x + 4 * s, y - 26 * s, x + 20 * s, y - 8 * s), fill=(246, 240, 228, 255))
            d.polygon([(x + 19 * s, y - 19 * s), (x + 27 * s, y - 16 * s), (x + 19 * s, y - 13 * s)], fill=(235, 170, 60, 255))
            d.ellipse((x + 9 * s, y - 31 * s, x + 17 * s, y - 23 * s), fill=(210, 70, 60, 255))
            d.ellipse((x + 12 * s, y - 21 * s, x + 15 * s, y - 18 * s), fill=(30, 30, 40, 255))
            d.polygon([(x - 16 * s, y - 8 * s), (x - 26 * s, y - 20 * s), (x - 12 * s, y - 14 * s)], fill=(230, 222, 208, 255))
            d.line((x - 3 * s, y + 9 * s, x - 3 * s, y + 16 * s), fill=(235, 170, 60, 255), width=max(2, int(2 * s)))
            d.line((x + 4 * s, y + 9 * s, x + 4 * s, y + 16 * s), fill=(235, 170, 60, 255), width=max(2, int(2 * s)))

    def put(self, sprite: Image.Image, x, y, size, flip=False):
        s = sprite.resize((size, size), Image.LANCZOS)
        if flip:
            s = s.transpose(Image.FLIP_LEFT_RIGHT)
        self.img.alpha_composite(s, (int(x - size / 2), int(y - size)))

    def lighting(self):
        light = self.t["light"]
        self.blurred(lambda d: d.ellipse((900, -300, 2400, 900), fill=light), 200)
        vig = self.t["vignette"]

        def v(d):
            d.rectangle((0, 0, WW, HH), fill=vig)
            d.ellipse((-200, -300, WW + 200, HH + 150), fill=(0, 0, 0, 0))

        self.blurred(v, 120)

    def result(self) -> Image.Image:
        return self.img.resize((W, H), Image.LANCZOS)


def final_scene(theme_name: str, sprites: dict[str, Image.Image], make_person) -> Image.Image:
    """sprites — сохранённые спрайты (нужны жители, пёс, сапёр);
    make_person(look, facing, step) рисует человечка 48×48 с любыми цветами."""
    t = THEMES[theme_name]
    sc = Scene(t)
    sc.sky()
    sc.far_landscape()
    sc.village()
    sc.meadow()
    sc.well_and_bench()
    sc.laundry()
    sc.kite()
    # люди за забором
    kid = lambda shirt, hair: make_person(dict(legs="blue_dark", boots="wood_dark", shirt=shirt,
                                               shirt_light="cream", hat="hair", hair=hair), "down", 1)
    sc.put(make_person(dict(legs="olive_dark", boots="wood_dark", shirt="blue", shirt_light="blue_light",
                            hat="kerchief", hair="cream"), "down", 0), 600, 790, 120)            # бабушка на скамейке
    sc.put(make_person(dict(legs="asphalt_light", boots="outline", shirt="olive", shirt_light="olive_light",
                            hat="hair", hair="cream"), "down", 0), 680, 790, 124)                # дедушка
    sc.put(make_person(dict(legs="wood_dark", boots="outline", shirt="orange", shirt_light="yellow",
                            hat="hair", hair="wood_dark"), "right", 1), 300, 742, 110)           # на огороде
    sc.fence()
    # ближний план, перед забором
    sc.put(kid("yellow", "wood"), 1108, 840, 100)                                                # ребёнок с воздушным змеем
    sc.put(kid("red", "outline"), 1210, 905, 92)
    sc.put(sprites["characters/villager_a_0"], 975, 760, 110)
    sc.put(sprites["characters/villager_b_1"], 1015, 700, 84)
    sc.put(sprites["characters/villager_a_1"], 958, 676, 66)
    sc.put(sprites["characters/dog_right_1"], 1290, 930, 120)
    sc.chickens([(560, 880, 1.2), (620, 905, 1.0), (500, 915, 1.1)])
    # сапёр машет у дороги — работа сделана
    sc.put(sprites["sapper/sapper_down_0"], 830, 1010, 190)
    sc.lighting()
    return sc.result()
