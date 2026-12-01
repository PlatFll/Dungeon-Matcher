# Board blocker art sources

The approved review used the Game scene and zone themes from `62203c4010373ed2eae6deb3464fa065115dc712`. The native PNGs in the Unity project are the editable sources for the blocker bodies and enclosure faces.

| Art family | Source selection |
| --- | --- |
| Wood, stone, Guarding Root, Heartroot, brittle stone, hardened stone, obsidian and ritual core | PixelLab job `f7d4df88-7eb0-47c7-93f6-95c5f1be2d9a`, frames 0, 1 and 3–8, with the reviewed durability variants |
| Binding Root | Root Knot B, frame 1 of job `4c48ad94-560d-4a91-822c-80dc7e10df31`, SHA-256 `c6b54edebb0fffd84e709c90c3479c8a7aa2a5342d8c2d58ac4cd67ca66db76d` |
| Armored coffer | Spined Oyster A, frame 6 of the same job, SHA-256 `5f707103f0920295e4a1e2846bdd0b3a481964782f3d90ad5da4bf987239d8c6`. Its lower shell, exposed pearl, tribute, fragment and pop use the approved matching exports. |
| Enclosures | The volume review supplied the two blue bubble radii and Bifrost faces. The later silver pass supplied both Heavy Ice faces. |

Run `python ArtSource/BoardEnclosures/build.py` with Pillow to regenerate the six gem-specific rime strips, the Bifrost aurora, bubble shadow, cracked face and blue seep. It reads the existing production silver, blue and gem textures. Each strip contains square frames in chronological order, with a centered pivot. The playback rate is 10 fps over 18 frames. Reduced Motion holds a readable static frame.

The 80-pixel enclosure canvas represents 64 pixels of board pitch plus overscan. The bubble membrane, ice faces and rime use intentional partial alpha. The crack glow is confined to two branching fissures. The game draws the same live gem behind the front material, so a change of gem color stays visible.
