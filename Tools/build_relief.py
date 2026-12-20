#!/usr/bin/env python3
"""Builds the regional map's relief data under Assets/WarsOfTheNomads/Campaign/UI/Resources/.

Elevation: Mapzen Terrain Tiles on AWS Open Data (terrarium encoding), which combine SRTM, GMTED2010 and ETOPO1.
https://registry.opendata.aws/terrain-tiles/
Colour: NASA Blue Marble Next Generation, from NASA GIBS (public domain imagery). https://gibs.earthdata.nasa.gov/

Two outputs, both rows from south to north in the data and top = north in the PNG:
  KhorasanGround.png    TW x TH RGBA. Ground colour with snow, woodland and relief shading baked in per pixel; water pixels hold the
                        sea colour; alpha is land coverage (blurred), used to keep borders off the sea.
  KhorasanRelief.bytes  int32 width, int32 height, then width*height little-endian int16 metres (water = -32768), then
                        width*height bytes of woodland flags (1 = place trees). This is only the mesh; detail lives in the texture.
Realm borders and tints are not baked: the game draws them per pixel on the GPU from Realms1035.cs.
Needs Python 3 with numpy and network access for the first run; downloads are cached in the first argument (default /tmp/relief-tiles).
"""
import math, os, struct, sys, urllib.request, zlib
import numpy as np

LON0, LON1, LAT0, LAT1 = 38.0, 68.0, 29.5, 43.0  # Keep in step with RealmTerrain.cs.
TW, TH = 2048, 1152           # Ground texture; the aspect matches the map's squeezed 24.1 x 13.5 units.
W, H = 512, 288               # Mesh vertices.
ZOOM = 7                      # Terrarium tiles, about 1 km a pixel here.
SQUEEZE, LIFT = .804, 20 / 111000  # Same as RealmTerrain.cs: longitude squeeze, and metres to world units with 20x exaggeration.
CACHE = sys.argv[1] if len(sys.argv) > 1 else "/tmp/relief-tiles"
RES = os.path.join(os.path.dirname(__file__), "..", "Assets", "WarsOfTheNomads", "Campaign", "UI", "Resources")
SEA = np.array([126, 168, 173], np.float32) / 255

def png_rgb(data):
    assert data[:8] == b"\x89PNG\r\n\x1a\n"
    pos, idat, w = 8, b"", 0
    while pos < len(data):
        n, kind = struct.unpack(">I4s", data[pos:pos + 8]); body = data[pos + 8:pos + 8 + n]; pos += 12 + n
        if kind == b"IHDR":
            w, h, depth, colour, _, _, lace = struct.unpack(">IIBBBBB", body)
            assert depth == 8 and colour in (2, 6) and lace == 0
            bpp = 3 if colour == 2 else 4
        elif kind == b"IDAT": idat += body
    raw, stride, rows, prev = zlib.decompress(idat), w * bpp, [], bytearray(w * bpp)
    for y in range(h):
        f = raw[y * (stride + 1)]; line = bytearray(raw[y * (stride + 1) + 1:(y + 1) * (stride + 1)])
        for i in range(stride):
            a = line[i - bpp] if i >= bpp else 0; b = prev[i]; c = prev[i - bpp] if i >= bpp else 0
            if f == 1: line[i] = (line[i] + a) & 255
            elif f == 2: line[i] = (line[i] + b) & 255
            elif f == 3: line[i] = (line[i] + (a + b) // 2) & 255
            elif f == 4:
                p = a + b - c; pa, pb, pc = abs(p - a), abs(p - b), abs(p - c)
                line[i] = (line[i] + (a if pa <= pb and pa <= pc else b if pb <= pc else c)) & 255
        rows.append(line); prev = line
    return np.frombuffer(b"".join(rows), np.uint8).reshape(h, w, bpp)

def write_png(path, rgba):
    h, w, _ = rgba.shape
    raw = b"".join(b"\x00" + rgba[y].tobytes() for y in range(h))
    def chunk(kind, body): return struct.pack(">I", len(body)) + kind + body + struct.pack(">I", zlib.crc32(kind + body))
    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))

