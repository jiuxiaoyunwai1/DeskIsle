# -*- coding: utf-8 -*-
"""Generate DeskIsle Windows assets: app icon (.ico/.png) and the manager scene background.

Re-creates the visual identity of the macOS project: a rounded blue tile with a white
folder and three colourful cards peeking out from behind it.
"""
import math
import os
import random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, "DeskIsleWin", "Assets")
os.makedirs(ASSETS, exist_ok=True)


def hex_rgb(value):
    return ((value >> 16) & 255, (value >> 8) & 255, value & 255)


def gradient(size, stops, angle="vertical"):
    """Linear gradient image (RGB) with stops [(t, hex), ...]."""
    w, h = size
    ys = np.linspace(0.0, 1.0, h)[:, None]
    xs = np.linspace(0.0, 1.0, w)[None, :]
    if angle == "diagonal":
        t = (xs * 0.45 + ys * 0.55)
    elif angle == "horizontal":
        t = xs
    else:
        t = ys
    positions = np.array([s[0] for s in stops], dtype=np.float64)
    colors = np.array([hex_rgb(s[1]) for s in stops], dtype=np.float64)
    out = np.zeros((h, w, 3), dtype=np.float64)
    for c in range(3):
        out[:, :, c] = np.interp(t, positions, colors[:, c])
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "RGB")


def rounded_mask(size, radius, inset=0):
    w, h = size
    mask = Image.new("L", size, 0)
    ImageDraw.Draw(mask).rounded_rectangle(
        [inset, inset, w - 1 - inset, h - 1 - inset], radius=radius, fill=255
    )
    return mask


def gradient_rounded(size, radius, stops, inset=0, angle="diagonal"):
    img = gradient(size, stops, angle).convert("RGBA")
    img.putalpha(rounded_mask(size, radius, inset))
    return img


