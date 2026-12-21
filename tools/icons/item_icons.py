#!/usr/bin/env python3
"""Painted item icons: gear slots, sets, Echo-forged pieces, currencies, offers, perks,
set effects and rarities, in the hunters' dark painterly style.

Subarna's item sheets are made in Gemini (via the API) as 4x4 sheets of 16, and `slice`
cuts each sheet into 256 px round icons with the shared rim from painted_icons.py and
writes them over the old procedural icons in unity/Assets/Resources/Art/Icons/.
Sheet 5 is the exception: the per-type gear art (weapons, armours, accessories) lives
in unity/Assets/Resources/Art/Items/, so that sheet slices there instead.
Plans: plans/2026-12-20-item-icons.md, plans/2026-12-21-item-icons-missed.md.

    python3 tools/icons/item_icons.py slice path/to/items-sheet-1.png [--sheet 1] [--preview out.png]
"""
import os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "../.."))
OUT = os.path.join(REPO, "unity/Assets/Resources/Art/Icons")
sys.path.insert(0, HERE)
from painted_icons import frame_icon  # the one shared frame; do not copy it

# Every item icon: key (file name without .png) and frame tint, in sheet order.
SHEETS = [
    # ---- sheet 1: slots, then sets (blood..rift) ----
    [("slot-weapon", "#D6B26E"), ("slot-armor", "#D6B26E"), ("slot-helm", "#D6B26E"), ("slot-boots", "#D6B26E"),
     ("slot-ring", "#D6B26E"), ("slot-accessory", "#D6B26E"), ("slot-relic", "#D6B26E"),
     ("set-blood", "#DC2626"), ("set-brawler", "#FB7A3C"), ("set-eclipse", "#F5B83D"), ("set-flare", "#F97316"),
     ("set-lantern", "#F5B83D"), ("set-mender", "#84CC16"), ("set-oath", "#D6B26E"), ("set-rail", "#7DD3FC"),
     ("set-rift", "#C084FC")],
    # ---- sheet 2: remaining sets, forged pieces, first currencies ----
    [("set-storm", "#8B5CF6"), ("set-sunless", "#9CA3AF"), ("set-tide", "#2DD4BF"), ("set-tunnel", "#60A5FA"),
     ("set-warden", "#94A3B8"),
     ("forged-warlord-s-cleaver", "#FB7A3C"), ("forged-moonfang-charm", "#C0C8D8"), ("forged-hive-knight-s-crest", "#84CC16"),
     ("forged-colossus-plate", "#7DD3FC"), ("forged-crimson-banner-ring", "#DC2626"), ("forged-sovereign-rift-treads", "#A78BFA"),
     ("forged-eclipse-fang", "#F5B83D"),
     ("cur-gold", "#F5B83D"), ("cur-crystals", "#F472B6"), ("cur-xp", "#22D3EE"), ("cur-energy", "#38BDF8")],
    # ---- sheet 3: remaining currencies, offers, first perks ----
    [("cur-sigil", "#F5B83D"), ("cur-echo-shards", "#A78BFA"), ("cur-evolve", "#FDE68A"), ("cur-chest", "#D6B26E"),
     ("cur-gear-crate", "#D6B26E"), ("cur-arena-ticket", "#EF4444"), ("cur-s-ticket", "#F5B83D"), ("cur-points", "#CD7F32"),
     ("offer-gearcrate", "#D6B26E"), ("offer-skillbook", "#22D3EE"), ("offer-energytonic", "#38BDF8"),
     ("offer-echoshards", "#A78BFA"), ("offer-pickhunter", "#F5B83D"),
     ("perk-chitin", "#A78BFA"), ("perk-cleave", "#E5E7EB"), ("perk-howl", "#7DD3FC")],
    # ---- sheet 4: remaining perks, set effects, rarities (15 + 1 empty tile) ----
    [("perk-hunger", "#DC2626"), ("perk-rally", "#F5B83D"), ("perk-riftstep", "#A78BFA"), ("perk-taunt", "#FB7A3C"),
     ("seteff-chain", "#A78BFA"), ("seteff-cleanse", "#BAE6FD"), ("seteff-execute", "#DC2626"), ("seteff-ignite", "#FB7A3C"),
     ("seteff-leech", "#E11D48"), ("seteff-momentum", "#22D3EE"), ("seteff-reflect", "#FDE68A"),
     ("rarity-common", "#9CA3AF"), ("rarity-rare", "#3B82F6"), ("rarity-epic", "#A855F7"), ("rarity-legendary", "#F59E0B")],
    # ---- sheet 5: per-type gear art (Art/Items), the 16 icons #187 missed ----
    [("dagger", "#D6B26E"), ("longsword", "#D6B26E"), ("katana", "#7DD3FC"), ("war-lance", "#F5B83D"),
     ("rune-staff", "#A78BFA"), ("gauntlets", "#FB7A3C"), ("storm-bow", "#8B5CF6"), ("chain-blade", "#94A3B8"),
     ("hunter-coat", "#60A5FA"), ("breach-plate", "#22D3EE"), ("shade-cloak", "#A78BFA"), ("raid-vest", "#84CC16"),
     ("mana-ring", "#38BDF8"), ("rift-amulet", "#A78BFA"), ("echo-earring", "#C084FC"), ("guild-sigil", "#F5B83D")],
]

