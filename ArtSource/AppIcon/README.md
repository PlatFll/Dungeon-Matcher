# Dungeon Matcher app icon

The editable [LibreSprite drawing](DungeonMatcher.aseprite) is 128 × 128. Its front layer contains the pink-white relic, gold cradle and stone plinth. The second layer contains the four board jewels, torches and masonry, including the surfaces revealed when the launcher moves the relic. The [launcher contact sheet](LauncherReview.png) compares it with the captured main menu and shows small icons at their labeled pixel sizes.

## Art sources

PixelLab Pro job `babef676-011d-47aa-b88e-bef3998c4b2b` produced four drawings in one 10-generation request, seed 14276. [The first drawing](PixelLab-Shrine.png) supplied the foundation. The composition input was a reduced copy of the user’s approved mockup from the December 9 app-icon pack (original SHA-256 `0b1dc45a216c7b2879fa0e80db8536da7d250517dc53d67ae3fdb76ffa9e423d`). The other inputs were the current [score crystal](../../Assets/_Game/Resources/UI/Transition/ScoreCrystal.png) for its facets and the registered [Rattlebones still](../../Docs/ArtDirection/Audit2026-10/media/skeleton-still.png) for shading, outlines and detail density.

LibreSprite adjustments brought the large relic toward the score crystal’s pink and ivory ramp, returned the four foreground jewels to the board palette, simplified near-identical masonry shades, and added the inset arch jewel and two small glints. The blue gem’s highlight is isolated from the neighboring gold teardrop.

## Unity exports

| File | Use |
| --- | --- |
| [DungeonMatcher.png](../../Assets/_Game/Art/Branding/Launcher/DungeonMatcher.png) | Opaque 1024 × 1024 master and Unity default icon |
| [Round.png](../../Assets/_Game/Art/Branding/Launcher/Round.png) | 192 × 192 circular composition for the highest-density Android round-icon slot |
| [Alcove.png](../../Assets/_Game/Art/Branding/Launcher/Alcove.png) | Opaque 432 × 432 adaptive background with masonry extending into the crop margin |
| [Relic.png](../../Assets/_Game/Art/Branding/Launcher/Relic.png) | Transparent 432 × 432 adaptive foreground on the same registration |
| [Android](../../Assets/_Game/Art/Branding/Launcher/Android) | Exact-size legacy, round and adaptive textures for the remaining density slots |

To regenerate the exports, run `python ArtSource/AppIcon/export.py --libresprite PATH_TO_LIBRESPRITE` with Pillow installed. The exporter checks opacity and checks that the two editable layers reconstruct the native drawing. The master is an exact 8× nearest-neighbor enlargement. The adaptive preview uses Android’s central 72 dp viewport on a 108 dp canvas. [Android adaptive icon geometry](https://developer.android.com/reference/android/graphics/drawable/AdaptiveIconDrawable)

The app icon is assigned through [Player Settings](../../ProjectSettings/ProjectSettings.asset). Unity 6000.3.19f1 read back the default master and all 18 Android slots. The project has no separate iOS assignments and this Windows editor has no iOS Build Support. An iOS build and a physical-device launcher check remain unverified.

## Package verification

The first Android build introduced 1,679 distinct RGB colors in Unity’s automatically resized 48 px legacy icon. Supplying the exact-size 48 px drawing preserved its 84 colors. The final development APK built with zero errors and one warning about crash-report debug symbols. The repository’s Unity validator passed after the temporary editor setup script was removed.

The Android SDK resource table and manifest resolved the standard and round icons. Both API 26 XML resources referenced the intended foreground and background. At all six densities, the 24 packaged PNGs matched every visible RGB channel and every alpha value of the corresponding export. Re-exporting from LibreSprite reproduced all 25 project PNGs byte for byte. [Previews assembled from the final APK](AndroidPackage.png)
