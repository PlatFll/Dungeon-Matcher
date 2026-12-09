# Dungeon Matcher — current golden-reference register

2026-10-14 · canonical guide v1.17.2. This register identifies current images and roles; the canonical art guide owns direction. Enemy images now reflect the user-authorized cohesion/canvas pass, Puffer face restoration and direction-only follow-up. Rattlebones remains unchanged. None of the reference images or production-source hashes below changed during the facing, Frostwake facial-color or battle-presentation passes; Mender's corrected death sheet is separate from her reference still.

Rattlebones is explicitly primary by the current user instruction. Farmer and Pan Villager retain their existing supporting status. Four additional memberships below are proposals for review. Approval of an existing artwork, implementation or merge is not approval of new golden-reference membership.

The current Farmer and Pan Villager stills include Ali's November 23 hand edits. The earlier [Farmer](EnemyCohesion2026-10/farmer-still.png) and [Pan Villager](EnemyCohesion2026-10/pan_villager-still.png) stills remain available for tracing earlier art jobs.

The December 4 enemy cleanup updates the extracts and source hashes below to match the registered game sprites. The reference roles and their approval statuses carry forward.

## Exact current images

Each convenience PNG is a lossless extraction of the currently bound fallback/ready sprite, using its Unity GUID/fileID and imported rectangle. It is not a regenerated interpretation or a new approved replacement. Current motion sources are the linked controller and `ArtSource/EnemyArtCohesion/jobs.json` / `unity-import-manifest.json`. `Audit2026-10/bindings.json` remains the immutable pre-edit ledger, with old rectangles and hashes. Recheck hashes before a future art task; if production/reference authority changes, update this register rather than relying on a dated gallery.

[Original audit comparison board](Audit2026-10/boards/golden-comparison.png) · [Current enemy before/after player](../../ArtSource/EnemyArtCohesion/Review.html)

### RattleBones

**Status:** Primary golden standard — user instruction 2026-10-11.

**Reference for:** Crisp contours, broad connected shading, clear focal face/prop and grounded compact motion.

**Do not copy:** Do not copy skeleton anatomy, cyan eyes, royal colors or exact stance to other species.

- Current native image: [skeleton-still.png](Audit2026-10/media/skeleton-still.png) (64×64).
- Extracted PNG SHA-256: `705c4c8379d56a262e287d256664db8d180a79917f4a84289bbb813730b9616c`.
- Production source: `Assets/_Game/Art/CombatIdles/Rattlebones_Idle.png`; SHA-256 `59b04929e9fdc15ae9f1d70fd3c85c6ea5362bdac479eb12f45cfcbb0efe4306`.
- Unity GUID `ea3e0e0bde8898948aad0f1b15065804`, fileID `-873265099634963608`, sprite `Rattlebones_Idle_00`.
- Extraction rectangle in PNG top-left coordinates: `[0, 0, 64, 64]` (right/bottom exclusive). No scaling, trimming or recentering.
- Current controller: `Assets/_Game/Animations/CombatIdles/Rattlebones_Idle.controller`.

### Farmer

**Status:** Existing supporting reference; retained.

**Reference for:** Warm human skin, quiet workwear, straw and an identifying improvised tool.

**Do not copy:** Do not copy the same hat/face/pose to all locals or force all cloth brown.

- Current native image: [farmer-still.png](DungeonHandEdits2026-11/farmer-still.png) (112×88).
- Extracted PNG SHA-256: `f8dc60ea0fc46b2ed9e1ff9fbd2da9360ec2591f63908351b35e0dd9ed3a983b`.
- Production source: `Assets/_Game/Art/CombatIdles/Farmer_Idle.png`; SHA-256 `4fd7896bc3ea2c78a6e4935d72db0c5f97c089a9e2ceb4148811650105c377f1`.
- Unity GUID `f9bceeac2ee99d542bf3ca0aa1583b2f`, fileID `99358554080292503`, sprite `Farmer_Idle_00`.
- Extraction rectangle in PNG top-left coordinates: `[0, 0, 112, 88]` (right/bottom exclusive). Full expanded canvas; no scaling/trimming. Unity source-floor pivot: (56, 4).
- Current controller: `Assets/_Game/Animations/CombatIdles/Farmer_Idle.controller`.

### Pan Villager

**Status:** Existing supporting reference; retained.

**Reference for:** Simple human expression, restrained cloth and dull iron with one large prop mass.

