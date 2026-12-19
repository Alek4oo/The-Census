"""Builds provinces_id.png for The Census (M1) from Natural Earth 10m data.

Usage: python build_id_map.py <natural-earth-geojson-dir> <out.png>
Needs: shapely, pillow, numpy. No anti-aliasing: every pixel is exactly one ID colour.
"""
import json, math, sys
import numpy as np
from PIL import Image, ImageDraw
from shapely.geometry import shape, box

SRC, OUT = sys.argv[1], sys.argv[2]
LON0, LON1, LAT0, LAT1 = 13.0, 35.0, 35.2, 48.6
KX = math.cos(math.radians(41.5))
W = 2048
H = int(round(W * (LAT1 - LAT0) / ((LON1 - LON0) * KX)))
SEA, FOREIGN = (0, 0, 0), (128, 128, 128)

COLORS = {1:"BF5656",2:"3D72F2",3:"BBF26D",4:"BF30AD",5:"6DF2DC",6:"F29F3D",7:"7056BF",8:"44F23D",
 9:"F26D9A",10:"308ABF",11:"E7F26D",12:"CC3DF2",13:"56BF8A",14:"F2623D",15:"6D78F2",16:"66BF30",
 17:"F26DC6",18:"3DEBF2",19:"BFA556",20:"8F3DF2",21:"6DF283",22:"BF3042",23:"6DA5F2",24:"BEF23D",25:"BF56BF",
 26:"8921D9",27:"57D97A",28:"A6191B",29:"577FD9",30:"8FD921",31:"A6429B",32:"21D9B7",33:"D99B57"}

SEEDS = {
 1:[(28.97,41.01),(28.46,41.14),(27.5,40.98)],
 2:[(26.56,41.68),(27.22,41.73),(25.4,41.12),(25.87,40.85),(27.47,42.5),(26.5,42.48),(25.55,41.93)],
 3:[(24.75,42.14),(24.33,42.19),(25.63,42.42),(24.7,41.58),(25.37,41.65)],
 4:[(23.32,42.7),(22.69,42.28),(21.9,43.32),(22.59,43.15),(23.1,42.0),(21.95,43.0),(21.9,42.55)],
 5:[(22.88,43.99),(23.2,43.4),(23.55,43.2),(22.28,43.9)],
 6:[(24.62,43.42),(25.63,43.08),(24.71,43.14),(25.3,42.87),(25.35,43.6)],
 7:[(27.26,44.12),(25.97,43.85),(26.92,43.27),(27.91,43.21),(27.83,43.57),(28.63,44.18),(28.8,45.18),(26.52,43.53)],
 8:[(22.94,40.64),(23.55,41.09),(24.15,41.15),(24.41,40.94),(23.44,40.38),(22.87,41.0),(22.2,40.52),(22.64,41.44),(22.5,41.14),(23.27,41.56)],
 9:[(21.33,41.03),(20.8,41.12),(21.27,40.52),(21.4,40.78),(20.78,40.62),(21.55,41.35),(21.79,40.3)],
 10:[(21.43,42.0),(21.71,42.13),(22.18,42.08),(22.2,41.74),(20.74,42.21),(21.17,42.67),(20.97,42.0),(21.78,41.72),(20.29,42.66)],
 11:[(21.43,38.37),(21.83,38.39),(20.85,39.66),(20.98,39.16),(20.75,38.96),(20.14,40.08),(19.49,40.47),(19.95,40.7),(21.41,38.62),(19.56,40.72)],
 12:[(22.42,39.64),(21.77,39.56),(22.95,39.36),(22.43,38.9),(21.92,39.36),(22.38,38.53)],
 13:[(22.37,37.51),(21.73,38.25),(22.8,37.57),(22.11,37.04),(22.43,37.07),(21.44,37.67),(22.93,37.94)],
 14:[(23.6,38.46),(23.73,37.98),(23.32,38.32),(22.87,38.44),(24.42,38.01)],
 15:[(19.51,42.07),(19.64,41.78),(19.82,41.33),(19.45,41.32),(20.08,41.11),(20.42,42.08),(20.43,41.68),(19.2,41.93)],
 16:[(20.46,44.8),(20.93,44.66),(20.91,44.01),(21.26,43.98),(21.19,44.62),(19.69,44.75),(19.89,44.27),(21.33,43.58),(20.35,43.89),(22.1,44.07)],
 17:[(18.41,43.86),(17.19,44.77),(18.67,44.54),(17.9,44.2),(15.87,44.81),(19.84,43.86),(20.51,43.14),(19.36,43.36),(19.75,43.04),(18.78,43.5),(19.21,44.75),(17.0,43.83)],
 18:[(17.81,43.34),(18.34,42.71),(18.11,43.26),(18.53,43.17)],
 19:[(26.1,44.43),(23.8,44.32),(24.87,44.86),(26.02,44.94),(26.82,45.15),(27.96,45.27),(22.66,44.63),(27.37,44.56),(23.27,45.04)],
 20:[(27.59,47.16),(26.25,47.65),(26.91,46.57),(28.05,45.43),(28.86,47.0),(27.93,47.76),(28.19,45.9),(26.67,47.75),(27.18,45.7),(27.73,46.64)],
 21:[(29.06,40.19),(29.98,40.14),(29.51,40.08),(28.88,40.38)],
 22:[(29.92,40.77),(29.02,41.02),(30.4,40.78),(29.27,40.65),(29.6,41.17)],
 23:[(27.88,39.65),(26.41,40.15),(27.24,40.23),(27.02,39.6),(27.97,40.35)],
 24:[(27.14,38.42),(27.85,37.84),(27.43,38.61),(29.09,37.78),(28.36,37.21),(27.18,39.12)],
 25:[(29.98,39.42),(30.54,38.76),(29.4,38.68),(30.52,39.78),(28.98,39.09)],
}

