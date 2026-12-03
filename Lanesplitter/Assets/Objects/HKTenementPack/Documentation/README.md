# HK Tenement Pack — v1.0.0

Five stand-alone Hong Kong tenement buildings (唐樓 / composite buildings) for Unity, modelled at a
mid level of detail for street-level and mid-distance use. Each building is a single, closed shell
with no interior. Windows show a curtain / blind / lit-room atlas, so the buildings don't need
interiors, doors that open or moving parts.

| Prefab | Storeys | Height* | Footprint (W × D) | Signs | LOD0 tris | LOD1 tris | Materials |
|---|---|---|---|---|---|---|---|
| `PF_HKTenement_01_CornerTongLau` | 7 | 26.0 m | 14.9 × 12.9 m | **8** | 18,080 | 4,456 | 16 |
| `PF_HKTenement_02_StreamlineCorner` | **12** | 39.9 m | 10.0 × 11.0 m | – | 19,864 | 4,480 | 11 |
| `PF_HKTenement_03_CompositeBlock` | **14** | 47.0 m | 16.0 × 15.6 m | **9** | 31,674 | 5,408 | 17 |
| `PF_HKTenement_04_SlimTower` | **16** | 51.4 m | 7.6 × 13.2 m | **6** | 17,122 | 3,100 | 15 |
| `PF_HKTenement_05_VerandahShophouse` | 5 | 22.4 m | 12.0 × 15.3 m | – | 7,204 | 1,582 | 14 |

\*Height includes rooftop structures (stair/lift rooms, water tanks). Antennas are excluded.

* **01 Corner Tong Lau**: post-war corner tong lau. It has a cantilevered, rounded verandah bay with
  continuous green steel windows, amber glass and flared hoods, an open stair tower on the left,
  roller-shutter shops and rooftop squatter sheds. It's modelled on the reference images.
* **02 Streamline Corner**: streamline-moderne block in white render. It has a curved corner with
  ribbon windows, a set-back 12th-storey penthouse under a thin overhanging roof, and a stained
  party wall.
* **03 Composite Block**: 1960s composite building in salmon mosaic tile, with a restaurant on
  levels 1–2. Above that are balconies (some enclosed), iron window cages, AC units, a pavement
  canopy and neon signs.
* **04 Slim Tower**: narrow "pencil" tenement with stacked bay windows, window cages and a hotel
  neon sign.
* **05 Verandah Shophouse**: pre-war kee-lau (騎樓) with an arcade over the pavement, colonnaded
  verandahs, green French doors and a decorative parapet pediment.

## Getting started
1. Import `HKTenementPack_v1.0.0.unitypackage` (Assets ▸ Import Package ▸ Custom Package). Use
   Unity **2021.3 LTS or newer**. It has been designed for 2022.3 LTS and Unity 6.
2. Open `Scenes/HKTenement_DemoStreet.unity` to see all five buildings lined up along a street.
3. Drag any prefab from `Prefabs/` into your scene.

### Render pipelines
The materials are authored for the **Built-in** pipeline (Standard shader). Each material also
stores the URP and HDRP texture slots. When the package is imported into a **URP** or **HDRP**
project, `Editor/HKTenementPipelineSetup.cs` converts the pack's materials automatically, once
only. You can also run it by hand:

* `Tools ▸ HK Tenement Pack ▸ Convert Materials to Active Render Pipeline`
* `Tools ▸ HK Tenement Pack ▸ Revert Materials to Built-in (Standard)`

## Conventions
* **Units:** 1 unit = 1 metre. The FBX files are exported at scale 1, so Transform scale is
  (1,1,1) and rotation is (0,0,0).
* **Orientation:** the street facade faces **+Z**. All the signs are on this side.
* **Pivot:** ground level (y = 0), centred on the building width and on the street-facade line.
  Signs, canopies and bays project into +Z, and the building body extends into −Z. To line up a
  row, place the prefabs at the same Z and butt their widths together.
* **Naming:** `SM_` static mesh (FBX), `PF_` prefab (a prefab variant of the model), `M_`
  material, `T_` texture with the suffixes `_Albedo` (sRGB), `_Normal` (OpenGL/Unity +Y),
  `_Mask` (linear) and `_Emission`.
* **Mask map packing:** R = metallic, G = ambient occlusion, B = unused, A = smoothness. This one
  texture is valid as the Standard/URP `_MetallicGlossMap` and `_OcclusionMap` and as the HDRP
  `_MaskMap`.

## What each model contains
`SM_HKTenement_xx.fbx` holds three meshes:

| Child | Purpose |
|---|---|
| `…_LOD0` | Full mid-detail mesh: window frames and mullions, reveals, sills, AC units, cages, pipes, sign brackets, rooftop clutter. |
| `…_LOD1` | Same silhouette and textures with small details removed (about 20–25% of the LOD0 triangles). |
| `…_Collider` | Simple box hull. On import it becomes a `MeshCollider` and its renderer is removed. |

`Editor/HKTenementModelPostprocessor.cs` runs on import and does the following:

