"""Generate all pixel art for Moonhouse.

Usage (from repo root):  python3 Tools/pixelart/generate.py

Writes PNGs + Unity .meta files to Assets/Resources/PixelArt/<Group>/<name>.png
(point filter, 32 pixels per unit, no compression) and a preview sheet to Docs/.
GUIDs are derived from the file path, so re-running keeps Unity references intact.
"""
import hashlib
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import items  # noqa: E402
import crops  # noqa: E402
import world  # noqa: E402
import preview  # noqa: E402
import backgrounds  # noqa: E402
import farmmap  # noqa: E402
import kfarm  # noqa: E402
import kmarket
import kvillage  # noqa: E402
import forest  # noqa: E402
import lake  # noqa: E402
import hill  # noqa: E402
import villagers  # noqa: E402
import spirit  # noqa: E402

ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'PixelArt')

META = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 32
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData:
    physicsShape: []
    bones: []
    spriteID: {sprite_id}
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName:
  pSDRemoveMatte: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""

FOLDER_META = """fileFormatVersion: 2
guid: {guid}
folderAsset: yes
DefaultImporter:
  externalObjects: {{}}
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def guid_for(rel_path):
    return hashlib.md5(('mylittlefarmstead/' + rel_path).encode('utf-8')).hexdigest()


def write_folder_meta(path):
    rel = os.path.relpath(path, ROOT).replace(os.sep, '/')
    meta = path + '.meta'
    if not os.path.exists(meta):
        with open(meta, 'w', newline='\n') as f:
            f.write(FOLDER_META.format(guid=guid_for(rel)))


def export(group, name, canvas):
    return export_image(group, name, canvas.image())


def export_image(group, name, img):
    folder = os.path.join(OUT, group)
    os.makedirs(folder, exist_ok=True)
    path = os.path.join(folder, name + '.png')
    img.save(path)
    rel = os.path.relpath(path, ROOT).replace(os.sep, '/')
    g = guid_for(rel)
    with open(path + '.meta', 'w', newline='\n') as f:
        f.write(META.format(guid=g, sprite_id=hashlib.md5(g.encode()).hexdigest()))
    return name, img


def main():
    bgs = []
    exported = {'Items': [], 'Crops': [], 'Tiles': [], 'World': [], 'Player': [], 'Villagers': [], 'Spirit': [], 'Photos': []}
    for name, fn in items.ITEMS.items():
        exported['Items'].append(export('Items', name, fn()))
    for crop_id, stages in crops.CROPS.items():
        for i, fn in enumerate(stages):
            exported['Crops'].append(export('Crops', f'{crop_id}_{i}', fn()))
    for name, fn in crops.TILES.items():
        exported['Tiles'].append(export('Tiles', name, fn()))
    for name, fn in world.WORLD.items():
        exported['World'].append(export('World', name, fn()))
    for name, canvas in world.player_frames().items():
        exported['Player'].append(export('Player', name, canvas))
    import characters
    for name, canvas in characters.action_frames().items():      # D-2: hoe, watering can, harvest poses
        exported['Player'].append(export('Player', name, canvas))
    for vid, fn in villagers.VILLAGERS.items():
        for i, canvas in enumerate(villagers.stages(fn())):
            exported['Villagers'].append(export('Villagers', f'{vid}_{i}', canvas))
    exported['World'].append(export('World', 'bubble', villagers.bubble()))
    exported['Villagers'].append(export('Villagers', 'mayor', villagers.mayor()))          # K-1: Village Head Park
    exported['World'].append(export('World', 'loudspeaker', kvillage.loudspeaker_icon()))
    for name, canvas in spirit.spirit_sprites().items():
        exported['Spirit'].append(export('Spirit', name, canvas))
    exported['Items'].append(export('Items', 'star_fragment', spirit.star_fragment()))
    exported['World'].append(export('World', 'donation_box', spirit.donation_box()))
    exported['World'].append(export('World', 'star_ladder', spirit.star_ladder()))
    bgs.append(export_image('World', 'bg_starhill', spirit.bg_starhill()))

    # ---- heart seasons: seasonal backgrounds and world-object variants ----
    for season in backgrounds.SEASONS:
        bgs.append(export_image('World', f'bg_farm_{season}', backgrounds.farm(season)))
        bgs.append(export_image('World', f'bg_market_{season}', kmarket.market(season)))
    larch = [(90, 58, 16, 255), (160, 102, 26, 255), (216, 160, 48, 255), (246, 212, 112, 255)]
    exported['World'].append(export('World', 'tree_autumn', world.tree(larch)))
    for name, fn in (('twigs', world.twigs), ('dug_patch', world.dug_patch)):      # fallen branches; where a stone came out
        exported['World'].append(export('World', name, fn()))
        exported['World'].append(export('World', f'{name}_winter', fn(True)))
    for name in ('tree', 'rock', 'well', 'storage_box', 'exit_sign'):
        exported['World'].append(export('World', f'{name}_winter', backgrounds.snow_cap(world.WORLD[name]())))
    # ---- expanded farm map (drawn from Assets/Resources/Maps/farm.json) and the things you clear on it ----
    for season in backgrounds.SEASONS:
        bgs.append(export_image('World', f'bg_farmmap_{season}', kfarm.farmmap(season)))
    # ---- V-1: the bigger village (the old market lane kept as is, plus the east lane, the south road and the creek) ----
    import village
    village.export_layout()
    for season in backgrounds.SEASONS:
        img = village.village(season)
        bgs.append(export_image('World', f'bg_village_{season}', img))
        if season == 'summer':
            export_image('World', 'bg_village', img)
    # ---- the Korean homestead (direction C): plot overlays, compost heap ----
    for v in range(3):
        exported['World'].append(export('World', f'plot_hard_{v}', kfarm.plot_hard(v)))
        exported['World'].append(export('World', f'plot_hard_{v}_winter', kfarm.plot_hard(v, winter=True)))
        exported['World'].append(export('World', f'plot_straw_{v}', kfarm.plot_straw(v)))
    exported['World'].append(export('World', 'compost_heap', kfarm.compost_heap()))
    exported['Items'].append(export('Items', 'compost', kfarm.compost_icon()))
    # ---- H-2: inside the mill, the corner store and the village hall (+ their layout for the game) ----
    import rooms as RM
    room_art, room_layouts = RM.all_rooms()
    for name, canvas in room_art.items():
        export_image('World', name, canvas.image())
    RM.export_layout(room_layouts)
    # ---- K-4: the winter solstice and Jeongwol Daeboreum ----
    import k4
    for name, canvas in k4.world_sprites().items():
        exported['World'].append(export('World', name, canvas))
    exported['Items'].append(export('Items', 'red_bean_porridge', k4.red_bean_porridge()))
    # ---- W-1: drinks ----
    import water
    for name, canvas in water.all_icons().items():
        exported['Items'].append(export('Items', name, canvas))
    export_image('World', 'rite_moon', k4.rite_moon().image())
    # ---- K-3: neighbours (sitting poses, pumasi spots, the village head in gray stages) ----
    import k3
    for name, canvas in k3.villager_sits().items():
        exported['Villagers'].append(export('Villagers', name, canvas))
    # ---- F-1: spring (paddies, seedbed, rice planting, Samjitnal, items, pepper, Mrs. Myeongsuk) ----
    import spring as SP
    for name, canvas in SP.world_sprites().items():
        exported['World'].append(export('World', name, canvas))
    for name, canvas in SP.item_icons().items():
        exported['Items'].append(export('Items', name, canvas))
    for i, fn in enumerate(SP.CROP_STAGES):
        exported['Crops'].append(export('Crops', f'pepper_{i}', fn()))
    for name, canvas in SP.myeong_sprites().items():
        exported['Villagers'].append(export('Villagers', name, canvas))
    for style in ('flooded', 'planted'):
        export_image('World', f'paddy_{style}', SP.paddy_overlay(style))
    # ---- F-2a: summer (sweet flag, the Dano basin, monsoon pancakes, fallen rice, Boknal) ----
    import summer as SU
    for name, canvas in SU.world_sprites().items():
        exported['World'].append(export('World', name, canvas))
    # ---- F-2b: summer neighbours (Hangyeol the mail carrier, the red motorbike, sluice, freezer, weeds) ----
    import summerfolk as SF
    for name, canvas in SF.folk_sprites().items():
        exported['Villagers'].append(export('Villagers', name, canvas))
    for name, canvas in SF.world_sprites().items():
        exported['World'].append(export('World', name, canvas))
    # ---- F-2c: the summer yard (cucumbers, oiji, balsam) ----
    import summeryard as SY
    for name, canvas in SY.item_icons().items():
        exported['Items'].append(export('Items', name, canvas))
    for i, fn in enumerate(SY.CROP_STAGES):
        exported['Crops'].append(export('Crops', f'cucumber_{i}', fn()))
    for name, canvas in SY.world_sprites().items():
        exported['World'].append(export('World', name, canvas))
    # ---- F-3a: the autumn rites (grave path, songpyeon, Chuseok visitors, harvest, kimjang) ----
    import autumn as AU
    for name, canvas in AU.item_icons().items():
        exported['Items'].append(export('Items', name, canvas))
    for name, canvas in AU.world_sprites().items():
        exported['World'].append(export('World', name, canvas))
    import autumnfolk as AF                                       # F-3b: the neighbours' last stories
    for name, canvas in AF.world_sprites().items():
        export('World', name, canvas)
    import autumnyard as AY                                       # F-3c: cabbages, chillies on the mat, new-rice tteok
    for name, canvas in AY.item_icons().items():
        exported['Items'].append(export('Items', name, canvas))
    for i, fn in enumerate(AY.CROP_STAGES):
        exported['Crops'].append(export('Crops', f'cabbage_{i}', fn()))
    for name, canvas in AY.world_sprites().items():
        exported['World'].append(export('World', name, canvas))
    for name, canvas in AU.guest_sprites().items():
        exported['Villagers'].append(export('Villagers', name, canvas))
    exported['Player'].append(export('Player', 'player_sit', k3.player_sit()))
    for name, canvas in k3.world_sprites().items():
        exported['World'].append(export('World', name, canvas))
    # ---- K-2: making sauces (agungi, meju rack, open jar lids) and its items ----
    import jang
    for name, canvas in jang.world_sprites().items():
        exported['World'].append(export('World', name, canvas))
    for name, fn in jang.ITEMS.items():
        exported['Items'].append(export('Items', name, fn()))
    for name, fn in farmmap.DEBRIS.items():
        exported['World'].append(export('World', name, fn()))
    for name, canvas in farmmap.debris_variants().items():
        exported['World'].append(export('World', name, canvas))
    # ---- the forest (map stage 3): colour + gray per season, its objects and the new items ----
    for season in backgrounds.SEASONS:
        color = forest.forest(season)
        export_image('World', f'bg_forest_{season}', color)
        export_image('World', f'bg_forest_gray_{season}', forest.gray(color))
        if season == 'spring':
            bgs.append(('bg_forest_spring', color))
            bgs.append(('bg_forest_gray_spring', forest.gray(color)))
    for name, canvas in forest.world_sprites().items():
        exported['World'].append(export('World', name, canvas))
    for name, fn in forest.ITEMS.items():
        exported['Items'].append(export('Items', name, fn()))
    # ---- the lake (map stage 4-1): colour + gray per season, its objects and the new items ----
    for season in backgrounds.SEASONS:
        color = lake.lake(season)
        export_image('World', f'bg_lake_{season}', color)
        export_image('World', f'bg_lake_gray_{season}', forest.gray(color))
        if season == 'summer':
            bgs.append(('bg_lake_summer', color))
            bgs.append(('bg_lake_gray_summer', forest.gray(color)))
    for name, canvas in lake.world_sprites().items():
        exported['World'].append(export('World', name, canvas))
    for name, fn in lake.ITEMS.items():
        exported['Items'].append(export('Items', name, fn()))
    # ---- Sunset Hill (map stage 4-2): colour + gray per season, orchard, rack, the overlook panorama ----
    for season in backgrounds.SEASONS:
        color = hill.hill(season)
        export_image('World', f'bg_hill_{season}', color)
        export_image('World', f'bg_hill_gray_{season}', forest.gray(color))
        if season == 'autumn':
            bgs.append(('bg_hill_autumn', color))
    for name, canvas in hill.world_sprites().items():
        exported['World'].append(export('World', name, canvas))
    for name, fn in hill.ITEMS.items():
        exported['Items'].append(export('Items', name, fn()))
    for name, img in hill.panorama().items():
        export_image('World', name, img)
    # ---- ending A: your house stays gray until the end ----
    exported['World'].append(export('World', 'cottage_color', kfarm.cottage_color('spring')))
    exported['World'].append(export('World', 'cottage_color_winter', kfarm.cottage_color('winter')))
    import home                                       # H-1: the ondol room replaces the old Western room
    room = home.home_room().image()
    export_image('World', 'bg_home_gray', forest.gray(room))
    for name, fn in backgrounds.BACKGROUNDS.items():
        bgs.append(export_image('World', name, kmarket.market('summer') if name == 'bg_market' else room if name == 'bg_home' else fn()))
    # ---- the country market (direction C): market-day stalls, the haggler, the corner-store auntie,
    #      a Korean well and a red pine for the gatherable tree (these replace the older sprites) ----
    export_image('World', 'market_fair', kmarket.market_fair())
    for name, fn in (('haggler', kmarket.haggler), ('merchant', kmarket.merchant), ('well', kmarket.well), ('tree', kmarket.tree)):
        exported['World'].append(export('World', name, fn()))
    exported['World'].append(export('World', 'tree_autumn', kmarket.tree()))
    for name, fn in (('well_winter', kmarket.well), ('tree_winter', kmarket.tree)):
        exported['World'].append(export('World', name, backgrounds.snow_cap(fn())))

    # ---- the village map (M key) and the fog over places that haven't opened yet ----
    import villagemap
    villagemap.write_json()
    for name, img in villagemap.images().items():
        export_image('World', name, img)
    for name, canvas in villagemap.world_sprites().items():
        exported['World'].append(export('World', name, canvas))

    # ---- title screen, the short opening and the first-day guide arrow (D-1) ----
    import opening, moonhouse
    for name, img in {**opening.images(), **moonhouse.images()}.items():
        export_image('World', name, img)
    exported['World'].append(export('World', 'guide_arrow', opening.guide_arrow()))
    for name, canvas in (('step_meal', opening.step_meal()), ('step_seeds', opening.step_seeds())):
        exported['World'].append(export('World', name, canvas))

    for name, img in AU.images(OUT).items():                       # F-3a: needs the village picture
        export_image('World', name, img)

    # ---- the album's summer page (F-2c): made last, out of the pictures above ----
    for name, img in SY.photos(OUT).items():
        exported['Photos'].append(export_image('Photos', name, img))

    for name, img in AY.photos(OUT).items():                      # F-3c: the autumn page
        exported['Photos'].append(export_image('Photos', name, img))

    import homeyear as HY                                          # F-4a: what the year leaves in the room, the housewarming
    for name, img in HY.images().items():
        export_image('World', name, img)
    for name, canvas in HY.world_sprites().items():
        exported['World'].append(export('World', name, canvas))
    for name, img in HY.photos(OUT).items():
        exported['Photos'].append(export_image('Photos', name, img))

    import secondwinter as SW                                      # F-4b: snowman, the solstice table, three more photos
    for name, canvas in SW.world_sprites().items():
        exported['World'].append(export('World', name, canvas))
    for name, img in SW.photos(OUT).items():
        exported['Photos'].append(export_image('Photos', name, img))

    import smalldays as SD                                         # ordinary days: the tofu cart, the swept lane, one candle
    for name, canvas in SD.world_sprites().items():
        exported['World'].append(export('World', name, canvas))
    for name, img in SD.images().items():
        export_image('World', name, img)

    import lastbus as LB                                           # the last bus: who gets off, and the closing pictures
    for name, canvas in LB.world_sprites().items():
        exported['World'].append(export('World', name, canvas))
    for name, img in LB.images(OUT).items():
        export_image('World', name, img)
    for name, img in LB.photos(OUT).items():
        exported['Photos'].append(export_image('Photos', name, img))

    import stationery as ST                                        # the stationery shop, gray and open
    for name, img in ST.images(OUT).items():
        export_image('World', name, img)

    # folder metas (Resources/, Resources/PixelArt/, groups)
    for p in [os.path.join(ROOT, 'Assets', 'Resources'), OUT] + [os.path.join(OUT, g) for g in exported]:
        write_folder_meta(p)

    docs = os.path.join(ROOT, 'Docs')
    os.makedirs(docs, exist_ok=True)
    every = [img for group in exported.values() for img in group]
    preview.sheet(every, os.path.join(docs, 'pixelart_preview.png'), zoom=3, cols=12)
    # backgrounds: one 2x image per scene
    for name, img in bgs:
        img.resize((img.width * 2, img.height * 2), 0).save(os.path.join(docs, f'pixelart_{name}.png'))
    print('exported', sum(len(v) for v in exported.values()), 'sprites to', OUT)


if __name__ == '__main__':
    main()
