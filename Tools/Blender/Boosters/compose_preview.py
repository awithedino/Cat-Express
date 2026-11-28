"""Outlines the raw Blender renders with #000146 and composes a preview sheet
alongside Magic Sort's 2D ver booster button (`btn_booster 1.png` + `ico_num.png`).
"""
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont

OUT_DIR = Path(__file__).resolve().parent
BTN_BLUE = Path(r"E:\Sonat\Magic-Sort\Assets\_MagicWater\2D ver\Ingame\btn_booster 1.png")
BADGE_RED = Path(r"E:\Sonat\Magic-Sort\Assets\_MagicWater\2D ver\Ingame\ico_num.png")
FONT_PATH = Path(r"A:\project game\Cat Express\Assets\CatExpress\Art\Fonts\Mikado\HVD Fonts  MikadoBlack.otf")

OUTLINE_RGB = np.array([0, 1, 70], dtype=np.float32)  # #000146 matching 2D ver icons
OUTLINE_RADIUS_512 = 13.5  # smooth ~6.7px border at final 256px sprite
FINAL_SIZE = 256


def edt_1d_sq(f):
    """Felzenszwalb-Huttenlocher exact 1D squared Euclidean distance transform."""
    n = f.shape[0]
    v = np.zeros(n, dtype=np.int32)
    z = np.zeros(n + 1, dtype=np.float32)
    k = 0
    z[0] = -1e12
    z[1] = 1e12
    for q in range(1, n):
        while True:
            r = v[k]
            s = ((f[q] + q * q) - (f[r] + r * r)) / (2.0 * (q - r))
            if s <= z[k]:
                k -= 1
            else:
                break
        k += 1
        v[k] = q
        z[k] = s
        z[k + 1] = 1e12
    out = np.empty(n, dtype=np.float32)
    k = 0
    for q in range(n):
        while z[k + 1] < q:
            k += 1
        d = q - v[k]
        out[q] = d * d + f[v[k]]
    return out


def edt_2d(inside_mask):
    h, w = inside_mask.shape
    big = 1e9
    f = np.where(inside_mask, 0.0, big).astype(np.float32)
    tmp = np.empty_like(f)
    for y in range(h):
        tmp[y, :] = edt_1d_sq(f[y, :])
    out = np.empty_like(f)
    for x in range(w):
        out[:, x] = edt_1d_sq(tmp[:, x])
    return np.sqrt(out)


def outline_and_crop(raw_path, out_path):
    raw = Image.open(raw_path).convert("RGBA")
    arr = np.asarray(raw, dtype=np.float32)
    alpha = arr[:, :, 3] / 255.0

    # Smooth Euclidean distance outside the solid foreground alpha
    dist = edt_2d(alpha >= 0.45)
    # Feather outer border over 1.8px at 512px for clean anti-aliasing
    outline_alpha = np.clip((OUTLINE_RADIUS_512 + 0.9 - dist) / 1.8, 0.0, 1.0)

    # Composite foreground (straight alpha) over solid #000146 outline silhouette
    out_a = np.maximum(outline_alpha, alpha)
    out_rgb = np.empty((arr.shape[0], arr.shape[1], 3), dtype=np.float32)
    fg_a = alpha[:, :, None]
    out_rgb[:] = arr[:, :, :3] * fg_a + OUTLINE_RGB[None, None, :] * (1.0 - fg_a)

    rgba = np.zeros_like(arr)
    rgba[:, :, :3] = np.clip(out_rgb, 0, 255)
    rgba[:, :, 3] = np.clip(out_a * 255.0, 0, 255)
    outlined = Image.fromarray(rgba.astype(np.uint8), "RGBA")

    # Tight bbox crop + square pad with consistent 7% breathing margin
    bbox = outlined.getbbox()
    cropped = outlined.crop(bbox)
    cw, ch = cropped.size
    side = int(max(cw, ch) * 1.15)
    square = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    square.paste(cropped, ((side - cw) // 2, (side - ch) // 2), cropped)
    final = square.resize((FINAL_SIZE, FINAL_SIZE), Image.Resampling.LANCZOS)
    final.save(out_path)
    return final


def load_font(size):
    if FONT_PATH.exists():
        return ImageFont.truetype(str(FONT_PATH), size)
    return ImageFont.load_default()


def draw_outlined_text(draw, xy, text, font, fill=(255, 255, 255, 255), outline=(0, 1, 70, 255), stroke=4):
    x, y = xy
    draw.text((x, y), text, font=font, fill=fill, stroke_width=stroke, stroke_fill=outline, anchor="mm")


def main():
    items = [
        ("Crane", "crane_raw.png", "icon_crane.png", "3"),
        ("Station Bell", "station_bell_raw.png", "icon_station_bell.png", "FREE"),
        ("Treat", "treat_raw.png", "icon_treat.png", "2"),
    ]
    icons = []
    for label, raw_name, out_name, badge_txt in items:
        icon = outline_and_crop(OUT_DIR / raw_name, OUT_DIR / out_name)
        icons.append((label, icon, badge_txt))

    # Preview sheet: 1140 x 760 dark navy board showing standalone + in-button HUD mockup
    W, H = 1140, 760
    sheet = Image.new("RGBA", (W, H), (16, 23, 42, 255))
    draw = ImageDraw.Draw(sheet)

    f_title = load_font(34)
    f_label = load_font(28)
    f_sub = load_font(20)
    f_badge = load_font(22)

    draw.text((W // 2, 40), "Blender 3D Booster Icons (256x256 sprites, 0 runtime cost)",
              font=f_title, fill=(235, 244, 255, 255), anchor="mm")

    btn_img = Image.open(BTN_BLUE).convert("RGBA").resize((176, 176), Image.Resampling.LANCZOS)
    badge_img = Image.open(BADGE_RED).convert("RGBA").resize((62, 62), Image.Resampling.LANCZOS)

    cols = [220, 570, 920]
    for cx, (label, icon, badge_txt) in zip(cols, icons):
        # Card behind top standalone preview
        draw.rounded_rectangle((cx - 145, 84, cx + 145, 396), radius=28, fill=(28, 40, 68, 255), outline=(66, 112, 180, 255), width=2)
        sheet.paste(icon, (cx - 128, 96), icon)
        draw.text((cx, 370), label, font=f_label, fill=(255, 255, 255, 255), anchor="mm")

        # Bottom row: realistic HUD circular button mockup
        btn_x, btn_y = cx - 88, 466
        sheet.paste(btn_img, (btn_x, btn_y), btn_img)
        hud_icon = icon.resize((126, 126), Image.Resampling.LANCZOS)
        sheet.paste(hud_icon, (cx - 63, btn_y + 22), hud_icon)

        # Red count badge at bottom-right
        bx, by = btn_x + 118, btn_y + 116
        sheet.paste(badge_img, (bx, by), badge_img)
        draw_outlined_text(draw, (bx + 31, by + 30), badge_txt,
                           load_font(16 if len(badge_txt) > 2 else 26),
                           fill=(255, 255, 255, 255), outline=(92, 6, 6, 255), stroke=3)

    draw.text((W // 2, 434), "In-Game HUD Button Preview (on Magic Sort 2D ver button)",
              font=f_sub, fill=(166, 198, 240, 255), anchor="mm")

    out_sheet = OUT_DIR / "booster_icons_preview.png"
    sheet.save(out_sheet)
    print("Saved preview sheet to", out_sheet)


if __name__ == "__main__":
    main()
