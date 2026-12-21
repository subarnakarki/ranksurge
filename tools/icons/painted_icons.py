#!/usr/bin/env python3
"""Painted icons for abilities, statuses and types, in the hunters' dark painterly style.

Subarna paints the icons in Gemini as 4x4 sheets of 16 (one prompt per sheet, printed by `prompts`), and
`slice` cuts each sheet into 256 px round icons with a shared rim and writes them over the old procedural
icons in unity/Assets/Resources/Art/Icons/. Plan: plans/2026-12-20-painted-icons.md.

    python3 tools/icons/painted_icons.py prompts > plans/art/icon-sheets.md
    python3 tools/icons/painted_icons.py slice path/to/icons-sheet-01.png [--sheet 1] [--preview out.png]
"""
import os, re, sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "../.."))
OUT = os.path.join(REPO, "unity/Assets/Resources/Art/Icons")

# Type colours: frame tint and the words each prompt uses for that type's magic.
TYPES = {
    "Surge": ("#F5B83D", "molten gold"), "Ember": ("#FB7A3C", "orange-red fire and embers"),
    "Frost": ("#7DD3FC", "ice-blue frost"), "Storm": ("#A78BFA", "violet lightning"),
    "Charm": ("#F472B6", "rose-pink glamour light"), "Venom": ("#84CC16", "acid-green venom"),
    "Radiant": ("#FDE68A", "warm gold-white holy light"), "Umbral": ("#6366F1", "deep indigo shadow with violet edges"),
    "Neutral": ("#D6B26E", "warm gold"),
}

