# Board blockers and ice counterplay

![Five neighboring gems in the Unity Game scene](ice-in-game.png)

From left to right, the capture shows facet frost, intact Heavy Ice, intact Bifrost, cracked Heavy Ice and discharged Bifrost. The last two share a silver shell. The discharged version has a blue pulse confined to the fractures. [Full Frostwake capture](ice-fracture-states.png) · [Full Drowned Court bubble capture](court-approved-bubbles.png)

## Rules exercised in Unity

| Action | Observed result |
| --- | --- |
| Clear diagonally from Frost, then clear a cardinal neighbor | The diagonal leaves Frost intact. The adjacent clear thaws the gem. |
| Clear multiple neighbors of intact Bifrost together | One hit discharges the ice into cracked Heavy Ice. Player HP stays steady. |
| Resume with cracked ice or restore a board memory | The surviving gem retains its damage state. A second adjacent hit removes the shell. |
| Complete an accepted swap that forms a match with intact Bifrost | The gem clears. The player takes one retaliation and receives Frostbite. |
| Complete the same kind of swap with discharged Bifrost | The gem clears safely. |
| Hit intact Bifrost with an indirect clear | The shell and gem clear safely. |
| Break a Hearth Ember or resolve a Court Mage or Haldra action | The shared ice state supplies the remaining strength, owner cleanup and thaw response. |

The approved review and game files matched byte for byte for 22 board and pearl sprites and eight enclosure layers. All 18 enclosure textures use point filtering and have unique import identifiers. The 18-frame seep touches 217 pixels on its 80 × 80 canvas. The freeze cue imported as mono, 44.1 kHz, 0.34 seconds. The batch editor muted speaker output. Physical-phone appearance and speaker playback remain unverified.

The project validator passed in Unity 6000.3.19f1. The targeted ice, water, sound and save tests passed 36 of 36, including a Game-scene test that made both kinds of Bifrost match through an accepted swap. Another 16 of 16 tests passed for Dungeon barricades, Forest blocker bindings, Ironvein materials and damage stages, and the royal coffer break. Both batches had zero skipped tests.
