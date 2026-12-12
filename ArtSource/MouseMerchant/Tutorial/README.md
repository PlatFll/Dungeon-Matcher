# Merchant lesson window

The shopkeeper appears inside a plain yellow ring with a gold lower edge and a warm brown contour. All three ring sizes use the same three colors. The shop poses, voice, mouth art, waving paw, ear folds and closing sparks are unchanged.

The original decorated ring from PixelLab job `0e79e037-3f9a-4aeb-8af9-12b88cadccff` and two contracting frames from job `c51f51ee-6d20-4feb-a488-0a4905ee882d` remain here for reference. The current export draws the simpler ring directly at native scale.

Edit [the 44-cel source](TutorialPortal.aseprite) in LibreSprite. Export an untrimmed horizontal RGBA strip with 80 × 80 cells, center pivot, to [TutorialPortal.png](../../../Assets/_Game/Resources/UI/MerchantMotion/TutorialPortal.png). The game samples the strip with point filtering. `TutorialMerchant` chooses the following zero-based frames.

| Frames | Action | Exposure |
| --- | --- | --- |
| 0–7 | Enter and open the ears | 50 ms each |
| 8–16 | Happy, helpful and playful, three mouth shapes per pose | Speech cues |
| 17–26 | Raise paw, wave and lower paw | 65 ms each |
| 7–0 | Fold ears and duck out | 45 ms each |
| 27–34 | Contract and burst | 50 ms each |
| 35–43 | Lifted versions of the speaking poses | Speech cues |

To rebuild both files from the reference inputs, use Python with Pillow and run `python build_portal.py <path-to-libresprite>`. This overwrites the editable file. Keep any new hand edits before regenerating. The script reopens the editable file in LibreSprite and compares each exported cel to its native source pixels.