def fetch(url, path):
    if not os.path.exists(path):
        os.makedirs(os.path.dirname(path), exist_ok=True)
        urllib.request.urlretrieve(url, path)
    return open(path, "rb").read()

# ---- Elevation: a mosaic of terrarium tiles, sampled bilinearly in Web Mercator.
N = 2 ** ZOOM
def merc_y(lat): return (1 - np.arcsinh(np.tan(np.radians(lat))) / np.pi) / 2
tx0, tx1 = int((LON0 + 180) / 360 * N), int((LON1 + 180) / 360 * N)
ty0, ty1 = int(merc_y(LAT1) * N), int(merc_y(LAT0) * N)
mosaic = np.zeros(((ty1 - ty0 + 1) * 256, (tx1 - tx0 + 1) * 256), np.float32)
for ty in range(ty0, ty1 + 1):
    for tx in range(tx0, tx1 + 1):
        a = png_rgb(fetch(f"https://s3.amazonaws.com/elevation-tiles-prod/terrarium/{ZOOM}/{tx}/{ty}.png", os.path.join(CACHE, f"{ZOOM}-{tx}-{ty}.png"))).astype(np.float32)
        mosaic[(ty - ty0) * 256:(ty - ty0 + 1) * 256, (tx - tx0) * 256:(tx - tx0 + 1) * 256] = a[..., 0] * 256 + a[..., 1] + a[..., 2] / 256 - 32768
print("elevation mosaic", mosaic.shape)

def elevation(lon, lat):
    """Metres at 1-D lon and lat arrays; returns [len(lat), len(lon)]."""
    fx = ((lon + 180) / 360 * N - tx0) * 256 - .5
    fy = (merc_y(lat) * N - ty0) * 256 - .5
    x0 = np.clip(np.floor(fx).astype(int), 0, mosaic.shape[1] - 2); y0 = np.clip(np.floor(fy).astype(int), 0, mosaic.shape[0] - 2)
    u = np.clip(fx - x0, 0, 1)[None, :]; v = np.clip(fy - y0, 0, 1)[:, None]
    Y0, X0 = y0[:, None], x0[None, :]
    return ((1 - v) * ((1 - u) * mosaic[Y0, X0] + u * mosaic[Y0, X0 + 1]) + v * ((1 - u) * mosaic[Y0 + 1, X0] + u * mosaic[Y0 + 1, X0 + 1])).astype(np.float32)

def water_rule(lon, lat, h):
    lon, lat = lon[None, :], lat[:, None]
    return ((lon > 46.5) & (lon < 55.2) & (lat > 36.4) & (h <= -26.5)) | ((lon > 47.3) & (lat < 30.8) & (h <= 0)) | ((lon < 42.2) & (lat > 40.8) & (h <= 0))

def blur(a):
    p = np.pad(a, 1, mode="edge")
    return sum(p[1 + dy:1 + dy + a.shape[0], 1 + dx:1 + dx + a.shape[1]] for dy in (-1, 0, 1) for dx in (-1, 0, 1)) / 9

# ---- Ground texture. Texel centres: u = (i + .5) / TW.
lon = LON0 + (np.arange(TW) + .5) / TW * (LON1 - LON0)
lat = LAT0 + (np.arange(TH) + .5) / TH * (LAT1 - LAT0)
E = elevation(lon, lat)
bm_png = fetch("https://gibs.earthdata.nasa.gov/wms/epsg4326/best/wms.cgi?SERVICE=WMS&REQUEST=GetMap&VERSION=1.3.0"
    f"&LAYERS=BlueMarble_NextGeneration&STYLES=&CRS=EPSG:4326&BBOX={LAT0},{LON0},{LAT1},{LON1}&WIDTH={TW}&HEIGHT={TH}&FORMAT=image/png", os.path.join(CACHE, f"bluemarble-{TW}x{TH}.png"))
