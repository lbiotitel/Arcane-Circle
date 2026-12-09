# 고서(양피지·가죽·황동) 느낌 UI 스프라이트를 절차적으로 그려 Assets/10_UI/Sprites/OldTome에 저장한다
# 사용: python Tools/ui_sprites/old_tome_ui.py  (프로젝트 루트에서)
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "10_UI", "Sprites", "OldTome")
SS = 4  # 슈퍼샘플링 배율 (크게 그린 뒤 줄여 계단 현상 제거)
RNG = np.random.default_rng(7)

PARCH_L = (236, 222, 188)
PARCH_D = (184, 153, 102)
INK = (59, 42, 26)
LEATHER_D = (46, 28, 17)
LEATHER_M = (84, 54, 32)
LEATHER_L = (118, 82, 50)
BRASS_D = (120, 88, 38)
BRASS_M = (196, 158, 88)
BRASS_L = (240, 212, 146)


def canvas(w, h):
    return Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))


def finish(img, w, h, name):
    img = img.resize((w, h), Image.LANCZOS)
    os.makedirs(OUT, exist_ok=True)
    img.save(os.path.join(OUT, name + ".png"))


def noise(w, h, blur, lo, hi):
    n = RNG.random((h, w)).astype(np.float32)
    im = Image.fromarray((n * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(blur))
    a = np.asarray(im).astype(np.float32) / 255.0
    a = (a - a.min()) / max(1e-6, a.max() - a.min())
    return lo + (hi - lo) * a


def lerp(c1, c2, t):
    t = t[..., None]
    return np.asarray(c1, np.float32) * (1 - t) + np.asarray(c2, np.float32) * t


def textured(w, h, c_light, c_dark, blur, edge_dark=0.0, stains=0):
    """밝은·어두운 색 사이를 노이즈로 섞고 가장자리를 어둡게 한 RGBA 배열."""
    t = noise(w, h, blur, 0.0, 1.0) * 0.55
    if stains:
        t += noise(w, h, blur * 4, 0.0, 1.0) * 0.35
    if edge_dark > 0:
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        d = np.minimum.reduce([xx, yy, w - 1 - xx, h - 1 - yy]) / (min(w, h) * 0.5)
        t += (1 - np.clip(d * 2.2, 0, 1)) ** 2 * edge_dark
    rgb = lerp(c_light, c_dark, np.clip(t, 0, 1))
    alpha = np.full((h, w, 1), 255, np.float32)
    return Image.fromarray(np.concatenate([rgb, alpha], axis=2).astype(np.uint8), "RGBA")


def rounded_mask(w, h, r, inset=0):
    m = Image.new("L", (w, h), 0)
    ImageDraw.Draw(m).rounded_rectangle([inset, inset, w - 1 - inset, h - 1 - inset], r, fill=255)
    return m


def paste_masked(dst, src, mask):
    dst.paste(src, (0, 0), mask)


def brass_corner(d, cx, cy, s, flip_x, flip_y):
    """모서리 황동 장식: L자 판 + 리벳 + 작은 잎 장식."""
    fx = -1 if flip_x else 1
    fy = -1 if flip_y else 1
    pts = [(cx, cy), (cx + fx * s, cy), (cx + fx * s, cy + fy * s * 0.28), (cx + fx * s * 0.28, cy + fy * s * 0.28),
           (cx + fx * s * 0.28, cy + fy * s), (cx, cy + fy * s)]
    d.polygon(pts, fill=BRASS_M, outline=BRASS_D)
    inner = [(cx + fx * s * 0.08, cy + fy * s * 0.08), (cx + fx * s * 0.9, cy + fy * s * 0.08), (cx + fx * s * 0.9, cy + fy * s * 0.14),
             (cx + fx * s * 0.14, cy + fy * s * 0.14), (cx + fx * s * 0.14, cy + fy * s * 0.9), (cx + fx * s * 0.08, cy + fy * s * 0.9)]
    d.polygon(inner, fill=BRASS_L)
    r = s * 0.1
    rx, ry = cx + fx * s * 0.18, cy + fy * s * 0.18
    d.ellipse([rx - r, ry - r, rx + r, ry + r], fill=BRASS_L, outline=BRASS_D, width=max(1, int(s * 0.02)))
    lx, ly = cx + fx * s * 0.55, cy + fy * s * 0.55
    d.polygon([(lx, ly - fy * s * 0.12), (lx + fx * s * 0.12, ly), (lx, ly + fy * s * 0.12), (lx - fx * s * 0.12, ly)], fill=BRASS_M, outline=BRASS_D)


def stitches(d, x0, y0, x1, y1, step, length, width, color):
    x = x0
    while x + length < x1:
        d.line([(x, y0), (x + length, y0)], fill=color, width=width)
        d.line([(x, y1), (x + length, y1)], fill=color, width=width)
        x += step
    y = y0 + step * 0.5
    while y + length < y1:
        d.line([(x0, y), (x0, y + length)], fill=color, width=width)
        d.line([(x1, y), (x1, y + length)], fill=color, width=width)
        y += step


def panel_parchment(name="UI_Panel", size=128):
    W = H = size * SS
    img = canvas(size, size)
    leather = textured(W, H, LEATHER_M, LEATHER_D, 3 * SS, edge_dark=0.6)
    paste_masked(img, leather, rounded_mask(W, H, 14 * SS))
    parch = textured(W, H, PARCH_L, PARCH_D, 2 * SS, edge_dark=0.9, stains=1)
    paste_masked(img, parch, rounded_mask(W, H, 6 * SS, inset=12 * SS))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([12 * SS, 12 * SS, W - 1 - 12 * SS, H - 1 - 12 * SS], 6 * SS, outline=BRASS_D, width=2 * SS)
    d.rounded_rectangle([16 * SS, 16 * SS, W - 1 - 16 * SS, H - 1 - 16 * SS], 4 * SS, outline=(150, 118, 70), width=1 * SS)
    stitches(d, 6 * SS, 6 * SS, W - 6 * SS, H - 6 * SS, 7 * SS, 4 * SS, max(1, SS), (196, 170, 120))
    s = 30 * SS
    for fx, fy, cx, cy in [(False, False, 2 * SS, 2 * SS), (True, False, W - 2 * SS, 2 * SS), (False, True, 2 * SS, H - 2 * SS), (True, True, W - 2 * SS, H - 2 * SS)]:
        brass_corner(d, cx, cy, s, fx, fy)
    finish(img, size, size, name)


def panel_leather(name="UI_PanelDark", size=128):
    W = H = size * SS
    img = canvas(size, size)
    leather = textured(W, H, LEATHER_L, LEATHER_D, 2.5 * SS, edge_dark=0.9, stains=1)
    paste_masked(img, leather, rounded_mask(W, H, 12 * SS))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([3 * SS, 3 * SS, W - 1 - 3 * SS, H - 1 - 3 * SS], 10 * SS, outline=BRASS_D, width=2 * SS)
    stitches(d, 9 * SS, 9 * SS, W - 9 * SS, H - 9 * SS, 7 * SS, 4 * SS, max(1, SS), (176, 140, 92))
    s = 26 * SS
    for fx, fy, cx, cy in [(False, False, 1 * SS, 1 * SS), (True, False, W - 1 * SS, 1 * SS), (False, True, 1 * SS, H - 1 * SS), (True, True, W - 1 * SS, H - 1 * SS)]:
        brass_corner(d, cx, cy, s, fx, fy)
    finish(img, size, size, name)


def button(name="UI_Button", w=96, h=48):
    W, H = w * SS, h * SS
    img = canvas(w, h)
    rim = Image.new("RGBA", (W, H), BRASS_M)
    paste_masked(img, rim, rounded_mask(W, H, 10 * SS))
    leather = textured(W, H, LEATHER_L, LEATHER_D, 2 * SS, edge_dark=0.5)
    paste_masked(img, leather, rounded_mask(W, H, 7 * SS, inset=4 * SS))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, W - 1, H - 1], 10 * SS, outline=BRASS_D, width=1 * SS)
    d.rounded_rectangle([1 * SS, 1 * SS, W - 1 - SS, H // 2], 9 * SS, outline=BRASS_L, width=1 * SS)
    finish(img, w, h, name)


def coin(d, cx, cy, r):
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=BRASS_D)
    d.ellipse([cx - r * 0.92, cy - r * 0.92, cx + r * 0.92, cy + r * 0.92], fill=BRASS_M)
    d.ellipse([cx - r * 0.92, cy - r * 0.92, cx + r * 0.6, cy + r * 0.6], fill=None, outline=BRASS_L, width=max(1, int(r * 0.08)))
    d.ellipse([cx - r * 0.72, cy - r * 0.72, cx + r * 0.72, cy + r * 0.72], outline=BRASS_D, width=max(1, int(r * 0.05)))


def close_button(name="UI_Close", size=64):
    W = size * SS
    img = canvas(size, size)
    d = ImageDraw.Draw(img)
    c = W / 2
    coin(d, c, c, W * 0.47)
    k = W * 0.18
    for a, b in [((c - k, c - k), (c + k, c + k)), ((c - k, c + k), (c + k, c - k))]:
        d.line([a, b], fill=LEATHER_D, width=int(W * 0.09))
    finish(img, size, size, name)


def slot(name, filled, size=80):
    W = size * SS
    img = canvas(size, size)
    rim = Image.new("RGBA", (W, W), BRASS_L if filled else BRASS_M)
    paste_masked(img, rim, rounded_mask(W, W, 10 * SS))
    inner = textured(W, W, (70, 46, 28) if filled else (52, 34, 21), (26, 16, 10), 2 * SS, edge_dark=1.2)
    paste_masked(img, inner, rounded_mask(W, W, 6 * SS, inset=6 * SS))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, W - 1, W - 1], 10 * SS, outline=BRASS_D, width=1 * SS)
    d.rounded_rectangle([6 * SS, 6 * SS, W - 1 - 6 * SS, W - 1 - 6 * SS], 6 * SS, outline=BRASS_D, width=1 * SS)
    for cx, cy in [(3, 3), (size - 3, 3), (3, size - 3), (size - 3, size - 3)]:
        r = 2.2 * SS
        d.ellipse([cx * SS - r, cy * SS - r, cx * SS + r, cy * SS + r], fill=BRASS_L, outline=BRASS_D)
    finish(img, size, size, name)


