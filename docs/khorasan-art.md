# Art notes: the Nasa frontier, c. 1035

This camp is a composite on the northern edge of Khorasan, not a reconstruction of Nishapur or a surveyed site. Preserve the existing felt households. Treat the contrast between watered ground, gravel, dry grazing and the mountain front as the visual signature. The broader landscape reference is the frontier belt of Nasa, Abivard and Farava near the Kopet Dagh; [Bosworth, *Farāva*](https://www.iranicaonline.org/articles/farava/) describes its relationship to the mountains and desert. The creek, hill shapes, household arrangement and palette are invented.

| Subject | Historical anchor | Art decision and limit |
|---|---|---|
| Mounted archers | [Bosworth, *Army in Islamic Iran*](https://www.iranicaonline.org/articles/army-ii/) describes mobile Turkmen mounted archers. | Give the archer a distinct curved bow and separate quiver silhouette. Three archers in this five-person party is a playtest choice, not a historical ratio. The archers are the Blender model described below; the retainers stay code-built. |
| Riders’ clothing | [Bayhaqi’s account of Tughril at Nishapur](https://ganjoor.net/beyhaghi/tarikh/jeld9/sh6) describes a coat, head wrap and felt boots for a named leader in 1038. [Bosworth on court appearance](https://www.iranicaonline.org/articles/courts-and-courtiers-iii/) discusses Tughril’s bow and arrows. | Use belted, overlapping coats, boots and varied headwear rather than five matching uniforms. Do not present the leader’s outfit as normal dress for every household. Dyes and individual costumes here are artistic choices. |
| Swords and fittings | [Excavated sword from Nishapur, The Met](https://www.metmuseum.org/art/collection/search/449855), **9th century**, and [local belt fitting](https://www.metmuseum.org/art/collection/search/449960), **10th–11th century**. | The earlier sword is a reference for contrasting metal and scabbard surfaces, not a model attributable to the 1035 party. Retainers have readable swords, crossguards and scabbards; no claim of a single Seljuk pattern. |

All meshes are original stylized game assets. No museum images or third-party models are included. These are visual and geographic references, not evidence of this exact camp, troop composition or equipment set.

## Horse archer model

`Tools/blender/horse_archer.py` builds the mounted archer in Blender and exports `Assets/WarsOfTheNomads/Art/Units/HorseArcher.fbx`. It is original, low-poly, faceted and vertex-coloured to match the code-built riders (about 1,600 triangles, 21 bones), with a curved bow in the left hand, a quiver of three arrows, a saddle cloth and bridle. The horse and rider are authored in Unity's axes; the script mirrors X once so the exporter's own mirroring lands the bow on the rider's left.

The rig has a root, a body bob, neck, head, tail, two-segment legs, a rider with hips, torso, head and two-segment arms, and a bow bone that counter-rotates so the stave stays upright. Clips are `Idle`, `Gallop` and `Shoot` (draw and release). The game plays idle and gallop; nothing triggers `Shoot` yet. After re-exporting, **Wars of the Nomads → Rebuild horse archer prefab** refreshes the clip list, the animator controller and `Art/Resources/HorseArcher.prefab`, which `ValleyArt` loads.

Limits: all three archers share one coat and horse colour; the bow string does not stretch when drawn; the rider's gear is a general steppe-archer kit, not a documented 1035 outfit (see the table above).

## Regional map relief

The regional map's terrain is real elevation, not drawn. `Tools/build_relief.py` downloads [Mapzen Terrain Tiles from the AWS Open Data registry](https://registry.opendata.aws/terrain-tiles/) (a blend of SRTM, GMTED2010 and ETOPO1) at about 1 km a pixel, and [NASA Blue Marble Next Generation imagery from NASA GIBS](https://gibs.earthdata.nasa.gov/), for longitude 38–68°E and latitude 29.5–43°N. It writes two files into `Assets/WarsOfTheNomads/Campaign/UI/Resources/`:

- `KhorasanGround.png`, a 2048 × 1152 texture. Ground colour (deserts, salt flats, steppe, Caspian forests), snow, woodland and relief shading are computed per pixel, and coastlines come from a water mask at the same resolution. Water is found by elevation for the seas and by colour for lakes.
- `KhorasanRelief.bytes`, the 512 × 288 mesh heights and tree flags. The mesh carries the shape only; the detail lives in the texture.

Realm tints and border lines are not baked. At load, `RealmTerrain.cs` paints them over the ground in one GPU pass (`RealmCompose.shader`) from the holdings in `Realms1035.cs`, so the borders stay sharp pixel by pixel. Run `python3 Tools/build_relief.py` to rebuild; it needs Python 3 with numpy and network access for the first run (tiles are cached in `/tmp/relief-tiles`). Cells that read as dense green get small tree markers; these mark woodland in general, not surveyed forest.

The relief and the colours are modern: today's irrigation, reservoirs and dried lakes are in the image. Shorelines, rivers and the Caspian's level differed in the 11th century, and the map does not show them. City markers use the modern coordinates of the medieval sites. The camp's pasture, meadow and market are game places set near Nasa, not located sites. Realm borders and their sources are described in [realms-1035.md](realms-1035.md).

## Settlement models on the regional map

`Tools/blender/settlement.py` builds three static, vertex-coloured models into `Assets/WarsOfTheNomads/Art/Resources/Settlements/`: **City** (about 5,400 triangles), **Town** (about 750) and **Camp** (about 1,600). `MapSettlements.cs` stands one on the relief at each pin; the pin stays on top as the caption and tap target.

- **City:** a walled enclosure with crenellated round corner towers, a gate in the south wall, a citadel at the back, a domed mosque with a minaret, flat-roofed houses and a few cypresses. Major sites get it; the rest get a Town, which is houses, a small mosque and a garden wall.
- **Camp:** felt yurts with their doors to the south, a tether line with horses, a fire and a flock.
- **Limits:** these are general medieval Khorasan types, not any one site, and no city is modelled from its own plan. A site's name only varies its width and turn. The turquoise dome, the mud-brick colours and the felt-and-red-belt yurts are artistic choices. Every major city currently shows the same layout.
- **Performance:** not measured on a device. Zoom in the simulator responded with a delay of a few seconds once the models were added; a lower-detail city for far zoom is the likely first fix.