# Every icon: key (file name without .png), type (frame tint and glow), what the tile shows.
ICONS = [
    # ---- sheet 1: types and statuses ----
    ("aff-surge", "Surge", "a coiled chain-dagger of molten gold links crackling with golden energy, Kai's emblem"),
    ("aff-ember", "Ember", "a roaring flame shaped like a phoenix feather over glowing coals"),
    ("aff-frost", "Frost", "a sharp six-pointed ice crystal with frozen mist curling around it"),
    ("aff-storm", "Storm", "a forked violet lightning bolt splitting a dark thundercloud"),
    ("aff-charm", "Charm", "a red rose wrapped around a glowing pink heart-shaped gem"),
    ("aff-venom", "Venom", "a green serpent fang dripping a single glowing drop of venom"),
    ("aff-radiant", "Radiant", "a blazing gold-white sun disc with long holy rays"),
    ("aff-umbral", "Umbral", "a black eclipse with a thin violet corona and drifting shadow smoke"),
    ("status-atkup", "Ember", "a raised gauntlet fist gripping a glowing upward arrow, golden aura flaring"),
    ("status-defdown", "Storm", "a cracked steel shield splitting apart with a downward arrow of shards"),
    ("status-burn", "Ember", "a figure's silhouette engulfed in licking orange flames and rising sparks"),
    ("status-stun", "Storm", "three small spinning gold stars circling above a dazed helmet"),
    ("status-charm", "Charm", "a pink hypnotic spiral inside a heart, little hearts floating around it"),
    ("status-poison", "Venom", "a bubbling green potion skull with venom dripping from its jaw"),
    ("status-blind", "Radiant", "a closed eye behind a burst of blinding white-gold light"),
    ("status-mark", "Umbral", "a glowing indigo hunter's target sigil branded on a dark target, shadow runes circling it"),
    # ---- Ember hunters ----
    ("skill-jab", "Ember", "a bronze gauntlet fist punching forward with a burst of orange sparks"),
    ("skill-iron-body", "Ember", "an iron-plated gauntleted arm raised across a glowing orange barrier dome"),
    ("skill-meteor-fist", "Ember", "a giant flaming fist smashing down like a meteor onto cracked ground"),
    ("skill-ember-shot", "Ember", "a bolt of flame streaking from the tip of a dark wooden staff"),
    ("skill-fireball", "Ember", "a huge swirling fireball exploding outward in a ring of fire"),
    ("skill-meteor", "Ember", "a blazing meteor plunging from a night sky trailing fire"),
    ("skill-draw-cut", "Ember", "a katana half-drawn from its scabbard with a crimson flash along the blade"),
    ("skill-crimson-arc", "Ember", "a wide crimson crescent slash sweeping across the tile"),
    ("skill-thousand-petals", "Ember", "a whirl of crimson cherry petals and countless katana slashes"),
    ("skill-ember-cleave", "Ember", "a greatsword with a burning edge cleaving downward"),
    ("skill-solar-flare", "Ember", "a wave of solar flame rolling out from a blazing greatsword"),
    ("skill-supernova", "Ember", "a greatsword bursting like an exploding star of white and orange fire"),
    ("skill-hammer-fist", "Ember", "two heavy steel gauntlets clasped together for a crushing overhead blow"),
    ("skill-fault-line", "Ember", "the ground splitting in a glowing magma fault line"),
    ("skill-molten-anvil", "Ember", "two molten fists slamming down on a glowing anvil of lava"),
    ("skill-burnout-hook", "Ember", "a steel hook sword with a crescent guard trailing orange flame"),
    ("skill-hook-and-drift", "Ember", "two crossed hook swords trailing flame in a drifting arc"),
    ("skill-final-take", "Ember", "a flaming silhouette spinning down with locked double blades, a cracked film clapper behind"),
    ("skill-door-policy", "Ember", "an iron-studded war club swinging, molten lines glowing between the studs"),
    ("skill-not-on-the-list", "Ember", "a velvet rope between two brass posts glowing orange before a shield outline"),
    ("skill-last-call", "Ember", "a war club slamming the ground, a fiery shockwave rolling out"),
    ("skill-flare-shot", "Ember", "a gold revolver firing a bright flare round with a trail of sparks"),
    ("skill-a-toast-to-you", "Ember", "two champagne glasses clinking in a burst of golden fizz"),
    ("skill-champagne-tower", "Ember", "a tower of champagne glasses overflowing with glowing golden fire"),
    ("skill-spark-dart", "Ember", "a rope dart flying on its cord, its tip throwing sparks"),
    ("skill-knot-of-fire", "Ember", "a rope dart's cord tied in a burning knot around a shadowy foe"),
    ("skill-dragon-dance", "Ember", "a coiling Chinese dragon made of fire and rope"),
    # ---- Frost hunters ----
    ("skill-frost-thrust", "Frost", "an icy lance tip thrusting forward with a burst of frost"),
    ("skill-glacial-lance", "Frost", "a long ice lance piercing through a frozen shard wall"),
    ("skill-absolute-zero", "Frost", "a whirling blizzard freezing everything in a circle of ice spikes"),
    ("skill-shield-bash", "Frost", "a domed tower shield slamming forward, frost cracking off its face"),
    ("skill-bulwark", "Frost", "a huge domed shield planted in the ground radiating a pale blue barrier"),
    ("skill-titan-wall", "Frost", "a towering wall of ice-blue shield light with a shockwave at its base"),
    ("skill-spirit-bolt", "Frost", "a bolt of jade spirit light shaped like a swallow"),
    ("skill-mend", "Frost", "two open hands cupping a glowing jade lotus of healing light"),
    ("skill-sanctuary", "Frost", "a jade shrine gate glowing over a circle of healing light"),
    ("skill-frost-sigil", "Frost", "a glowing rune circle of cold light etched in the air"),
    ("skill-glacier-bloom", "Frost", "a huge flower of ice blooming up from frozen ground"),
    ("skill-rime-ward", "Frost", "a staff crowned with frost raising a shimmering ice ward"),
    ("skill-quick-stab", "Frost", "a short dagger stabbing forward with a flick of frost"),
    ("skill-frostbite", "Frost", "a dagger biting into frost-covered armour, ice cracking around it"),
    ("skill-whiteout", "Frost", "a blinding white snow flurry swirling in a vortex"),
    ("skill-rime-arc", "Frost", "a sweeping glaive cut leaving a trail of frost crystals"),
    ("skill-frozen-orbit", "Frost", "a ring of ice shards orbiting a frozen glaive"),
    ("skill-corona-freeze", "Frost", "a crown-like ring of ice spears bursting outward"),
    ("skill-censer-swing", "Frost", "a silver censer on a chain swinging, trailing pale blue incense"),
    ("skill-snowfall-prayer", "Frost", "praying hands under gently falling snow that glows with healing light"),
    ("skill-vigil-of-still-snow", "Frost", "a silver censer hanging still in falling snow, a shield of light around it"),
    ("skill-grave-chill", "Frost", "a scythe blade wreathed in cold ghostly mist"),
    ("skill-frozen-wake", "Frost", "a scythe sweeping a wave of frozen ground behind it"),
    ("skill-last-rites", "Frost", "a scythe crossed over a frost-covered grave candle"),
    ("skill-foam-burst", "Frost", "a brass foam cannon blasting a cold blue foam burst"),
    ("skill-firebreak", "Frost", "a curtain of icy foam rising as a barrier against flame"),
    ("skill-total-freeze-out", "Frost", "a huge freezing wave of foam and ice crashing out from a cannon"),
    # ---- Storm hunters ----
    ("skill-arrow", "Storm", "a single arrow in flight, a thin violet spark at its tip"),
    ("skill-volt-arrow", "Storm", "a charged arrow crackling with violet lightning"),
    ("skill-thunder-rain", "Storm", "a rain of lightning arrows falling from storm clouds"),
    ("skill-flash", "Storm", "a sword slash leaving a blink-fast streak of lightning"),
    ("skill-arc-storm", "Storm", "chain lightning jumping in a zigzag between glowing points"),
    ("skill-heaven-s-verdict", "Storm", "a giant pillar of lightning striking down from the heavens"),
    ("skill-railshot", "Storm", "a rail rifle muzzle firing a glowing charged slug"),
    ("skill-overcharge", "Storm", "a rail rifle overloading with arcing violet energy"),
    ("skill-ion-barrage", "Storm", "a volley of charged rounds raining down in violet streaks"),
    ("skill-spark-throw", "Storm", "a javelin thrown with a trail of sparks"),
    ("skill-thunderclap-throw", "Storm", "a javelin striking with a thunderclap shockwave"),
    ("skill-triple-strike", "Storm", "three lightning javelins flying side by side"),
    ("skill-spike-tap", "Storm", "a sledgehammer tapping a rail spike that sparks with electricity"),
    ("skill-mind-the-gap", "Storm", "a glowing subway platform edge line forming a violet shield"),
    ("skill-third-rail", "Storm", "a sledgehammer striking a crackling third rail, current racing outward"),
    ("skill-signal-flash", "Storm", "a brass lantern throwing a sharp flash of violet-white light"),
    ("skill-harbor-light", "Storm", "a harbor lantern glowing softly over calm water, healing light"),
    ("skill-beacon-home", "Storm", "a lighthouse beacon beam sweeping over a shield of light"),
    ("skill-drone-zap", "Storm", "a small hovering drone firing a crackling zap"),
    ("skill-overclock", "Storm", "a swarm of drones glowing overheated with arcing electricity"),
    ("skill-swarm-lock", "Storm", "a ring of drones locking a target in a cage of lightning"),
    # ---- Charm hunters ----
    ("skill-static-note", "Charm", "a crackling musical note sparking pink and violet"),
    ("skill-rain-song", "Charm", "a staff raised in soft glowing rain with music notes"),
    ("skill-eye-of-the-storm", "Charm", "a calm glowing eye at the heart of a swirling storm, shielding light around it"),
    ("skill-velvet-lash", "Charm", "a crimson velvet whip cracking in a glamorous arc"),
    ("skill-heart-s-command", "Charm", "a whip coiled around a glowing heart with a commanding crimson glow"),
    ("skill-crimson-rapture", "Charm", "a storm of crimson rose petals and whip lashes"),
    ("skill-fan-flick", "Charm", "a razor-edged silk fan flicking open with a pink gleam"),
    ("skill-feather-veil", "Charm", "a veil of pink feathers swirling around a lace fan"),
    ("skill-grand-finale", "Charm", "two fans spread wide in a burst of feathers and rose light like a stage finale"),
    ("skill-pearl-note", "Charm", "a gleaming pearl shaped like a musical note over a harp string"),
    ("skill-siren-song", "Charm", "an ornate harp glowing with a siren's enchanting song waves"),
    ("skill-undertow-serenade", "Charm", "a harp pulling a dark ocean undertow into a pink spiral"),
    ("skill-scent-mist", "Charm", "a crystal atomizer spraying a glittering pink mist"),
    ("skill-rose-philter", "Charm", "a rose-shaped perfume bottle glowing with healing pink light"),
    ("skill-heartstring-philter", "Charm", "a heart-shaped philter bottle tied with glowing red heartstrings"),
    # ---- Venom hunters ----
    ("skill-twin-fang", "Venom", "two curved daggers crossed like fangs with a green glint"),
    ("skill-static-step", "Venom", "an assassin's afterimage blinking through a foe, green sparks"),
    ("skill-raijin-dance", "Venom", "a storm of crackling green dagger cuts in a spiral"),
    ("skill-dose", "Venom", "a glass flask of bubbling green poison mid-flight"),
    ("skill-miasma", "Venom", "a thick green plague cloud with a plague doctor mask in it"),
    ("skill-black-remedy", "Venom", "a black potion bottle with a skull cork leaking green smoke"),
    ("skill-needle-kiss", "Venom", "a jade needle with a lipstick kiss mark and a drop of venom"),
    ("skill-venom-kiss", "Venom", "glossy lips blowing a green venom kiss"),
    ("skill-last-dance", "Venom", "two silhouettes dancing in a swirl of green venom and roses"),
    ("skill-bite", "Venom", "snapping fangs dripping glowing green venom"),
    ("skill-web-drop", "Venom", "a spider dropping on a glowing green silk thread"),
    ("skill-widow-s-descent", "Venom", "a black widow spider descending on a web with a red hourglass"),
    # ---- Surge hunters ----
    ("skill-chain-lash", "Surge", "a chain-dagger whipping out on molten gold chain links"),
    ("skill-surge-hook", "Surge", "a chain-dagger hooking forward, gold chain crackling with surge energy"),
    ("skill-tether-storm", "Surge", "a 360 degree storm of molten gold chains whirling outward"),
    ("skill-arc-toss", "Surge", "a golden boomerang curving in a glowing arc"),
    ("skill-gravity-well", "Surge", "a swirling gold gravity well pulling debris into its centre"),
    ("skill-event-horizon", "Surge", "a black hole ringed with golden light crushing everything inward"),
    ("skill-kickflip", "Surge", "a skateboard mid-kickflip with a gold streak"),
    ("skill-rail-grind", "Surge", "a skateboard grinding a rail in a shower of gold sparks"),
    ("skill-900-spin", "Surge", "a skateboard spinning in a 900 degree golden whirl"),
    # ---- monsters ----
    ("skill-club", "Neutral", "a crude goblin club with nails, swinging"),
    ("skill-mandible", "Venom", "giant insect mandibles snapping shut"),
    ("skill-acid-spit", "Venom", "a stream of hissing green acid spit splashing on armour"),
    ("skill-slam", "Frost", "a massive stone fist slamming the ground"),
    ("skill-quake", "Frost", "the ground buckling in an earthquake with stone shards flying"),
    ("skill-cleave", "Ember", "a huge orc cleaver chopping down with a red gleam"),
    ("skill-war-sweep", "Ember", "a wide sweep of an orc war axe trailing red sparks"),
    ("skill-hex", "Umbral", "a glowing infernal hex sigil cast from a clawed hand"),
    ("skill-hellfire", "Ember", "a wall of magenta hellfire erupting from a rift"),
    ("skill-cold-touch", "Frost", "a ghostly frozen hand reaching out with icy mist"),
    ("skill-frost-wail", "Frost", "a screaming wraith face blasting a freezing wind"),
    ("skill-rake", "Ember", "three glowing dragon claw slashes"),
    ("skill-starfire-breath", "Ember", "a dragon's breath of starfire, gold and orange with stars inside"),
    # ---- relics ----
    ("skill-idol-storm", "Storm", "a small stone idol summoning lightning down on every side"),
    ("skill-lantern-light", "Radiant", "a paper lantern glowing with warm healing light"),
    ("skill-marked-shot", "Neutral", "a heavy arrow striking a bullseye that blasts backward"),
    ("skill-rampage", "Ember", "a roaring beast's silhouette charging through a shockwave"),
    ("skill-warden-s-ward", "Frost", "a warden's sigil shield glowing over a circle of allies"),
    # ---- new Radiant hunters (Liv, Estelle, Nikolai, Oren, Tamsin): ready for when they join ----
    ("skill-candle-hymn", "Radiant", "seven white candles burning gold on a silver candelabra, a soft hymn glow"),
    ("skill-saint-s-procession", "Radiant", "a procession of candle flames winding through snow, healing light"),
    ("skill-longest-night-s-dawn", "Radiant", "a golden dawn breaking over a snowy night horizon"),
    ("skill-star-thrust", "Radiant", "a crystal star-tipped spear thrusting with a white flare"),
    ("skill-tinsel-flash", "Radiant", "a burst of gold tinsel and blinding sparkle"),
    ("skill-topper-nova", "Radiant", "a Christmas tree topper star exploding into a nova of light"),
    ("skill-crook-swing", "Radiant", "a gilded shepherd's crook swinging with a small brass bell"),
    ("skill-open-the-sack", "Radiant", "a canvas gift sack opening with golden light and presents spilling out"),
    ("skill-every-door-one-night", "Radiant", "a row of snowy doorways each glowing with warm gold light"),
    ("skill-lens-bash", "Radiant", "a brass lighthouse-lens shield bashing forward with a glint"),
    ("skill-harbor-beacon", "Radiant", "a lighthouse beacon flaring above a protective shield of light"),
    ("skill-full-beam", "Radiant", "a blinding lighthouse beam blasting across dark water"),
    ("skill-snapshot", "Radiant", "a vintage press camera firing its flashbulb"),
    ("skill-burst-mode", "Radiant", "three camera flashes popping in rapid succession"),
    ("skill-front-page", "Radiant", "a newspaper front page exploding in a burst of camera flashes"),
    # ---- sheets 11-12: the Umbral hunters, Brix, Kiri and Noelle (they join on 2026-12-20) ----
    ("skill-spindle-prick", "Umbral", "a black iron spindle needle pricking through a glowing indigo thread"),
    ("skill-twelve-nights-ledger", "Umbral", "an open black ledger with twelve indigo candle marks glowing on its pages"),
    ("skill-spinning-the-year-shut", "Umbral", "a spinning wheel winding a dark year into a tight indigo spool under a black eclipse"),
    ("skill-switch-lash", "Umbral", "a flail of iron birch-switch chains with small iron bells whipping through the air"),
    ("skill-naughty-mark", "Umbral", "a heavy iron brand stamping a glowing indigo mark onto a tag of a naughty list"),
    ("skill-coal-and-iron", "Umbral", "a lump of black coal cracking open with indigo fire inside an iron fist"),
    ("skill-pounce", "Umbral", "a black cat with glowing violet eyes pouncing claws first"),
    ("skill-stalk-the-cold", "Umbral", "violet cat eyes glowing in a snowy dark alley with cat pawprints in the snow"),
    ("skill-nine-lives-rend", "Umbral", "nine curved claw slashes tearing through the dark in violet light"),
    ("skill-chain-hook", "Umbral", "a black sickle on a long chain hooking forward trailing indigo smoke"),
    ("skill-overdue", "Umbral", "a torn debt notice stamped overdue burning with indigo flame"),
    ("skill-final-notice", "Umbral", "a black sickle pinning a sealed final notice letter to the dark"),
    ("skill-spade-swing", "Umbral", "a battered grave-digger's spade swinging with indigo runes on its blade"),
    ("skill-grave-mark", "Umbral", "a cracked tombstone carved with a glowing indigo rune"),
    ("skill-six-feet-under", "Umbral", "an open grave in dark earth with indigo light pouring out of it"),
    ("skill-runner-slash", "Storm", "a curved sleigh-runner blade slashing in a crackling arc"),
    ("skill-sleigh-drift", "Storm", "a lightning sleigh drifting sideways in a spray of snow and sparks"),
    ("skill-christmas-eve-express", "Storm", "a lightning sleigh racing across a night sky trailing a long bolt"),
    ("skill-line-cut", "Storm", "a razor kite line cutting through the air humming with lightning"),
    ("skill-downdraft", "Storm", "a fighting kite diving in a downdraft of storm wind and lightning"),
    ("skill-kite-cyclone", "Storm", "a storm-painted fighting kite spinning at the eye of a lightning cyclone"),
    ("skill-bellchime-cut", "Frost", "a hooked frost-iron sickle cutting past three ringing brass sleigh bells"),
    ("skill-naughty-list", "Frost", "a curled parchment list with three names slashed through, two crossed sickles behind it"),
    ("skill-silent-night", "Frost", "a ring of brass sleigh bells around a snowflake split by a sickle arc on a silent snowy night"),
]