def bar_frame(name="UI_BarFrame", w=256, h=40):
    W, H = w * SS, h * SS
    img = canvas(w, h)
    rim = Image.new("RGBA", (W, H), BRASS_M)
    paste_masked(img, rim, rounded_mask(W, H, H // 2))
    inner = textured(W, H, (40, 26, 16), (18, 11, 7), 2 * SS, edge_dark=0.8)
    paste_masked(img, inner, rounded_mask(W, H, H // 2 - 5 * SS, inset=5 * SS))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, W - 1, H - 1], H // 2, outline=BRASS_D, width=1 * SS)
    d.rounded_rectangle([1 * SS, 1 * SS, W - 1 - SS, H // 2], H // 2, outline=BRASS_L, width=1 * SS)
    d.rounded_rectangle([5 * SS, 5 * SS, W - 1 - 5 * SS, H - 1 - 5 * SS], H // 2 - 5 * SS, outline=BRASS_D, width=1 * SS)
    finish(img, w, h, name)


def bar_fill(name="UI_BarFill", w=64, h=24):
    W, H = w * SS, h * SS
    img = canvas(w, h)
    yy = np.linspace(0, 1, H, dtype=np.float32)[:, None].repeat(W, 1)
    v = 0.78 + 0.22 * np.sin(yy * math.pi) - 0.12 * yy
    v[: int(H * 0.22)] = np.maximum(v[: int(H * 0.22)], 0.98)
    rgb = np.stack([v, v, v], 2) * 255
    mask = np.asarray(rounded_mask(W, H, H // 2), np.float32)[..., None]
    arr = np.concatenate([rgb, mask], 2).clip(0, 255).astype(np.uint8)
    finish(Image.fromarray(arr, "RGBA"), w, h, name)


def day_track(name="UI_DayNightTrack", w=512, h=32):
    W, H = w * SS, h * SS
    img = canvas(w, h)
    rim = Image.new("RGBA", (W, H), BRASS_M)
    paste_masked(img, rim, rounded_mask(W, H, H // 2))
    parch = textured(W, H, PARCH_L, PARCH_D, 2 * SS, edge_dark=0.6, stains=1)
    paste_masked(img, parch, rounded_mask(W, H, H // 2 - 4 * SS, inset=4 * SS))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, W - 1, H - 1], H // 2, outline=BRASS_D, width=1 * SS)
    for i in range(1, 24):
        x = W * i / 24
        long = i % 6 == 0
        d.line([(x, H * (0.28 if long else 0.4)), (x, H * (0.72 if long else 0.6))], fill=INK, width=SS * (2 if long else 1))
    finish(img, w, h, name)


def handle(name="UI_Handle", size=64):
    W = size * SS
    img = canvas(size, size)
    d = ImageDraw.Draw(img)
    c = W / 2
    coin(d, c, c, W * 0.46)
    for i in range(8):
        a = i * math.pi / 4
        d.line([(c + math.cos(a) * W * 0.12, c + math.sin(a) * W * 0.12), (c + math.cos(a) * W * 0.3, c + math.sin(a) * W * 0.3)], fill=BRASS_D, width=SS)
    finish(img, size, size, name)


# 스킬트리 노드: 상태 색이 곱해지므로 밝은 중간 톤(상아·바랜 황동) + 잉크 선으로 그린다
NODE_FACE = (232, 224, 206)
NODE_RIM = (206, 190, 156)
NODE_RIM_D = (140, 122, 90)
NODE_INK = (70, 54, 38)


def rune(d, cx, cy, r, seed, width):
    rng = np.random.default_rng(seed)
    pts = [(cx + math.cos(a) * r, cy + math.sin(a) * r) for a in np.linspace(-math.pi / 2, 1.5 * math.pi, 7)[:-1]]
    d.line([pts[0], pts[3]], fill=NODE_INK, width=width)
    for _ in range(2):
        i, j = rng.choice(6, 2, replace=False)
        d.line([pts[i], pts[j]], fill=NODE_INK, width=width)


def node_minor(name="UI_NodeMinor", size=64):
    W = size * SS
    img = canvas(size, size)
    d = ImageDraw.Draw(img)
    c = W / 2
    R = W * 0.46
    d.ellipse([c - R, c - R, c + R, c + R], fill=NODE_RIM_D)
    d.ellipse([c - R * 0.92, c - R * 0.92, c + R * 0.92, c + R * 0.92], fill=NODE_RIM)
    face = textured(W, W, NODE_FACE, (200, 188, 162), 2 * SS)
    m = Image.new("L", (W, W), 0)
    ImageDraw.Draw(m).ellipse([c - R * 0.72, c - R * 0.72, c + R * 0.72, c + R * 0.72], fill=255)
    img.paste(face, (0, 0), m)
    d.ellipse([c - R * 0.72, c - R * 0.72, c + R * 0.72, c + R * 0.72], outline=NODE_RIM_D, width=SS)
    for i in range(4):
        a = i * math.pi / 2 + math.pi / 4
        x, y = c + math.cos(a) * R * 0.82, c + math.sin(a) * R * 0.82
        d.ellipse([x - 1.6 * SS, y - 1.6 * SS, x + 1.6 * SS, y + 1.6 * SS], fill=NODE_FACE, outline=NODE_RIM_D)
    rune(d, c, c, R * 0.42, 3, int(2.2 * SS))
    finish(img, size, size, name)


def node_notable(name="UI_NodeNotable", size=96):
    W = size * SS
    img = canvas(size, size)
    d = ImageDraw.Draw(img)
    c = W / 2
    R = W * 0.47
    d.ellipse([c - R, c - R, c + R, c + R], fill=NODE_RIM_D)
    d.ellipse([c - R * 0.94, c - R * 0.94, c + R * 0.94, c + R * 0.94], fill=NODE_RIM)
    d.ellipse([c - R * 0.74, c - R * 0.74, c + R * 0.74, c + R * 0.74], fill=NODE_RIM_D)
    for i in range(24):
        a = i * math.pi * 2 / 24
        r0, r1 = (R * 0.78, R * 0.9) if i % 2 == 0 else (R * 0.81, R * 0.87)
        d.line([(c + math.cos(a) * r0, c + math.sin(a) * r0), (c + math.cos(a) * r1, c + math.sin(a) * r1)], fill=NODE_INK, width=SS)
    face = textured(W, W, NODE_FACE, (198, 186, 160), 2 * SS)
    m = Image.new("L", (W, W), 0)
    ImageDraw.Draw(m).ellipse([c - R * 0.68, c - R * 0.68, c + R * 0.68, c + R * 0.68], fill=255)
    img.paste(face, (0, 0), m)
    d.ellipse([c - R * 0.68, c - R * 0.68, c + R * 0.68, c + R * 0.68], outline=NODE_RIM_D, width=SS)
    pts = [(c + math.cos(a) * R * 0.5, c + math.sin(a) * R * 0.5) for a in np.linspace(-math.pi / 2, 1.5 * math.pi, 6)[:-1]]
    for i in range(5):
        d.line([pts[i], pts[(i + 2) % 5]], fill=NODE_INK, width=int(2 * SS))
    finish(img, size, size, name)


def star_points(cx, cy, r_out, r_in, n, rot=0.0):
    pts = []
    for i in range(n * 2):
        r = r_out if i % 2 == 0 else r_in
        a = rot + i * math.pi / n
        pts.append((cx + math.cos(a) * r, cy + math.sin(a) * r))
    return pts


def node_keystone(name="UI_NodeKeystone", size=128):
    W = size * SS
    img = canvas(size, size)
    d = ImageDraw.Draw(img)
    c = W / 2
    R = W * 0.48
    d.polygon(star_points(c, c, R, R * 0.72, 8, -math.pi / 2), fill=NODE_RIM_D)
    d.polygon(star_points(c, c, R * 0.93, R * 0.67, 8, -math.pi / 2), fill=NODE_RIM)
    d.ellipse([c - R * 0.6, c - R * 0.6, c + R * 0.6, c + R * 0.6], fill=NODE_RIM_D)
    face = textured(W, W, NODE_FACE, (196, 184, 158), 2 * SS)
    m = Image.new("L", (W, W), 0)
    ImageDraw.Draw(m).ellipse([c - R * 0.54, c - R * 0.54, c + R * 0.54, c + R * 0.54], fill=255)
    img.paste(face, (0, 0), m)
    d.polygon(star_points(c, c, R * 0.44, R * 0.18, 4, -math.pi / 2), outline=NODE_INK, width=int(2 * SS))
    d.ellipse([c - R * 0.1, c - R * 0.1, c + R * 0.1, c + R * 0.1], fill=NODE_INK)
    finish(img, size, size, name)


def node_start(name="UI_NodeStart", size=128):
    W = size * SS
    img = canvas(size, size)
    d = ImageDraw.Draw(img)
    c = W / 2
    R = W * 0.47
    face = textured(W, W, NODE_FACE, (200, 188, 162), 2 * SS)
    m = Image.new("L", (W, W), 0)
    ImageDraw.Draw(m).ellipse([c - R, c - R, c + R, c + R], fill=255)
    img.paste(face, (0, 0), m)
    d.ellipse([c - R, c - R, c + R, c + R], outline=NODE_RIM_D, width=int(3 * SS))
    d.ellipse([c - R * 0.86, c - R * 0.86, c + R * 0.86, c + R * 0.86], outline=NODE_INK, width=int(1.5 * SS))
    for i in range(16):
        a = i * math.pi * 2 / 16
        x, y = c + math.cos(a) * R * 0.93, c + math.sin(a) * R * 0.93
        d.ellipse([x - 1.2 * SS, y - 1.2 * SS, x + 1.2 * SS, y + 1.2 * SS], fill=NODE_INK)
    pts = [(c + math.cos(a) * R * 0.8, c + math.sin(a) * R * 0.8) for a in np.linspace(-math.pi / 2, 1.5 * math.pi, 6)[:-1]]
    for i in range(5):
        d.line([pts[i], pts[(i + 2) % 5]], fill=NODE_INK, width=int(2 * SS))
    d.ellipse([c - R * 0.22, c - R * 0.22, c + R * 0.22, c + R * 0.22], outline=NODE_INK, width=int(2 * SS))
    finish(img, size, size, name)


def line(name="UI_Line", w=8, h=16):
    W, H = w * SS, h * SS
    xx = np.linspace(-1, 1, W, dtype=np.float32)[None, :].repeat(H, 0)
    a = np.clip(1 - np.abs(xx) ** 3, 0, 1) * 255
    arr = np.stack([np.full_like(a, 255)] * 3 + [a], 2).astype(np.uint8)
    finish(Image.fromarray(arr, "RGBA"), w, h, name)


def crosshair(name="UI_Crosshair", size=32):
    W = size * SS
    img = canvas(size, size)
    d = ImageDraw.Draw(img)
    c = W / 2
    d.ellipse([c - W * 0.3, c - W * 0.3, c + W * 0.3, c + W * 0.3], outline=(30, 20, 12, 200), width=int(3.5 * SS))
    d.ellipse([c - W * 0.3, c - W * 0.3, c + W * 0.3, c + W * 0.3], outline=BRASS_L, width=int(1.6 * SS))
    d.ellipse([c - W * 0.07, c - W * 0.07, c + W * 0.07, c + W * 0.07], fill=BRASS_L, outline=(30, 20, 12, 200), width=SS)
    finish(img, size, size, name)


def key_cap(name="UI_KeyCap", size=48):
    W = size * SS
    img = canvas(size, size)
    rim = Image.new("RGBA", (W, W), BRASS_M)
    paste_masked(img, rim, rounded_mask(W, W, 9 * SS))
    face = textured(W, W, PARCH_L, PARCH_D, 2 * SS, edge_dark=0.5)
    paste_masked(img, face, rounded_mask(W, W, 6 * SS, inset=4 * SS))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, W - 1, W - 1], 9 * SS, outline=BRASS_D, width=SS)
    finish(img, size, size, name)


def divider(name="UI_Divider", w=256, h=16):
    W, H = w * SS, h * SS
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    c = H / 2
    d.line([(W * 0.04, c), (W * 0.96, c)], fill=BRASS_D, width=int(2 * SS))
    d.line([(W * 0.08, c - SS), (W * 0.92, c - SS)], fill=BRASS_L, width=SS)
    m = W / 2
    d.polygon([(m, c - H * 0.42), (m + H * 0.42, c), (m, c + H * 0.42), (m - H * 0.42, c)], fill=BRASS_M, outline=BRASS_D)
    for x in (W * 0.04, W * 0.96):
        d.ellipse([x - H * 0.18, c - H * 0.18, x + H * 0.18, c + H * 0.18], fill=BRASS_M, outline=BRASS_D)
    finish(img, w, h, name)


if __name__ == "__main__":
    panel_parchment()
    panel_leather()
    button()
    close_button()
    slot("UI_Slot", False)
    slot("UI_SlotFilled", True)
    bar_frame()
    bar_fill()
    day_track()
    handle()
    node_minor()
    node_notable()
    node_keystone()
    node_start()
    line()
    crosshair()
    key_cap()
    divider()
    print("saved to", os.path.abspath(OUT))