* sets up the **LODGroup**: LOD0 above 30% screen height, LOD1 down to 1.5%, then culled;
* converts the collider child;
* marks every object **Static** (batching, occlusion, contribute GI, reflection probes).

Lightmap UVs are generated on import (*Generate Lightmap UVs* is on in the model importer).

UVs are world-scaled, so tiling textures keep a consistent texel density across buildings: the
concrete and render tile every 3 m, mosaic every 1 m and roller shutters every 2 × 3 m. Window
glass, AC units and signs use atlases.

## Materials (29)
Concrete (weathered, grimy, raw), painted render in six tints (white, cream, mint, pink, blue,
grey), mosaic tile in three tints, painted metal (green, dark, white), window glass atlas (16
interiors, including lit rooms with emission), roller shutter, corrugated rusty metal, striped
awning, roof bitumen, red quarry floor tile, AC unit atlas, iron window grille (alpha-cutout), one
sign atlas per signed building (albedo, emission and mask), and two demo-only ground materials.
GPU instancing is enabled on all of them. Neon and lit-window glow is controlled by the
material's **Emission** colour/intensity. Lower it for daytime scenes or raise it for night
scenes with bloom.

## Signage
All company names are **fictional** and written in Traditional Chinese (HK glyph forms). The logos
were made up for this pack. Neon signs use emission, and lightboxes have a mild back-lit
emission. Box signs can be read from both directions along the street, and the text is never
mirrored.

**01 Corner Tong Lau — 8 signs**
| # | Sign | Meaning | Type |
|---|---|---|---|
| 1 | 大昌押 | Tai Cheong Pawnshop (bat-and-coin emblem) | vertical lightbox |
| 2 | 金華茶餐廳 | Kam Wah Cha Chaan Teng (HK-style café) | vertical neon |
| 3 | 寶麗麻雀耍樂 | Po Lai Mahjong Parlour | vertical neon |
| 4 | 德興跌打醫館 · 二樓 | Tak Hing Bone-setting Clinic, 2/F | vertical lightbox |
| 5 | 永昌五金工程公司 | Wing Cheong Hardware & Engineering Co. | horizontal lightbox |
| 6 | 新光眼鏡公司 | Sun Kwong Optical Co. | horizontal lightbox |
| 7 | 利源海味行 | Lei Yuen Dried Seafood (old painted board, read right-to-left) | fascia |
| 8 | 祥記燒臘飯店 | Cheung Kee Roast Meat Restaurant | fascia |

**03 Composite Block — 9 signs**
| # | Sign | Meaning | Type |
|---|---|---|---|
| 1 | 東方大酒樓 | Tung Fong Restaurant (9 m tall) | vertical neon |
| 2 | 華星卡拉OK | Wah Sing Karaoke | vertical neon |
| 3 | 中華國術館 · 三樓 | Chung Wah Martial Arts School, 3/F | vertical lightbox |
| 4 | 恒通找換 | Hang Tung Money Changer | horizontal lightbox |
| 5 | 美華時裝 | Mei Wah Fashion | vertical neon |
| 6 | 嘉樂電器行 | Ka Lok Electrical Appliances | horizontal lightbox |
| 7 | 南洋旅運社 · 五樓 | Nam Yeung Travel Agency, 5/F | vertical lightbox |
| 8 | 文華補習社 | Man Wah Tutorial Centre | horizontal lightbox |
| 9 | 錦記士多 | Kam Kee Store | fascia |

**04 Slim Tower — 6 signs**
| # | Sign | Meaning | Type |
|---|---|---|---|
| 1 | 金城酒店 | Kam Shing Hotel | vertical neon |
| 2 | 福祥大藥房 | Fook Cheung Dispensary | vertical lightbox |
| 3 | 天寶牙科 | Tin Po Dental Clinic | horizontal lightbox |
| 4 | 合興建築材料 | Hop Hing Building Materials | vertical lightbox |
| 5 | 大眾冰室 | Tai Chung Ice Café (bing sutt) | fascia |
| 6 | 宏圖印刷公司 | Wang To Printing Co. | horizontal neon |

## Folder layout
```
Assets/HKTenementPack/
  Documentation/   README, third-party notices, preview renders
  Editor/          import post-processor, render-pipeline setup, editor asmdef
  Materials/       M_* (Built-in Standard; auto-converted for URP/HDRP)   Demo/ ground materials
  Models/          SM_HKTenement_0x_*.fbx (LOD0, LOD1, Collider)
  Prefabs/         PF_HKTenement_0x_*.prefab (prefab variants of the models)
  Scenes/          HKTenement_DemoStreet.unity
  Textures/        Surfaces/  Props/  Signs/   (PNG, ≤2048²)
```

## Performance notes
* There is one draw call per material per LOD. With 11–17 materials per building, the SRP
  Batcher or static batching handles this well.
* The texture memory for the whole pack is about 60 MB of source PNGs, compressed on import
  (DXT/BC). Lower *Max Size* to 1024 on the `Surfaces` textures for mobile.
* Window grilles use alpha-cutout with *Mip Maps Preserve Coverage*, so they stay readable at
  a distance.
