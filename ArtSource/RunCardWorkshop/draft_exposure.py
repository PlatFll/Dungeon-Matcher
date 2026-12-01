"""First-Dungeon offer illustration. Run with stock Python from any directory."""
from pathlib import Path
import json
import re

HERE = Path(__file__).resolve().parent
CATALOG = HERE.parents[1] / "Assets/_Game/Resources/RunUpgrades"
RARITY = {"Common": 1, "Uncommon": .65, "Rare": .35, "Epic": .20}
THEMES = ("Board", "Ability", "Survival")


def field(source, key, default=""):
    match = re.search(r"^  " + key + r":[ \t]*([^\r\n]*)$", source, re.M)
    return match.group(1).strip() if match else default


def base_pool(expansion_ids):
    catalog = (CATALOG / "PrototypeRunUpgradeCatalog.asset").read_text()
    pool = []
    for file in sorted(CATALOG.glob("*.asset")):
        s = file.read_text()
        if not field(s, "upgradeId") or field(s, "upgradeId") in expansion_ids:
            continue
        guid = re.search(r"guid: (\w+)", Path(str(file) + ".meta").read_text())[1]
        assert guid in catalog, file
        if field(s, "requiredPlayerId") not in ("", "skeleton"):
            continue
        if field(s, "requiredAbilityId") not in ("", "royal_decree"):
            continue
        if int(field(s, "minimumWave", "1")) > 1:
            continue
        assert field(s, "prerequisiteUpgradeIds") in ("", "[]"), file
        pool.append((field(s, "displayTitle"), THEMES[int(field(s, "theme", "0"))],
                     float(field(s, "weight", "1")) * list(RARITY.values())[int(field(s, "rarity", "0"))]))
    return pool


if __name__ == "__main__":
    proposals = json.loads((HERE / "cards.json").read_text(encoding="utf8"))
    for label in ("Current", "Shortlist", "All"):
        pool = base_pool({card["id"] for card in proposals})
        for card in proposals:
            if label == "Current" or (label == "Shortlist" and not card["first"]):
                continue
            if card["family"] not in ("Matching & survival", "Bomb mastery", "Sir Rattlebones"):
                continue
            if card["family"] == "Matching & survival" and card["gate"] != "All characters":
                continue
            pool.append((card["title"], card["theme"], RARITY[card["rarity"]]))
        sums = [sum(w for _, t, w in pool if t == theme) for theme in THEMES]
        grinder = next(w for n, _, w in pool if n == "Gem Grinder")
        print(f"{label}: {len(pool)} eligible, theme weights {sums}, "
              f"Gem Grinder at first offer {100*grinder/sums[0]:.1f}%")
