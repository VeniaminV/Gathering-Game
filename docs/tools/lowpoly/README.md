# Low-poly models (v0.39)

Most world objects are flat-coloured low-poly models built in Blender from code, so they share one clean, chunky look
(like the blocky houses and trees) and stay light (60-3,800 triangles each, most under 1,000).

- `kit.py` - the building blocks (box, cylinder, cone, rock, roof with shingle rows, beam between two points, ...)
  and the shared colour palette (`PAL`). Every face is coloured by pointing its UVs at one swatch of `Palette.png`.
- `batch1.py`...`batch5.py` - the models, one function each, named like the game key
  (vehicles/street props, furniture/camp stations, places/buildings, nature/resources, held tools).
- Axes: Blender x = right, -y = the front (Unity +z), z = up; the base sits at z = 0.
  Held things stand upright with the handle at the bottom (heads along x).
- `run.py` builds, exports `<Key>.fbx` and renders a preview: `python run.py -- PickupTruck Barrel` or `-- ALL`.
  `sheet.py out.png Key Key...` makes a contact sheet of previews.
- Put the FBX in `Assets/Resources/Models/`. A low-poly model needs no texture of its own: `NewArt.Paint` falls
  back to `Textures/Palette.png` (one shared material). Recoloured variants for the `Skins` keys are `Textures/<Key>_1.png`...
- New colours: add them to the end of `PAL`, then re-save `Palette.png` (`kit.palette_png`) - the order matters.
- `dims.json` - the old CellCog models' sizes, printed next to each new model as a guide.
