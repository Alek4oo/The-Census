"""Builds map_terrain.png: shaded relief for land and depth-coloured water, on the same grid as
provinces_id.png (equirectangular, lon 13-35 E, lat 35.2-48.6 N, 2048 px wide).

Elevation: AWS Terrain Tiles (Mapzen terrarium format, zoom 7), which include bathymetry.
Water mask: black (#000000) pixels of provinces_id.png, so water matches the click map exactly.

Usage: python build_terrain.py <provinces_id.png> <out.png> [tile cache dir]
"""
import math, os, sys, urllib.request
import numpy as np
from PIL import Image

LON0, LON1, LAT0, LAT1 = 13.0, 35.0, 35.2, 48.6
Z = 7
TILE_URL = "https://s3.amazonaws.com/elevation-tiles-prod/terrarium/{z}/{x}/{y}.png"

id_path, out_path = sys.argv[1], sys.argv[2]
cache = sys.argv[3] if len(sys.argv) > 3 else "tiles"
os.makedirs(cache, exist_ok=True)

ids = np.asarray(Image.open(id_path).convert("RGB"))
H, W = ids.shape[:2]
water = (ids == 0).all(axis=2)

# Pixel centres -> lon/lat (same formula as build_id_map.py).
lon = LON0 + (np.arange(W) + 0.5) / W * (LON1 - LON0)
lat = LAT1 - (np.arange(H) + 0.5) / H * (LAT1 - LAT0)
n = 2 ** Z
gx = (lon + 180.0) / 360.0 * n * 256                       # global mercator pixel x
lr = np.radians(lat)
gy = (1 - np.log(np.tan(lr) + 1 / np.cos(lr)) / math.pi) / 2 * n * 256

tx0, tx1 = int(gx.min() // 256), int(gx.max() // 256) + 1
ty0, ty1 = int(gy.min() // 256), int(gy.max() // 256) + 1
mosaic = np.zeros(((ty1 - ty0 + 1) * 256, (tx1 - tx0 + 1) * 256), np.float32)
for ty in range(ty0, ty1 + 1):
    for tx in range(tx0, tx1 + 1):
        path = os.path.join(cache, f"{Z}_{tx}_{ty}.png")
        if not os.path.exists(path):
            urllib.request.urlretrieve(TILE_URL.format(z=Z, x=tx, y=ty), path)
        t = np.asarray(Image.open(path).convert("RGB")).astype(np.float32)
        elev = t[..., 0] * 256 + t[..., 1] + t[..., 2] / 256 - 32768
        mosaic[(ty - ty0) * 256:(ty - ty0 + 1) * 256, (tx - tx0) * 256:(tx - tx0 + 1) * 256] = elev

# Bilinear sample of the mosaic at every output pixel.
X, Y = np.meshgrid(gx - tx0 * 256 - 0.5, gy - ty0 * 256 - 0.5)
x0 = np.clip(np.floor(X).astype(int), 0, mosaic.shape[1] - 2)
y0 = np.clip(np.floor(Y).astype(int), 0, mosaic.shape[0] - 2)
fx, fy = X - x0, Y - y0
e = (mosaic[y0, x0] * (1 - fx) * (1 - fy) + mosaic[y0, x0 + 1] * fx * (1 - fy)
     + mosaic[y0 + 1, x0] * (1 - fx) * fy + mosaic[y0 + 1, x0 + 1] * fx * fy)

# Hillshade (light from the north-west, 45 degrees up), relief exaggerated.
EXAGGERATION = 4.0
dx_m = (LON1 - LON0) / W * 111320 * np.cos(np.radians(lat))[:, None]
dy_m = (LAT1 - LAT0) / H * 110540
land_e = np.where(water, np.maximum(e, 0), e)
gy_, gx_ = np.gradient(land_e * EXAGGERATION)
slope_x, slope_y = gx_ / dx_m, gy_ / dy_m
az, alt = math.radians(315), math.radians(45)
# Image rows go south, so the north component of the gradient is -slope_y.
nx, ny, nz = -slope_x, slope_y, np.ones_like(slope_x)
norm = np.sqrt(nx ** 2 + ny ** 2 + nz ** 2)
lx, ly, lz = math.cos(alt) * math.sin(az), math.cos(alt) * math.cos(az), math.sin(alt)
shade = np.clip((nx * lx + ny * ly + nz * lz) / norm, 0, 1)

out = np.zeros((H, W, 3), np.float32)
# Land: grey shade, flat ground = sin(45 deg) ~ 0.707; the shader divides by that.
out[~water] = shade[~water, None]
# Water: shallow -> deep ramp, with a little of the sea-floor relief.
depth = np.clip(-e, 0, None)
t = np.clip(np.sqrt(depth / 3000.0), 0, 1)[..., None]
shallow = np.array([0.53, 0.68, 0.76]); deep = np.array([0.16, 0.29, 0.43])
lake = (e > 0) & water                                         # lakes sit above sea level
water_rgb = shallow * (1 - t) + deep * t
water_rgb = water_rgb * (0.92 + 0.16 * (shade[..., None] - 0.707))
water_rgb[lake] = np.array([0.50, 0.66, 0.74])
out[water] = water_rgb[water]

Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8)).save(out_path, optimize=True)
print(f"{out_path}: {W}x{H}, elevation {e.min():.0f}..{e.max():.0f} m, water {water.mean():.1%}")
