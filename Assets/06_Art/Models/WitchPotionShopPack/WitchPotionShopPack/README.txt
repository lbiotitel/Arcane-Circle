WITCH'S POTION SHOP PACK
========================

Build a witch's potion shop: a bubbling green cauldron over a log fire, copper stills and pipes, shelves of glowing potions, skull and mushroom candles, and a cobblestone floor, made for moody scenes with bloom.


QUICK START (DOWNLOAD & INSTALL)
--------------------------------
1. Unzip WitchPotionShopPack.zip anywhere. Keep the folder structure: the meshes find
   their textures through ../../Textures/.
2. Pick your engine:
   Unity   : Drag the Meshes/FBX and Textures folders into your project's
             Assets folder, then follow "Unity" under ENGINE SETUP.
   Unreal  : Content Browser > Import > select the FBX files, then import the
             Textures folder. See "Unreal Engine" below.
   Godot 4 : Copy Meshes/GLB/WitchPotionShopPack.glb into your project. It imports with
             materials ready to use.
   Blender : Open Blender/WitchPotionShopPack.blend. To use pieces in other files, add
             the Blender folder in Preferences > File Paths > Asset Libraries.
3. Drag the pieces into your scene.


FOLDERS
-------
Meshes/FBX/   One FBX per asset, with simple collision (UCX_*). Unity / Unreal.
Meshes/GLB/   WitchPotionShopPack.glb: every asset in one file, textures embedded.
Textures/     One folder per material.
Blender/      WitchPotionShopPack.blend (Blender 5.3)
                Scene "Assets" : every asset laid out, with lights and cameras
                Scene "Demo"   : example scene built from the pack
              Assets are marked for the Asset Browser (catalog "Witch's Potion Shop Pack");
              keep blender_assets.cats.txt next to the .blend.
Previews/     Store images, wireframe and texture sheet.


ASSETS                              Tris   Size (m, W x D x H)   Materials
------
Architecture
  SM_Floor_Cobble_4m                 10    4.0 x 4.0 x  0.2   Cobble
  SM_Wall_Stone_Beams_4m             54    4.0 x 0.6 x  4.0   StoneWall Wood
Furniture
  SM_Shelf_Potions                 2066    2.0 x 0.4 x  2.0   Wood Trim
  SM_Table_Workbench                452    2.0 x 0.9 x  1.3   Wood Trim
  SM_Stool_Wood                      92    0.5 x 0.5 x  0.5   Wood
Alchemy
  SM_Cauldron                       738    1.5 x 1.4 x  1.0   Trim Wood
  SM_Copper_Still                   616    1.6 x 1.0 x  1.6   Copper Trim
  SM_Pipes_Copper_Wall              356    3.0 x 0.3 x  3.2   Copper Trim
Props
  SM_Bottles_Set                    520    0.8 x 0.6 x  0.5   Trim
  SM_Skull_Candle                   152    0.2 x 0.3 x  0.5   Trim
  SM_Mushroom_Candles               360    0.6 x 0.3 x  0.5   Trim
  SM_Sign_Runes                     216    1.2 x 0.9 x  0.9   Trim Wood

12 assets, 5,632 triangles in total. All meshes are triangulated, flat
shaded, real-world scale (1 unit = 1 m), pivot at ground level (or at the
hanging point for hanging pieces), front facing -Y in Blender.
No rigging or animation.


USING THE PIECES
----------------
- Floor tiles and walls are 4 m wide and snap on a 4 m grid. Walls run along X with the beams on the -Y side.
- SM_Pipes_Copper_Wall and SM_Sign_Runes have their pivot on the wall face: place the pivot on the wall.
- Bottles on the shelf are part of the shelf mesh; SM_Bottles_Set is a separate cluster for scattering.
- Pipes and the bottle set have no collision (decoration).


MATERIALS & TEXTURES
--------------------
Tiling materials (1024 x 1024, one tile = 2 x 2 m):
  M_Potion_Cobble  M_Potion_StoneWall  M_Potion_Wood  M_Potion_Copper
  Files per material:
    _BaseColor.png           sRGB
    _Normal.png              Linear, OpenGL (Y+): Unity, Godot, Blender
    _Normal_DirectX.png      Linear, DirectX (Y-): Unreal
    _ORM.png                 Linear, R = AO, G = Roughness, B = Metallic
    _MetallicSmoothness.png  Linear, Unity (RGB = Metallic, A = Smoothness)


Colour-sheet material M_Potion_Trim (256 x 256): iron, glowing potions (green, purple, blue, red), glass, bone, cork, wax and flames, parchment and the rune sign glow.
  _BaseColor, _ORM, _MetallicSmoothness, _Emissive (sRGB). No normal map.


ENGINE SETUP
------------
Unity (URP / HDRP / Built-in)
  Per material: Base Map = BaseColor, Normal Map = Normal, Metallic =
  MetallicSmoothness (Source: Metallic Alpha), Occlusion = ORM. Where an
  Emissive map exists, enable Emission with it (intensity 2-5). UCX_* objects
  are collision: remove their renderer and use them as convex Mesh Colliders.

Unreal Engine
  Import the FBX files (UCX_* become simple collision automatically) and the
  textures. Use Normal_DirectX; set ORM and MetallicSmoothness to "Masks",
  sRGB off. Wire ORM R/G/B to AO / Roughness / Metallic and Emissive x 3 to
  Emissive Color.

Godot 4
  Drop Meshes/GLB/WitchPotionShopPack.glb into the project. Materials and emission come
  in automatically; each asset is its own node.


LIGHTING TIP
------------
Glowing parts are emissive. For them to light their surroundings, add small
point lights next to them; the .blend scenes show ready-made placements.


LICENSE
-------
See the license terms of the marketplace you purchased this pack from.
