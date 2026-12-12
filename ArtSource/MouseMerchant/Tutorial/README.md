# Merchant lesson window

The yellow ring is 48 pixels across with a 40-pixel opening. Its contour, face and lower edge use three colors. The shopkeeper retains his native head size. While he speaks the rim passes behind his ears, hat, feather and paws. His pack stays inside the hole.

## Source art

PixelLab animated the merchant between registered 80 × 80 endpoints made from the approved shop still and the smaller ring. The entrance used job `49b5b2ef-9b12-4d47-9403-feef5531896e` (seed 64619) and the exit used `cb4b501b-916c-4d1a-8824-2b80ff741ced` (seed 64622). Both actions share the cleaned folded poses. [Squeeze.png](Squeeze.png) contains the 16 cleaned LibreSprite key poses. The corrections keep the feather attached, remove a stray gold loop, fold the two ears separately and anchor the paws. The first 15 poses play on arrival. The last is the departure flinch.

The original detailed portal from PixelLab job `0e79e037-3f9a-4aeb-8af9-12b88cadccff` and two contractions from `c51f51ee-6d20-4feb-a488-0a4905ee882d` remain here for history. The new window uses a simple three-color rim throughout.

## Playback and export

Edit the [64-cel source](TutorialPortal.aseprite) in LibreSprite. Export an untrimmed 8 × 8 grid of 80 × 80 RGBA cells, center pivot, to [TutorialPortal.png](../../../Assets/_Game/Resources/UI/MerchantMotion/TutorialPortal.png). Read each row left to right, starting at the top. Unity uses point filtering. These indices are zero-based.

| Frames | Action | In-game exposure |
| --- | --- | --- |
| 0–15 | Feather rises, ears catch, head pops through and settles | 50 ms each, 100 ms on 7 and 8 |
| 16–24 | Happy, helpful and playful with three mouth shapes each | Speech cues |
| 25–34 | Raise paw, wave and lower paw | 65 ms each |
| 35–46 | Lean forward, tuck the ears and duck below the rim | 50 ms each, 100 ms on 38 and 46 |
| 47–54 | Contract, burst and clear | 50 ms each |
| 55–63 | Lifted versions of the speaking poses | Speech cues |

Reduced Motion immediately shows the speaking portrait, then holds the raised paw for 350 ms at farewell.

To rebuild the source and sheet, use Python with Pillow and run `python build_portal.py <path-to-libresprite>`. The script reopens the editable file in LibreSprite and compares every exported cel to its source pixels. Back up any direct edits before rebuilding. Update the source poses and manifest if the art changes.
