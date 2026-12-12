# Merchant lesson window

The approved shop poses, voice, mouth art and waving paw remain the identity references. The window uses PixelLab ring job `0e79e037-3f9a-4aeb-8af9-12b88cadccff` and two contracting rim frames from animation job `c51f51ee-6d20-4feb-a488-0a4905ee882d`. The ear folds, raised speaking poses and final gold and pink sparks are composed at native scale.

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