# Country -> provinces it may belong to. Features are assigned whole (majority of nearest seed)
# unless listed in SPLIT, where each pixel takes its nearest seed.
COUNTRY = {
 "Bulgaria":[2,3,4,5,6,7], "Romania":[19,20], "Moldova":[20], "Albania":[9,11,15],
 "Macedonia":[8,9,10], "North Macedonia":[8,9,10], "Kosovo":[10], "Republic of Serbia":[4,5,16,17],
 "Bosnia and Herzegovina":[17,18], "Greece":[2,8,9,11,12,13,14],
}
EXPLICIT = {  # (country, name) -> province id, or 0 = foreign/out of scope
 ("Bulgaria","Haskovo"):3, ("Romania","Constanta"):7, ("Romania","Tulcea"):7,
 ("Turkey","Tekirdag"):1, ("Turkey","Kirklareli"):2, ("Turkey","Edirne"):2,
 ("Turkey","Kocaeli"):22, ("Turkey","Sakarya"):22, ("Turkey","Yalova"):22,
 ("Turkey","Bursa"):21, ("Turkey","Bilecik"):21, ("Turkey","Balikesir"):23, ("Turkey","Çanakkale"):23,
 ("Turkey","Izmir"):24, ("Turkey","Aydin"):24, ("Turkey","Manisa"):26, ("Turkey","Denizli"):27, ("Turkey","Mugla"):27,
 ("Turkey","Antalya"):28, ("Turkey","Isparta"):29, ("Turkey","Burdur"):29, ("Turkey","Konya"):30, ("Turkey","Karaman"):30,
 ("Turkey","Ankara"):31, ("Turkey","Kinkkale"):31, ("Turkey","Bolu"):32, ("Turkey","Düzce"):32, ("Turkey","Zinguldak"):32,
 ("Turkey","Karabük"):32, ("Turkey","Bartın"):32, ("Turkey","Kastamonu"):33, ("Turkey","Sinop"):33, ("Turkey","Çankiri"):33,
 ("Turkey","Kütahya"):25, ("Turkey","Afyonkarahisar"):25, ("Turkey","Usak"):25, ("Turkey","Eskisehir"):25,
 ("Greece","Ayion Oros"):8, ("Greece","Ipeiros"):11, ("Greece","Thessalia"):12, ("Greece","Attiki"):14,
 ("Greece","Peloponnisos"):13, ("Greece","Kentriki Makedonia"):8, ("Greece","Dytiki Makedonia"):9,
 ("Greece","Kriti"):0, ("Greece","Notio Aigaio"):0, ("Greece","Voreio Aigaio"):0, ("Greece","Ionioi Nisoi"):0,
 ("Montenegro","Pljevlja"):17, ("Montenegro","Bijelo Polje"):17, ("Montenegro","Berane"):17,
 ("Montenegro","Rožaje"):17, ("Montenegro","Plav"):17, ("Montenegro","Andrijevica"):17,
 ("Montenegro","Ulcinj"):15, ("Montenegro","Bar"):15,
}
for n in ["Satu Mare","Arad","Bihor","Timis","Caras-Severin","Maramures","Cluj","Bistrita-Nasaud","Salaj",
          "Hunedoara","Covasna","Brasov","Sibiu","Mures","Harghita","Alba"]:
    EXPLICIT[("Romania", n)] = 0