**Do not copy:** The pan remains cookware, not a heraldic shield; do not normalize her face/gender presentation.

- Current native image: [pan_villager-still.png](DungeonHandEdits2026-11/pan_villager-still.png) (112×88).
- Extracted PNG SHA-256: `f025af27d2433cbbe6b1a72375a9dbe79d50e36d9a94131a2fa5b6194c0c7640`.
- Production source: `Assets/_Game/Art/CombatIdles/PanVillager_Idle.png`; SHA-256 `38f6cf13d1f2aed72e91398bf59afbb9de56c6fe2a1a157cb0f481ecc47c5c40`.
- Unity GUID `3c27279675a73fa4483e90748a589ab2`, fileID `2638720417487856195`, sprite `PanVillager_Idle_00`.
- Extraction rectangle in PNG top-left coordinates: `[0, 0, 112, 88]` (right/bottom exclusive). Full expanded canvas; no scaling/trimming. Unity source-floor pivot: (56, 4).
- Current controller: `Assets/_Game/Animations/CombatIdles/PanVillager_Idle.controller`.

### Royal Swordsman

**Status:** PROPOSED addition — membership pending user review.

**Reference for:** Large clean armor planes, dark visor and disciplined red/gold accents.

**Do not copy:** Not universal white armor, closed faces, or a universal melee pose.

- Current native image: [royal_swordsman-still.png](EnemyCohesion2026-10/royal_swordsman-still.png) (112×88).
- Extracted PNG SHA-256: `1a757021f1082377cdea75f56abde68791b62a2087d67bdb8bad924eb19e6f20`.
- Production source: `Assets/_Game/Art/CombatIdles/RoyalSwordsman_Idle.png`; SHA-256 `55b9e1dea2139f3219d179d2c04e512207315a9278b1482ee49ea4a8ff4cf24c`. The frame-2 sword-edge repair changed six pixels in the production sheet. The December 2 repair also closes the gaps in frames 5 and 6. The registered first drawing and its extracted PNG retain their approved hashes.
- Unity GUID `515d6081feed5644fb014b27bfe1c414`, fileID `-4154602047249404397`, sprite `RoyalSwordsman_Idle_00`.
- Extraction rectangle in PNG top-left coordinates: `[0, 0, 112, 88]` (right/bottom exclusive). Full expanded canvas; no scaling/trimming. Unity source-floor pivot: (56, 4).
- Current controller: `Assets/_Game/Animations/CombatIdles/RoyalSwordsman_Idle.controller`.

### Elven Mender

**Status:** PROPOSED addition — membership pending user review.

**Reference for:** Quiet fabric, exposed readable face, simple support equipment and graceful open-hand posture.

**Do not copy:** Not mandatory elf anatomy, cream/rose costume or identical casting hands.

- Current native image: [elven_mender-still.png](EnemyCohesion2026-10/elven_mender-still.png) (112×88).
- Extracted PNG SHA-256: `e55d84377762f4b78065e264aefa043112409ef34779f971de4af5bd1ba9979c`.
- Production source: `Assets/_Game/Art/Forest/Elven_Mender.png`; SHA-256 `e55d84377762f4b78065e264aefa043112409ef34779f971de4af5bd1ba9979c`.
- Unity GUID `1849556a95e20914ab7cf00cb59fab9f`, fileID `21300000`, sprite `Elven_Mender`.
- Extraction rectangle in PNG top-left coordinates: `[0, 0, 112, 88]` (right/bottom exclusive). Full expanded canvas; no scaling/trimming. Unity source-floor pivot: (56, 4).
- Current controller: `Assets/_Game/Animations/Forest/Elven_Mender.controller`.

### Orc Trailguard

**Status:** PROPOSED addition — membership pending user review.

**Reference for:** Broad nonhuman anatomy with clear skin/leather/iron separation and readable tool acting.

**Do not copy:** Not mandatory olive skin, muscular width or axe equipment.