# Sheets whose icons live outside Art/Icons: sheet number -> output directory.
SHEET_OUT = {5: os.path.join(REPO, "unity/Assets/Resources/Art/Items")}


def slice_sheet(path, n, preview=None):
    from PIL import Image
    img = Image.open(path).convert("RGB")
    icons = SHEETS[n - 1]
    out = SHEET_OUT.get(n, OUT)
    made = []
    # Even grid: the sheets fill the frame edge to edge. A generous inset clears the
    # gutters whatever colour they came out (two sheets have light gutters).
    cw, ch = img.width / 4, img.height / 4
    for i, (key, tint) in enumerate(icons):
        r, c = divmod(i, 4)
        x0, y0 = int(c * cw), int(r * ch)
        x1, y1 = int((c + 1) * cw), int((r + 1) * ch)
        inset = int(min(x1 - x0, y1 - y0) * 0.07)
        tile = img.crop((x0 + inset, y0 + inset, x1 - inset, y1 - inset))
        side = min(tile.size)
        tile = tile.crop(((tile.width - side) // 2, (tile.height - side) // 2,
                          (tile.width + side) // 2, (tile.height + side) // 2))
        icon = frame_icon(tile, tint)
        icon.save(os.path.join(out, key + ".png"))
        made.append(icon)
    # Record the painted keys so make_icons.py never draws over them.
    rec = os.path.join(HERE, "painted.txt")
    have = set(open(rec).read().split()) if os.path.exists(rec) else set()
    have.update(k for k, _ in icons)
    open(rec, "w").write("\n".join(sorted(have)) + "\n")
    if preview:
        cols = 4
        rows = (len(made) + cols - 1) // cols
        sheet = Image.new("RGBA", (cols * 256, rows * 256), (24, 20, 28, 255))
        for i, icon in enumerate(made):
            sheet.paste(icon, ((i % cols) * 256, (i // cols) * 256), icon)
        sheet.convert("RGB").save(preview)
    return [k for k, _ in icons]


if __name__ == "__main__":
    if len(sys.argv) < 3 or sys.argv[1] != "slice":
        print(__doc__)
        sys.exit(2)
    path = sys.argv[2]
    n = int(sys.argv[sys.argv.index("--sheet") + 1]) if "--sheet" in sys.argv else 1
    preview = sys.argv[sys.argv.index("--preview") + 1] if "--preview" in sys.argv else None
    made = slice_sheet(path, n, preview)
    print(f"sheet {n}: sliced {len(made)} icons:", ", ".join(made))