for n in ["Južno-Backi","Južno-Banatski","Severno-Backi","Severno-Banatski","Srednje-Banatski","Sremski","Zapadno-Backi"]:
    EXPLICIT[("Republic of Serbia", n)] = 0
SPLIT = {("Turkey","Istanbul"):[1,22], ("Greece","Anatoliki Makedonia kai Thraki"):[2,8],
         ("Greece","Stereá Elláda"):[12,14], ("Greece","Dytiki Ellada"):[11,13]}

def px(lon, lat):
    return ((lon - LON0) / (LON1 - LON0) * W, (LAT1 - lat) / (LAT1 - LAT0) * H)

def polys(geom):
    g = geom.intersection(box(LON0-1, LAT0-1, LON1+1, LAT1+1))
    if g.is_empty: return []
    return list(g.geoms) if hasattr(g, "geoms") else [g]

def mask_of(geom):
    img = Image.new("L", (W, H), 0); d = ImageDraw.Draw(img)
    for p in polys(geom):
        if p.geom_type != "Polygon" or p.area == 0: continue
        d.polygon([px(*c) for c in p.exterior.coords], fill=1)
        for r in p.interiors: d.polygon([px(*c) for c in r.coords], fill=0)
    return np.array(img, dtype=bool)

ys, xs = np.mgrid[0:H, 0:W]
def nearest(ids, sel):
    pts = [(i, *px(lo, la)) for i in ids for lo, la in SEEDS[i]]
    sx, sy = xs[sel], ys[sel]
    best = np.full(sx.shape, np.inf); out = np.zeros(sx.shape, dtype=np.int32)
    for i, x, y in pts:
        dd = (sx - x) ** 2 + (sy - y) ** 2
        m = dd < best; best[m] = dd[m]; out[m] = i
    return out

label = np.full((H, W), -1, dtype=np.int32)  # -1 sea
countries = json.load(open(f"{SRC}/ne_10m_admin_0_countries.geojson"))["features"]
for f in countries:
    g = shape(f["geometry"])
    if not g.intersects(box(LON0, LAT0, LON1, LAT1)): continue
    label[mask_of(g)] = 0

scope = set(COUNTRY) | {"Turkey", "Montenegro"}
unk = np.zeros((H, W), dtype=bool)
for f in json.load(open(f"{SRC}/ne_10m_admin_1_states_provinces.geojson"))["features"]:
    p = f["properties"]; key = (p["admin"], p["name"])
    if p["admin"] not in scope: continue
    g = shape(f["geometry"])
    if not g.intersects(box(LON0, LAT0, LON1, LAT1)): continue
    m = mask_of(g)
    if not m.any(): continue
    if key in SPLIT:
        label[m] = nearest(SPLIT[key], m)
    elif key in EXPLICIT:
        label[m] = EXPLICIT[key]
    elif p["admin"] in COUNTRY:
        v = nearest(COUNTRY[p["admin"]], m)
        label[m] = np.bincount(v).argmax()
    else:
        label[m] = 0

lakes = json.load(open(f"{SRC}/ne_10m_lakes.geojson"))["features"]
for f in lakes:
    g = shape(f["geometry"])
    if g.intersects(box(LON0, LAT0, LON1, LAT1)) and g.area > 0.01:
        label[mask_of(g)] = -1

# Remove specks: pixels whose 4 neighbours all share another single label take that label.
for _ in range(2):
    up, dn = np.roll(label, 1, 0), np.roll(label, -1, 0)
    lf, rt = np.roll(label, 1, 1), np.roll(label, -1, 1)
    same = (up == dn) & (dn == lf) & (lf == rt) & (up != label)
    label[same] = up[same]

rgb = np.zeros((H, W, 3), dtype=np.uint8)
rgb[label == 0] = FOREIGN
for i, c in COLORS.items():
    rgb[label == i] = tuple(int(c[k:k+2], 16) for k in (0, 2, 4))
Image.fromarray(rgb, "RGB").save(OUT, optimize=True)
counts = {i: int((label == i).sum()) for i in COLORS}
print(W, H, counts)