- Current native image: [orc_trailguard-still.png](EnemyCohesion2026-10/orc_trailguard-still.png) (112×88).
- Extracted PNG SHA-256: `1928dff9313c43221742747457c0123e18f5efef0129a25098f13bbd426cfd2c`.
- Production source: `Assets/_Game/Art/Forest/Orc_Trailguard.png`; SHA-256 `1928dff9313c43221742747457c0123e18f5efef0129a25098f13bbd426cfd2c`.
- Unity GUID `3f27ba57600c5ee449d4481892e799a0`, fileID `21300000`, sprite `Orc_Trailguard`.
- Extraction rectangle in PNG top-left coordinates: `[0, 0, 112, 88]` (right/bottom exclusive). Full expanded canvas; no scaling/trimming. Unity source-floor pivot: (56, 4).
- Current controller: `Assets/_Game/Animations/Forest/Orc_Trailguard.controller`.

### Pearl Thief

**Status:** PROPOSED addition — membership pending user review; broader art approval remains separate.

**Reference for:** Economical whimsical marine anatomy, large quiet head, tiny face and one bright treasure accent.

**Do not copy:** Not a purple palette, tentacles or a generic cute-face template for every creature.

- Current native image: [pearl_thief-still.png](EnemyCohesion2026-10/pearl_thief-still.png) (128×104).
- Extracted PNG SHA-256: `219c10e1f989fbaadf45a0ccdf690fd32e21fc9001b97de2171b56ab90e65600`.
- Production source: `Assets/_Game/Art/DrownedCourt/pearl_thief.png`; SHA-256 `219c10e1f989fbaadf45a0ccdf690fd32e21fc9001b97de2171b56ab90e65600`.
- Unity GUID `ee4e03895a7a87449b53ae7f3e4a0752`, fileID `21300000`, sprite `pearl_thief`.
- Extraction rectangle in PNG top-left coordinates: `[0, 0, 128, 104]` (right/bottom exclusive). Full expanded canvas; no scaling/trimming. Unity source-floor pivot: (64, 4).
- Current controller: `Assets/_Game/Animations/DrownedCourt/pearl_thief.controller`.

### Elven Scout

**Status:** Specialist reserve — not proposed for core membership.

**Reference for:** Bowstring/hand relationship and readable lean archer silhouette.

**Do not copy:** Do not copy its wider idle movement to the whole cast; Mender already covers the core elf/cloth role.

- Current native image: [elven_scout-still.png](EnemyCohesion2026-10/elven_scout-still.png) (112×88).
- Extracted PNG SHA-256: `cdabe2902325aa63fd021acd4054b8e2eef97bb0b09aff747eda8363920d4cb6`.
- Production source: `Assets/_Game/Art/Forest/Elven_Scout.png`; SHA-256 `cdabe2902325aa63fd021acd4054b8e2eef97bb0b09aff747eda8363920d4cb6`.
- Unity GUID `e51d5254d34cf2140a590edb8774a2ac`, fileID `21300000`, sprite `Elven_Scout`.
- Extraction rectangle in PNG top-left coordinates: `[0, 0, 112, 88]` (right/bottom exclusive). Full expanded canvas; no scaling/trimming. Unity source-floor pivot: (56, 4).
- Current controller: `Assets/_Game/Animations/Forest/Elven_Scout.controller`.

## Approval provenance and historical references

- Farmer/Pan/Rattlebones historical working statuses, exact original hashes and later hand-adjusted animation decisions remain in sections 5, 11 and 14 of the canonical guide. The current reference authority uses the actual bound production versions shown here.
- Mender/Scout/Trailguard still identity approval is recorded in `Docs/Forest/ART_REVIEW.md` and the Forest approved manifests. It does not automatically approve all later animations or these proposed reference memberships.
- Royal Swordsman belongs to the accepted grounded cast family documented in `ArtSource/RemainingCast/SelectedIdles/README.md`; this audit proposes a specific additional reference role.
- Court and Ironvein source-selection/approval records retain their original distinctions. Do not infer approval of all Court art or proposed Pearl Thief membership from a merged implementation.
- Historical `references/characters/*.png` entries in the original guide are not present in this checkout. The historical composite exists and was inspected; its original provenance is retained. This register does not fabricate or silently recreate the missing source-pack files.
- Bardley and Gideon keep their existing approved/working identity authority. They are not replaced by the enemy shortlist. Bardley historical static placement notes must not be applied blindly to the current grounded animation.

## Future generation lineage

### Frostwake production lineage, 2026-10-11

