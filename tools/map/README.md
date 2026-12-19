# Map tools

Offline Python scripts that build the map textures in `Unity/Assets/_Project/Art/Map/`.
They are not part of the game; run them only when the map changes.

Requirements: Python 3, `numpy`, `Pillow` (and `shapely` for `build_id_map.py`, which reads the Natural Earth GeoJSON files from the folder given as its first argument).

| Script | Output | Data |
|---|---|---|
| `build_id_map.py` | `provinces_id.png`, the province ID map (one colour per province) | Natural Earth 10m (public domain) |
| `build_terrain.py` | `map_terrain.png`, shaded relief for land and depth-coloured water | AWS Terrain Tiles, zoom 7 |

```
python build_terrain.py ../../Unity/Assets/_Project/Art/Map/provinces_id.png ../../Unity/Assets/_Project/Art/Map/map_terrain.png tiles
```

`build_terrain.py` takes the water mask from `provinces_id.png`, so it must be re-run after the
ID map changes. Both images use the same grid: equirectangular, lon 13–35° E, lat 35.2–48.6° N,
2048 px wide.

## Attribution

Elevation and bathymetry: Terrain Tiles on AWS (https://registry.opendata.aws/terrain-tiles/),
from SRTM, GMTED, ETOPO1 and other sources; see
https://github.com/tilezen/joerd/blob/master/docs/attribution.md. Borders and coastlines:
Natural Earth (public domain).
