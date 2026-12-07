"""Generates a seamless 512x512 stylized vertical rock-striation texture for triplanar cliff shading.

Usage: python Tools/UI/make_cliff_rock_texture.py [--out FILE.png]
"""

import argparse
from pathlib import Path

import numpy as np
from PIL import Image

SIZE = 512
DEFAULT_OUT = Path(__file__).resolve().parents[2] / "Assets/CatExpress/Art/Textures/CliffRockStriations.png"


def smoothstep(edge0: float, edge1: float, x: np.ndarray) -> np.ndarray:
    t = np.clip((x - edge0) / (edge1 - edge0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def build_rock_texture() -> Image.Image:
    coords = np.linspace(0.0, 1.0, SIZE, endpoint=False, dtype=np.float32)
    u, v = np.meshgrid(coords, coords)  # u = horizontal, v = vertical
    tau = 2.0 * np.pi

    # Gentle vertical wobble so ribs feel hand-carved rather than ruled stripes.
    warp_u = (
        0.022 * np.sin(tau * (1.0 * v + 2.0 * u))
        + 0.011 * np.cos(tau * (3.0 * v - 1.0 * u + 0.35))
        + 0.005 * np.sin(tau * (6.0 * v + 4.0 * u + 0.7))
    )
    uu = u + warp_u

    # Broad vertical rock ribs and secondary ridges (integer harmonics for seamless tiling).
    rib1 = 0.5 + 0.5 * np.cos(tau * (5.0 * uu + 0.12))
    rib2 = 0.5 + 0.5 * np.cos(tau * (9.0 * uu + 0.43 + 0.15 * np.sin(tau * v)))
    rib3 = 0.5 + 0.5 * np.cos(tau * (15.0 * uu + 0.71))

    # Crisp toon facet steps across each rib.
    facet = 0.55 * smoothstep(0.25, 0.75, rib1) + 0.30 * smoothstep(0.30, 0.70, rib2) + 0.15 * smoothstep(0.35, 0.65, rib3)
    bands = np.floor(facet * 4.0) / 3.0
    toon_facet = 0.65 * bands + 0.35 * facet

    # Narrow dark vertical crack lines at rib troughs.
    crack1 = 1.0 - smoothstep(0.0, 0.11, np.abs(np.sin(tau * (2.5 * uu + 0.06))))
    crack2 = 1.0 - smoothstep(0.0, 0.075, np.abs(np.sin(tau * (4.5 * uu + 0.215 + 0.08 * np.sin(tau * v)))))
    cracks = np.maximum(crack1 * 0.90, crack2 * 0.55)

    # Subtle horizontal strata breaks (interrupted by vertical ribs so it never looks like a horizontal road).
    strata_wave = np.abs(np.sin(tau * (3.0 * v + 0.08 * np.sin(tau * 4.0 * u))))
    strata_mask = smoothstep(0.25, 0.75, rib1)
    strata = (1.0 - smoothstep(0.0, 0.06, strata_wave)) * strata_mask * 0.45

    value = 0.84 + 0.16 * toon_facet - 0.30 * cracks - 0.16 * strata
    value = np.clip(value, 0.42, 1.0)
    rgb = np.repeat((value * 255.0 + 0.5).astype(np.uint8)[:, :, None], 3, axis=2)
    return Image.fromarray(rgb, mode="RGB")


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", type=Path, default=DEFAULT_OUT)
    args = parser.parse_args()
    args.out.parent.mkdir(parents=True, exist_ok=True)
    img = build_rock_texture()
    img.save(args.out)
    print(f"Wrote {args.out} ({img.size[0]}x{img.size[1]})")


if __name__ == "__main__":
    main()