The eleven Frostwake designs are user-approved target identities for animation,
not additions to this golden shortlist. `ArtSource/Frostwake/reference-lineage.json`
records the actual golden image inputs and guide v1.13.2 hashes used to generate
them. `approved/manifest.json`, `production/animation-manifest.json` and
`motion-palette-checks.json` preserve output identity and native export evidence.
The later guide v1.14 records that approval without changing any golden image.
Guide v1.15 records the user's final Frostwake facial-color approval: black human
eyes, a solid blue wolf iris, and beige Skald skin with gray hair. Exact current
stills and approval history are in the approved manifest; free PixelLab source
edits and their immutable baseline are in `ArtSource/Frostwake/face-revision`.
This replaces seven target stills and their selected motion colors without
changing golden membership or any of the reference image hashes above.
The authorized Minotaur eye amendment is recorded separately in
`ArtSource/FrostwakePlayables/eye-revision`; it does not change Rattlebones.

Follow the canonical guide’s actual-image input requirements. Use the referenced PNG bytes in a supported style/reference field; paths or textual mentions alone are insufficient. Record guide version/hash, image hashes, input roles, target approval, endpoint/settings/job lineage and output hashes. The approved target remains identity authority during animation. Proposed memberships above must remain marked pending until the user decides.

## 2026-10-11 production update

The user authorized cleanup, west-facing animation repairs, canvas expansion and integration. Current extracted images above follow those bound exports; original references and approval history remain in the immutable audit. This implementation does not approve the four proposed golden memberships. All player art, including Rattlebones, is byte-identical.

## Global menu direction, 2026-10-12

Guide v1.16 records the supplied menu/settings mockups and native UI family.
The user authorized the canonical references as the style authority for this
pass. Sources and lineage: ArtSource/MenuUI/. These are menu review candidates;
character golden membership, sprite hashes and existing approvals are unchanged.

## Three-zone battle presentation, 2026-10-14

Guide v1.17.2 records the user's three battle mockups as presentation targets. Their
exact files, hashes and reconstructed native assets live in
ArtSource/BattlePresentation/. The implemented UI/environment candidates require
visual review; this does not promote any character into the golden register or
change the individual image hashes above.

2026-10-17 approval update: the user approved integrating and merging the latest
Dungeon/Forest/Court reference kits and the main-menu shading V2. Current
integration evidence is in ArtSource/BattlePresentation/ReferenceIntegration/.
This supersedes those presentation review gates only; character reference
membership and every golden sprite hash remain unchanged.

## Drowned Court environment approval, 2026-10-26

The user approved Revision04 for production integration and PR #212 merge.
The accepted environment and its motion are recorded in
`ArtSource/DrownedCourtEnvironmentV2/Integration/README.md`. This is environment
approval only: golden membership and all reference hashes above are unchanged.

## Drowned Court AIR layout reference, 2026-12-08

The supplied portrait mockup sets the AIR placement between the player's affinity gem and character. The user's accompanying correction keeps the board rail clear of a countdown. The existing Court flood badge supplied the PixelLab style reference for the new oxygen pip. The resulting HUD art is a review candidate. [Editable art and source lineage](../../ArtSource/CourtAir/README.md)

## Slim score HUD direction, 2026-12-09

These two approved mockups and the subsequent crystal detail govern the score plaque, milestone markers and the crystal used at departure. Their scope is specific to this control. The original files, native production source and lineage are in [ArtSource/ScoreHud/SlimRevision](../../ArtSource/ScoreHud/SlimRevision/).

| Reference | SHA-256 | Role |
| --- | --- | --- |
| 01_Clean_Crystal_HUD.png | `721850194af847e39cdb8102ed40b3c454a78a2fb5061692ce1f092f53f21da5` | Frame, marker placement and clean crystal |
| 02_Charged_Crystal_HUD.png | `f70e34814c0bac37c9460880b4a46f08ec0acc132b6a76c4ec5c7801139be752` | Registered inner seam and charge intensity |
| 03_Crystal_Closeup.png | `9058c7e39d9d8b5f9e1f8c72133246c727f2634dd8d39dacc1c0222152537aa0` | User correction for the silhouette, broad facets, diagonal bevel and ivory center |

## Main-menu wordmark, paving and shop masonry · 2026-12-09

The clean score crystal also governs the O in the menu wordmark. Ali's original layered hall governs the paving and carpet at row 640. The shop alcove governs the stone colors, chain and arch at its upper edge. The two marked phone screenshots identify the reported defects. The new drawings are available for review at native scale and in the Unity scene. [Reference hashes, generations and editable sources](../../ArtSource/MenuUI/MenuShopRevision/NativeManifest.json)