SHEET = 16
SHEETS = [ICONS[i:i + SHEET] for i in range(0, len(ICONS), SHEET)]


def style_block():
    md = open(os.path.join(REPO, "plans/art/style.md")).read()
    return re.search(r"## The style block\n\n```text\n(.+?)\n```", md, re.S).group(1).strip()


def sheet_prompt(n):
    tiles = " ".join(f"{i}. {desc}, glowing with {TYPES[t][1]}." for i, (_, t, desc) in enumerate(SHEETS[n - 1], 1))
    # A short last sheet keeps the 4 by 4 grid, so the slicer's even spacing still finds every tile.
    tiles += "".join(f" {i}. a plain dark empty tile with nothing in it." for i in range(len(SHEETS[n - 1]) + 1, SHEET + 1))
    return ("A square image holding a 4 by 4 grid of 16 separate fantasy RPG ability icons for a premium dark mobile hunter gacha game. "
            "Every icon is its own perfectly square tile of exactly the same size, the tiles separated by thin plain pure-black gutters of even width, "
            "with the grid filling the whole image edge to edge, no outer margin. No borders, no frames, no rims, no text, no letters, no numbers on any tile. "
            "Each tile is a full-bleed, richly detailed dark moody painterly illustration of one ability: one bold subject centred in the tile, kept inside the middle of the tile so it survives a round crop, that reads clearly at small size, "
            "dramatic rim light and backlight, deep shadows, glowing magical light in the colour named for that tile, intricate ornate detail, "
            "the same dark painterly rendering as the hunter splash art on every tile. "
            f"The tiles, reading left to right across each row from the top row down: {tiles} "
            "This square 4 by 4 icon grid layout wins over the vertical 3:4 knees-up character framing below. " + style_block())


