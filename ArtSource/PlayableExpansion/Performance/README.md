# Rift Hunger and Clockwork Waltz

The reference for the Doll is her approved box-free idle. The first pose is the approved arabesque. PixelLab generated an overhead retiré and a low révérence using the first frame of the existing Doll idle job `e839d3a5-d29e-41b0-aefa-557ae2359add`. The winding key stays part of the figure. All three poses are registered to the same music-box lid and gem socket.

| PixelLab job | Output |
| --- | --- |
| `0af45d3c-e69b-44d2-9a17-2bfe1547498d`, `93529672-141b-483b-8be5-96dce60f9a27` | First pose studies. The silhouettes stayed too close to the idle. |
| `ae705957-ed29-4e08-9ec3-36a3d9693c5d` | Retiré, arms rounded overhead |
| `5687c70b-9373-4172-8475-41f3ea3b653f` | Révérence, knees bent and torso bowed |
| `1be6c7be-13fe-4596-9b4a-12cd0e19bb82` | Horizontal striking limb, referenced to the approved Cthulhu cast from job `998888d3-961e-4e51-bec2-cd894c507552` |
| `14f97827-52cf-4f49-a2be-982cd60bd2e0` | Seven frames of tentacle motion and contact |

Run `bake.py` with Pillow, then run `PlayableExpansionImporter.ImportPerformance` in Unity. The bake registers the PixelLab limb to a single right-hand portal throughout the lift, impact and recoil. The ten 216 × 96 cels occupy two rows. The three 73 × 106 ballet cels share the existing battle pivot. The character-menu idle has its own controller.
