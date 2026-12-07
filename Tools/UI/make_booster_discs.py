"""Draws the two candidate booster button discs (A light grey, B glass).

Same canvas and footprint as btn_booster.png, so the sprites swap in place.
Usage: python Tools/UI/make_booster_discs.py [--out DIR]
"""

import argparse
from pathlib import Path

import numpy as np
from PIL import Image

WIDTH, HEIGHT = 172, 177
SCALE = 4
TOP = 3.0          # first opaque row of the original disc
LIP = 4.0          # visible depth of the bottom edge
RIM = 4.0          # rim thickness

DEFAULT_OUT = Path(__file__).resolve().parents[2] / "Assets/CatExpress/Art/UI/Boosters"


def hex_rgb(value):
    value = value.lstrip("#")
    return np.array([int(value[i:i + 2], 16) for i in (0, 2, 4)], dtype=np.float64) / 255.0


class Canvas:
    """Premultiplied RGBA drawn at SCALE times the output size."""

    def __init__(self):
        h, w = HEIGHT * SCALE, WIDTH * SCALE
        ys, xs = np.mgrid[0:h, 0:w]
        self.x = (xs + 0.5) / SCALE
        self.y = (ys + 0.5) / SCALE
        self.rgb = np.zeros((h, w, 3))
        self.a = np.zeros((h, w))

    def ellipse(self, cx, cy, rx, ry):
        return ((self.x - cx) / rx) ** 2 + ((self.y - cy) / ry) ** 2 <= 1.0

    def paint(self, mask, colour, alpha):
        """Source-over. colour is RGB or an (h, w, 3) field; alpha a number or (h, w) field."""
        src_a = np.where(mask, alpha, 0.0)
        colour = np.broadcast_to(colour, self.rgb.shape)
        self.rgb = colour * src_a[..., None] + self.rgb * (1.0 - src_a[..., None])
        self.a = src_a + self.a * (1.0 - src_a)

    def replace(self, mask, colour, alpha):
        """Overwrites, so a translucent face does not stack on the layers under it."""
        colour = np.broadcast_to(colour, self.rgb.shape)
        src_a = np.broadcast_to(alpha, self.a.shape)
        self.rgb = np.where(mask[..., None], colour * src_a[..., None], self.rgb)
        self.a = np.where(mask, src_a, self.a)

    def ramp(self, y0, y1):
        return np.clip((self.y - y0) / (y1 - y0), 0.0, 1.0)

    def image(self):
        def shrink(channel):
            return channel.reshape(HEIGHT, SCALE, WIDTH, SCALE).mean(axis=(1, 3))

        alpha = shrink(self.a)
        rgb = np.stack([shrink(self.rgb[..., i]) for i in range(3)], axis=-1)
        rgb = np.where(alpha[..., None] > 1e-6, rgb / np.maximum(alpha[..., None], 1e-6), 1.0)
        out = np.dstack([np.clip(rgb, 0, 1), np.clip(alpha, 0, 1)])
        return Image.fromarray(np.round(out * 255).astype(np.uint8), "RGBA")


def shapes(c):
    cx = WIDTH / 2.0
    body_h = HEIGHT - TOP - LIP
    cy = TOP + body_h / 2.0
    rx, ry = WIDTH / 2.0, body_h / 2.0
    top_disc = c.ellipse(cx, cy, rx, ry)
    lip_disc = c.ellipse(cx, cy + LIP, rx, ry)
    face = c.ellipse(cx, cy, rx - RIM, ry - RIM)
    return cx, cy, rx, ry, top_disc, lip_disc, face


def light_disc():
    c = Canvas()
    cx, cy, rx, ry, top_disc, lip_disc, face = shapes(c)
    c.paint(lip_disc, hex_rgb("#AAB3C1"), 0.95)
    c.replace(top_disc, hex_rgb("#C9D0DA"), 0.97)
    t = c.ramp(cy, cy + ry)[..., None]
    fill = hex_rgb("#EEF1F5") * (1 - t) + hex_rgb("#DCE1EA") * t
    c.replace(face, fill, 0.85)
    gloss = c.ellipse(cx, cy - ry * 0.36, rx * 0.74, ry * 0.46) & face
    fade = 1.0 - c.ramp(cy - ry * 0.82, cy + ry * 0.10)
    c.paint(gloss, hex_rgb("#FFFFFF"), 0.25 + 0.65 * fade)
    return c.image()


def glass_disc():
    c = Canvas()
    cx, cy, rx, ry, top_disc, lip_disc, face = shapes(c)
    c.paint(lip_disc, hex_rgb("#8F9BB0"), 0.35)
    c.replace(top_disc, hex_rgb("#FFFFFF"), 0.95)
    t = c.ramp(cy - ry, cy + ry)
    c.replace(face, hex_rgb("#FFFFFF"), 0.44 - 0.09 * t)
    # Top highlight: a crescent between two offset ellipses.
    outer = c.ellipse(cx, cy - ry * 0.10, rx * 0.80, ry * 0.76)
    inner = c.ellipse(cx, cy + ry * 0.12, rx * 0.88, ry * 0.76)
    crescent = outer & ~inner & face
    c.paint(crescent, hex_rgb("#FFFFFF"), 0.75 * (1.0 - c.ramp(cy - ry * 0.86, cy - ry * 0.20)) + 0.10)
    # Faint reflection along the bottom.
    low_outer = c.ellipse(cx, cy + ry * 0.06, rx * 0.80, ry * 0.80)
    low_inner = c.ellipse(cx, cy - ry * 0.08, rx * 0.86, ry * 0.80)
    reflection = low_outer & ~low_inner & face
    c.paint(reflection, hex_rgb("#FFFFFF"), 0.45 * c.ramp(cy + ry * 0.35, cy + ry * 0.86))
    return c.image()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, default=DEFAULT_OUT)
    args = parser.parse_args()
    args.out.mkdir(parents=True, exist_ok=True)
    for name, build in (("btn_booster_light.png", light_disc), ("btn_booster_glass.png", glass_disc)):
        path = args.out / name
        build().save(path)
        print(path)


if __name__ == "__main__":
    main()
