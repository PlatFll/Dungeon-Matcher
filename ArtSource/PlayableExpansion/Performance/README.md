# Rift Hunger and Clockwork Waltz

The current Doll artwork and rebuild instructions are in [ChibiWaltz](../ChibiWaltz/). The following records the earlier pose set.

The reference for the Doll is her approved box-free idle. The first pose is the approved arabesque. PixelLab generated an overhead retiré and a low révérence using the first frame of the existing Doll idle job `e839d3a5-d29e-41b0-aefa-557ae2359add`. The winding key stays part of the figure. All three poses are registered to the same music-box lid and gem socket.

| PixelLab job | Output |
| --- | --- |
| `0af45d3c-e69b-44d2-9a17-2bfe1547498d`, `93529672-141b-483b-8be5-96dce60f9a27` | First pose studies. The silhouettes stayed too close to the idle. |
| `ae705957-ed29-4e08-9ec3-36a3d9693c5d` | Retiré, arms rounded overhead |
| `5687c70b-9373-4172-8475-41f3ea3b653f` | Révérence, knees bent and torso bowed |
| `1be6c7be-13fe-4596-9b4a-12cd0e19bb82` | Horizontal striking limb, referenced to the approved Cthulhu cast from job `998888d3-961e-4e51-bec2-cd894c507552` |
| `14f97827-52cf-4f49-a2be-982cd60bd2e0` | Seven frames of tentacle motion and contact |
| `5a4b2e70-99e8-4c88-94f6-e82a61b5fe7a` | Arabesque to retiré. The free leg folds and the arms rise overhead. |
| `b0556f22-9ef2-4f27-a51d-89208b607187` | Retiré to révérence. The torso inclines as the knees bend and the arms sweep down. |
| `711264b2-0055-4548-8769-b12b0d41d845` | Révérence back to arabesque for the reprise or a queued act. |
| `894bce06-01a1-4b71-95eb-50324a0943ff` | Révérence to standing idle after the last act. |

Run `bake.py` with Pillow, then run `PlayableExpansionImporter.ImportPerformance` in Unity. The bake registers the PixelLab limb to a single right-hand portal throughout the lift, impact and recoil. The ten 216 × 96 cels occupy two rows. The three 73 × 106 ballet cels share the existing battle pivot. The character-menu idle has its own controller.

Each dance transition uses the exact source and destination drawings, with five passing drawings between them. The opening uses the original Doll action. The other four use the approved box-free drawings as both endpoints for PixelLab. The bake grounds the passing feet on the same stationary lid throughout. An ordinary change takes 300 ms. In the finale the same motion takes 100 ms and each hit lands on arrival.