def prompts_md():
    out = ["# Ranksurge painted icons: Gemini sheet prompts\n\n",
           "Made by `tools/icons/painted_icons.py prompts`; do not edit by hand. Plan: [2026-12-20-painted-icons.md](../2026-12-20-painted-icons.md).\n\n",
           f"{len(ICONS)} icons on {len(SHEETS)} sheets: types and statuses, every ability in the game, and the abilities of the 13 hunters who joined on 2026-12-20. ",
           "Make each sheet in Gemini as a square image, save it as `icons-sheet-NN.png` and send it over; it gets cut into icons with one shared frame.\n\n"]
    for n in range(1, len(SHEETS) + 1):
        out.append(f"## Sheet {n:02d} (save as `icons-sheet-{n:02d}.png`)\n\n")
        out.append("Tiles: " + ", ".join(f"{i}. `{k}`" for i, (k, _, _) in enumerate(SHEETS[n - 1], 1)) + "\n\n")
        out.append("```text\n" + sheet_prompt(n) + "\n```\n\n")
    return "".join(out)


def _grid_lines(lum, axis, n=4):
    """Tile edges along an axis: where the art starts and ends (Gemini often leaves a black margin) and the n-1
    dark gutters between, falling back to even spacing when a gutter can't be found."""
    import numpy as np
    prof = lum.mean(axis=axis)
    size = len(prof)
    lit = np.where(prof > 30)[0]
    a, b = (int(lit[0]), int(lit[-1]) + 1) if len(lit) else (0, size)
    # A black outer margin is thin; anything wider is dark artwork in the first or last row, which stays in.
    if a > size * 0.06: a = 0
    if size - b > size * 0.06: b = size
    span = b - a
    starts, ends = [a], []
    for k in range(1, n):
        c = a + int(span * k / n)
        lo, hi = max(a, c - span // 12), min(b, c + span // 12)
        seg = prof[lo:hi]
        dark = np.where(seg < min(30, seg.min() + 10))[0]
        if len(dark):
            ends.append(lo + int(dark.min())); starts.append(lo + int(dark.max()) + 1)
        else:
            ends.append(c); starts.append(c)
    ends.append(b)
    return list(zip(starts, ends))


def frame_icon(tile, hex_color, size=256):
    """Round icon (the game shows icons in round buttons and badges): circular mask, a soft inner vignette,
    and a two-tone rim, the type colour inside a dark gold ring."""
    from PIL import Image, ImageDraw, ImageFilter
    S = size * 4
    art = tile.convert("RGB").resize((S, S), Image.LANCZOS)
    w = int(S * 0.03)
    mask = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mask).ellipse([w, w, S - 1 - w, S - 1 - w], fill=255)
    vign = Image.new("L", (S, S), 0)
    ImageDraw.Draw(vign).ellipse([S * 0.1, S * 0.1, S * 0.9, S * 0.9], fill=255)
    vign = vign.filter(ImageFilter.GaussianBlur(S * 0.06))
    dark = Image.new("RGB", (S, S), (8, 6, 10))
    art = Image.composite(art, Image.blend(dark, art, 0.5), vign)
    out = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    out.paste(art, (0, 0), mask)
    d = ImageDraw.Draw(out)
    c = tuple(int(hex_color.lstrip("#")[i:i + 2], 16) for i in (0, 2, 4))
    d.ellipse([w // 2, w // 2, S - 1 - w // 2, S - 1 - w // 2], outline=(60, 44, 20, 255), width=w)
    d.ellipse([w, w, S - 1 - w, S - 1 - w], outline=(214, 178, 110, 255), width=max(2, w // 2))
    d.ellipse([w * 1.7, w * 1.7, S - 1 - w * 1.7, S - 1 - w * 1.7], outline=c + (220,), width=max(2, w // 3))
    return out.resize((size, size), Image.LANCZOS)


def slice_sheet(path, n, preview=None):
    import numpy as np
    from PIL import Image
    img = Image.open(path).convert("RGB")
    lum = np.asarray(img.convert("L"), dtype=float)
    ys, xs = _grid_lines(lum, 1), _grid_lines(lum, 0)
    icons = SHEETS[n - 1]
    made = []
    for i, (key, t, _) in enumerate(icons):
        r, c = divmod(i, 4)
        (x0, x1), (y0, y1) = xs[c], ys[r]
        inset = int(min(x1 - x0, y1 - y0) * 0.02)
        tile = img.crop((x0 + inset, y0 + inset, x1 - inset, y1 - inset))
        side = min(tile.size)
        tile = tile.crop(((tile.width - side) // 2, (tile.height - side) // 2, (tile.width + side) // 2, (tile.height + side) // 2))
        icon = frame_icon(tile, TYPES[t][0])
        icon.save(os.path.join(OUT, key + ".png"))
        made.append(icon)
    # Record the painted keys so make_icons.py never draws over them.
    rec = os.path.join(HERE, "painted.txt")
    have = set(open(rec).read().split()) if os.path.exists(rec) else set()
    have.update(k for k, _, _ in icons)
    open(rec, "w").write("\n".join(sorted(have)) + "\n")
    if preview:
        sheet = Image.new("RGBA", (4 * 266, 4 * 266), (18, 16, 24, 255))
        for i, icon in enumerate(made):
            sheet.alpha_composite(icon, (10 + 266 * (i % 4), 10 + 266 * (i // 4)))
        sheet.save(preview)
    return [k for k, _, _ in icons]


def main():
    if len(sys.argv) < 2 or sys.argv[1] not in ("prompts", "slice"):
        print(__doc__); sys.exit(1)
    if sys.argv[1] == "prompts":
        sys.stdout.write(prompts_md()); return
    path = sys.argv[2]
    n = int(sys.argv[sys.argv.index("--sheet") + 1]) if "--sheet" in sys.argv else int(re.search(r"(\d+)", os.path.basename(path)).group(1))
    preview = sys.argv[sys.argv.index("--preview") + 1] if "--preview" in sys.argv else None
    if not 1 <= n <= len(SHEETS):
        sys.exit(f"sheet must be 1 to {len(SHEETS)}, got {n}")
    print("wrote", ", ".join(slice_sheet(path, n, preview)))


if __name__ == "__main__":
    main()