bm = np.flipud(png_rgb(bm_png)[..., :3]).astype(np.float32)  # Now south to north.
r, g, b = bm[..., 0], bm[..., 1], bm[..., 2]
water = water_rule(lon, lat, E) | ((b > r + 8) & (r < 70)) | (r + g + b < 48)  # Seas by elevation; lakes by colour, including the near-black ones.
forest = (g >= r + 2) & (g > b + 14) & (r + g + b < 205) & ~water

ground = bm / 255 * np.array([1.2, 1.2, 1.17], np.float32) + np.array([.04, .04, .03], np.float32)  # Lifted: the source is darker than a readable map.
wood = np.array([74, 104, 58], np.float32) / 255
ground = np.where(forest[..., None], ground * .45 + wood * .55, ground)
snow = np.clip((E - 3000) / 600, 0, 1)[..., None]
ground = ground * (1 - snow) + np.array([240, 238, 232], np.float32) / 255 * snow

land = np.maximum(E, 0)
land = blur(land)  # Calms single-pixel speckle before taking slopes.
dx, dz = (LON1 - LON0) * SQUEEZE / TW, (LAT1 - LAT0) / TH
slope_x = np.gradient(land, dx, axis=1) * LIFT; slope_z = np.gradient(land, dz, axis=0) * LIFT
light = np.array([-.5, .7, .5]); light /= np.linalg.norm(light)
normal = np.stack([-slope_x, np.ones_like(slope_x), -slope_z], axis=-1)
normal /= np.linalg.norm(normal, axis=-1, keepdims=True)
shade = np.clip(.5 + .68 * (normal @ light), .5, 1.18).astype(np.float32)
colour = np.clip(ground * shade[..., None], 0, 1)
colour[water] = SEA

coverage = 1 - blur(blur(water.astype(np.float32)))
rgba = np.empty((TH, TW, 4), np.uint8)
rgba[..., :3] = np.round(colour * 255); rgba[..., 3] = np.round(np.clip(coverage, 0, 1) * 255)
write_png(os.path.join(RES, "KhorasanGround.png"), np.flipud(rgba))

# ---- Mesh: heights and woodland flags on a coarser grid.
mlon = LON0 + np.arange(W) / (W - 1) * (LON1 - LON0)
mlat = LAT0 + np.arange(H) / (H - 1) * (LAT1 - LAT0)
M = elevation(mlon, mlat)
wet = water_rule(mlon, mlat, M)
metres = np.where(wet, -32768, np.clip(np.round(M), 0, 32767)).astype("<i2")
ti = np.clip(((mlon - LON0) / (LON1 - LON0) * TW).astype(int), 0, TW - 1); tj = np.clip(((mlat - LAT0) / (LAT1 - LAT0) * TH).astype(int), 0, TH - 1)
trees = (forest[tj[:, None], ti[None, :]] & ~wet).astype(np.uint8)
with open(os.path.join(RES, "KhorasanRelief.bytes"), "wb") as f:
    f.write(struct.pack("<ii", W, H)); f.write(metres.tobytes()); f.write(trees.tobytes())

print(f"ground {TW}x{TH}, mesh {W}x{H}, water {int(wet.sum())} vertices, woodland {int(trees.sum())}, land {int(M[~wet].min())}..{int(M[~wet].max())} m")
for name, lo, la in [("Baghdad", 44.37, 33.31), ("Rayy", 51.44, 35.59), ("Nishapur", 58.80, 36.21), ("Merv", 62.19, 37.66), ("Damavand", 52.11, 35.95), ("Caspian", 51.0, 39.0)]:
    print(name, round(float(elevation(np.array([lo]), np.array([la]))[0, 0])))
