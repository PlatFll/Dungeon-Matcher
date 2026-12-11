# Menu title, paving and shop cutout

The silver DUNGEON letters and gold MATCHER letters share chiseled upper-left edges and short cast shadows. The pointed rose crystal occupies the O slot. The title retains its 280×124 canvas and sits inside the original arch. The gem, faces, depth and mounting rail are individually editable in [Logo.aseprite](../native/Logo.aseprite).

![Menu and shop in Unity](InGame.png)

| Full Unity capture | Before | After |
| --- | --- | --- |
| Main menu | [Before](BeforeHome.png) | [After](AfterHome.png) |
| Merchant shop with a simulated 120 px top inset | [Before](BeforeShop.png) | [After](AfterShop.png) |

![Native wordmark and floor detail, with the shop inset below](NativeComparison.png)

## Foreground slab scale

The original floor's last three complete rows grow from 40 to 42 to 45 native pixels high. The first extension introduced roughly 38-pixel rows. The revised paving continues the sequence at 48, 52 and 56 pixels, with wider staggered slabs and outward-sloping joints toward the viewer. The original 360×640 room and every pixel of the carpet match the previous master. The focused Unity scenery test passed across five portrait and inset configurations after the redraw.

![Earlier and revised floor at the same scale in the Unity main menu](FloorScaleInGame.png)

## Asset history · 9 December 2026

- The former 360×800 hall copied rows 480–639 to its bottom. The new [360×1280 hall](../native/HallTall.aseprite) carries the open mortar joints through row 640 and continues the carpet at x144–214. All 230,400 pixels of the original upper room match Ali's 360×640 source. The [original eight-layer room](../AliEditedBackground/MenuBackground-Ali.aseprite) remains the historical master for that section.
- The accepted lettering direction uses the score crystal silhouette, broad facets and ivory core. The first PixelLab title candidate included part of the room. The second provided the two-line lettering study used for the custom cuts, bevels and kerning. The final crystal uses the clean score drawing at the letter's aspect ratio.
- PixelLab generated separate left and right paving and masonry studies using native crops from the hall and shop. Two whole-width inpaint requests exceeded the account's 256-pixel limit and returned before generation. The completed studies, IDs, seeds, source hashes, layer names, bounds and export hashes are in the [native manifest](NativeManifest.json).
- The shop's [448×226 surround](../../MouseMerchant/Native/AlcoveSurround.aseprite) has 80 native rows of upper scenery and 64-pixel side returns. Its transparent 320×146 opening registers over the original alcove. The page samples the visible portion at the alcove's pixel scale and carries it through opening and farewell. The upper wall and chain join have separate editable layers.
- LibreSprite finished the rail jewel, mortar seam and chain fastening, then exported each layered master. Run `Tools/Build-MenuArt.ps1 -SceneryOnly` to rebuild the three runtime PNGs. The full menu builder invokes the same export path.

## Verification

The [editable drawing script](build_upper_hall.py) uses the shipped hall’s stone palette, pier faces and mortar positions. Wedge-shaped blocks and a central keystone follow a circular arc from one pier to the other. Each 360 × 140 drawing covers the uppermost 32 rows of the original hall so the opening continues through the former flat band. Unity uses the low arch on shallow displays, the middle arch with at least 15 native pixels of headroom, and the high arch with at least 32. The bottom 68 rows contain the entire arch. The 72 rows above repeat for taller insets. Run the script with Python and Pillow to regenerate the three native sprites.

The repository validator passed with Unity 6000.3.19f1. All seven final Edit Mode tests passed, including tests that enter Play Mode and exercise the production MainMenu and Game scenes. The shop regression suite covers purchases, owned quantities, equipment, scrolling, merchant reactions, farewell and battle consumables. The focused scenery test covers Options return, interrupted navigation, reopening and a live safe-area shift while the shop stays open. [Test cases and measured geometry](UnityChecks.json)

The portrait cases included 720×1280, 1080×1920 and 1080×2400. Two different safe-area origins used the same 1035×2262 dimensions. The 1080×2400 comparison above uses a full-width safe area ending 120 physical pixels below the display top. Back and the alcove retained their measured baseline coordinates in all four shared configurations.

The art-only floor capture matched the top 760 source rows exactly at 3×. All 129,600 pixels above the shop safe area sampled the authored surround. Of these, 1,921 fell on a point-sampling boundary and took the adjacent source texel. All three layered files independently composite to their shipped PNGs. The focused LibreSprite rebuild reproduced those exports byte for byte. The textures use Point filtering, no mipmaps, and the uncompressed default importer setting. [Capture measurements](CaptureChecks.json)

No Android phone was connected. The top inset and asymmetric cases were simulated in the Unity Editor. Physical camera placement and Android system-bar behavior still need a handset check.