def card(size, angle_deg, stops, radius_ratio=0.25):
    w = h = size
    img = gradient_rounded((w, h), int(w * radius_ratio), stops, angle="diagonal")
    # inner highlight border
    border = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(border).rounded_rectangle(
        [1, 1, w - 2, h - 2], radius=int(w * radius_ratio), outline=(255, 255, 255, 90), width=max(1, w // 28)
    )
    img = Image.alpha_composite(img, border)
    if angle_deg:
        # rotate about the bottom-left pivot, like the SwiftUI original
        canvas = Image.new("RGBA", (w * 2, h * 2), (0, 0, 0, 0))
        canvas.alpha_composite(img, (0, 0))
        canvas = canvas.rotate(-angle_deg, resample=Image.BICUBIC, center=(0, h))
        return canvas, (0, h)
    return img, (0, 0)


def paste_rotated(base, layer, pivot, dest_pivot):
    """Paste a layer whose rotation pivot is `pivot` onto base at `dest_pivot`."""
    px, py = dest_pivot
    ox = int(round(px - pivot[0]))
    oy = int(round(py - pivot[1]))
    # manual alpha composite with shadow handled by caller
    base.alpha_composite(layer, (max(0, ox), max(0, oy)))
    return ox, oy


def draw_app_icon(size=1024):
    S = 1024
    canvas = Image.new("RGBA", (S, S), (0, 0, 0, 0))

    # background tile
    tile = gradient_rounded((S, S), 187, [(0.0, 0x80CEFF), (0.48, 0x457EFF), (1.0, 0x4D4AE0)], inset=100, angle="vertical")
    # soft drop shadow under the tile
    shadow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ImageDraw.Draw(shadow).rounded_rectangle([100, 118, S - 100, S - 84], radius=187, fill=(11, 36, 88, 110))
    shadow = shadow.filter(ImageFilter.GaussianBlur(26))
    canvas = Image.alpha_composite(canvas, shadow)

    # glossy highlight on the tile
    hl = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ImageDraw.Draw(hl).rounded_rectangle([116, 116, S - 116, S - 132], radius=175, outline=(255, 255, 255, 60), width=16)
    tile = Image.alpha_composite(tile, hl)
    canvas = Image.alpha_composite(canvas, tile)

    # peeking cards (top-left coordinates converted from the Swift source)
    cards = [
        (260, 475, 11.6, [(0.0, 0xFFEFAB), (1.0, 0xFFA42B)]),   # amber
        (422, 443, 0.0, [(0.0, 0xB7FFF4), (1.0, 0x1DC4BE)]),     # teal
        (575, 488, -9.2, [(0.0, 0xFFD3DD), (1.0, 0xFF757F)]),    # pink
    ]
    for px, py, ang, stops in cards:
        cw = 182
        layer = Image.new("RGBA", (cw * 2, cw * 2), (0, 0, 0, 0))
        card_img = gradient_rounded((cw, cw), 46, stops, angle="diagonal")
        draw = ImageDraw.Draw(card_img)
        draw.rounded_rectangle([2, 2, cw - 3, cw - 3], radius=46, outline=(255, 255, 255, 100), width=5)
        layer.alpha_composite(card_img, (0, 0))
        if ang:
            layer = layer.rotate(-ang, resample=Image.BICUBIC, center=(0, cw))
        # soft shadow layer
        sh = Image.new("RGBA", layer.size, (11, 36, 88, 0))
        alpha = layer.getchannel("A").point(lambda a: int(a * 0.45))
        sh.putalpha(alpha)
        sh = sh.filter(ImageFilter.GaussianBlur(16))
        ox, oy = px - 0, py - cw
        # shadow offset slightly down
        full_sh = Image.new("RGBA", (S, S), (0, 0, 0, 0))
        full_sh.alpha_composite(sh, (ox, oy + 8))
        canvas = Image.alpha_composite(canvas, full_sh)
        full = Image.new("RGBA", (S, S), (0, 0, 0, 0))
        full.alpha_composite(layer, (ox, oy))
        canvas = Image.alpha_composite(canvas, full)

    # folder front: tab + body silhouette
    folder_mask = Image.new("L", (S, S), 0)
    d = ImageDraw.Draw(folder_mask)
    d.rounded_rectangle([210, 380, 520, 520], radius=66, fill=255)   # tab
    d.rounded_rectangle([210, 448, 814, 762], radius=68, fill=255)   # body
    d.rectangle([300, 470, 790, 600], fill=255)                      # merge tab into body
    # shoulder curve (right of the tab dips down to the body top)
    d.pieslice([430, 430, 560, 560], 90, 180, fill=255)
    folder_grad = gradient((S, S), [(0.0, 0xFFFFFF), (0.55, 0xE9F4FF), (1.0, 0xC5DCFF)], "vertical").convert("RGBA")
    folder = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    folder.paste(folder_grad, (0, 0), folder_mask)
    # folder shadow
    fsh = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ImageDraw.Draw(fsh).bitmap((0, 0), folder_mask, fill=(11, 36, 88, 130))
    fsh = fsh.filter(ImageFilter.GaussianBlur(20))
    canvas.alpha_composite(fsh, (0, 20))
    canvas = Image.alpha_composite(canvas, folder)
    # folder outline highlight
    hl2 = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ImageDraw.Draw(hl2).rounded_rectangle([214, 452, 810, 758], radius=64, outline=(255, 255, 255, 70), width=8)
    canvas = Image.alpha_composite(canvas, hl2)

    # 2x2 blue tiles on the folder
    for tx in (427, 522):
        for ty in (515, 610):
            tile_small = gradient_rounded((75, 75), 19, [(0.0, 0x689DFC), (1.0, 0x4B66E5)], angle="diagonal")
            tsh = Image.new("RGBA", (75 + 20, 75 + 20), (0, 0, 0, 0))
            ImageDraw.Draw(tsh).rounded_rectangle([10, 12, 85, 87], radius=19, fill=(11, 36, 88, 70))
            tsh = tsh.filter(ImageFilter.GaussianBlur(4))
            canvas.alpha_composite(tsh, (tx - 10, ty - 8))
            canvas.alpha_composite(tile_small, (tx, ty))

    return canvas.resize((size, size), Image.LANCZOS)


def make_icon():
    custom = os.path.join(os.path.dirname(ROOT), "Bundle", "AppIcon.png")
    if os.path.isfile(custom):
        master = Image.open(custom).convert("RGBA").resize((1024, 1024), Image.LANCZOS)
    else:
        master = draw_app_icon(1024)
    png256 = master.resize((256, 256), Image.LANCZOS)
    png256.save(os.path.join(ASSETS, "app.png"))
    sizes = [(16, 16), (20, 20), (24, 24), (32, 32), (40, 40), (48, 48), (64, 64), (128, 128), (256, 256)]
    master.save(os.path.join(ASSETS, "app.ico"), format="ICO", sizes=sizes)
    print("icon written:", os.path.join(ASSETS, "app.ico"))


def make_scene():
    W, H = 1200, 600
    rng = random.Random(4219)
    img = np.zeros((H, W, 3), dtype=np.float64)
    xs = np.arange(W)
    ys = np.arange(H)
    yy = ys[:, None] / float(H)

    # sky
    sky = gradient((W, H), [(0.0, 0xFFE3C1), (0.18, 0xFFD5C6), (0.34, 0xB5C6ED), (1.0, 0x72A6E9)], "vertical")
    arr = np.array(sky, dtype=np.float64)

    # sun glow (top-right)
    sx, sy = 0.845 * W, 0.14 * H
    X, Y = np.meshgrid(xs, ys)
    dist = np.sqrt((X - sx) ** 2 + (Y - sy) ** 2)
    glow = np.clip(1.0 - dist / (0.55 * H), 0, 1) ** 2.2
    warm = np.array(hex_rgb(0xFFD08A), dtype=np.float64)
    arr = arr * (1 - 0.6 * glow[:, :, None]) + warm * (0.6 * glow[:, :, None])
    img = arr

    def ridge(base, amp, color_top, color_bottom, seed, horizon):
        r2 = random.Random(seed)
        pts = []
        y = base
        for x in range(0, W + 1, 24):
            y = base + amp * (0.55 * math.sin(x * 0.011 + seed) + 0.3 * math.sin(x * 0.031 + seed * 2) + 0.15 * (r2.random() - 0.5))
            pts.append((x, y))
        pts += [(W, H), (0, H)]
        mask = Image.new("L", (W, H), 0)
        ImageDraw.Draw(mask).polygon(pts, fill=255)
        m = np.array(mask, dtype=np.float64) / 255.0
        mask2 = Image.fromarray(np.clip(m * 255, 0, 255).astype(np.uint8))
        return np.array(mask2, dtype=np.float64) / 255.0, pts

    # ridge layers, painted from far to near
    layers = [
        (330, 42, 0xAA9FC8, 0xF0C2BF, 11, 470),
        (365, 34, 0x7F87C0, 0xCAB7D5, 23, 500),
        (400, 30, 0x546CAC, 0x979DCE, 37, 520),
        (462, 26, 0x374D91, 0x5F79B2, 53, 540),
        (520, 22, 0x15285C, 0x223978, 71, 560),
    ]
    for base, amp, ctop, cbot, seed, horizon in layers:
        r2 = random.Random(seed)
        pts_top = []
        for x in range(0, W + 1, 20):
            y = base + amp * (0.6 * math.sin(x * 0.009 + seed) + 0.32 * math.sin(x * 0.027 + seed * 0.7) + 0.8 * (r2.random() - 0.5))
            pts_top.append((x, y))
        mask = Image.new("L", (W, H), 0)
        ImageDraw.Draw(mask).polygon(pts_top + [(W, H), (0, H)], fill=255)
        m = np.array(mask, dtype=np.float64) / 255.0
        grad = gradient((W, H), [(0.0, cbot), (1.0, ctop)], "vertical")
        garr = np.array(grad, dtype=np.float64)
        img = img * (1 - m[:, :, None]) + garr * m[:, :, None]

    # water strip at the bottom
    water_start = 536
    wgrad = gradient((W, H), [(0.0, 0x567FC1), (0.45, 0x8FB2E2), (1.0, 0xFFDDD5)], "vertical")
    warr = np.array(wgrad, dtype=np.float64)
    wmask = np.zeros((H, W), dtype=np.float64)
    wmask[water_start:, :] = 1.0
    img = img * (1 - wmask[:, :, None]) + warr * wmask[:, :, None]

    # shimmering highlights on the water
    for _ in range(420):
        y = rng.randint(water_start + 2, H - 2)
        x = rng.randint(0, W - 60)
        width = rng.randint(4, 70)
        alpha = rng.uniform(0.05, 0.4) * (1 - (y - water_start) / float(H - water_start + 1))
        bright = 1.0 if abs(x - sx) < (380 - (y - water_start)) * 0.5 else 0.35
        c = np.array(hex_rgb(0xFFEFD5) if bright > 0.5 else hex_rgb(0x6B8FD0), dtype=np.float64)
        img[y : y + 1, x : x + width] = img[y : y + 1, x : x + width] * (1 - alpha) + c * alpha

    out = Image.fromarray(np.clip(img, 0, 255).astype(np.uint8), "RGB")
    out.save(os.path.join(ASSETS, "lake.jpg"), quality=90)
    print("scene written:", os.path.join(ASSETS, "lake.jpg"))


if __name__ == "__main__":
    make_icon()
    make_scene()
