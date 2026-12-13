# Creature, boss, story and district prompts

Hand-written for the art pass ([plan](../2026-12-13-art-pass.md)). Every image ends with the shared style line below.
Creature and boss bodies go on a flat background so `tools/art/import_art.py` can cut them out.

**Shared style line:** Painted anime illustration for a premium mobile RPG: clean line art, soft cel shading with painterly lighting, slightly desaturated real-world colors, glowing element accents, strong rim light, no text, no logo, no frame, no border, no watermark.

**Flat background line (bodies only):** Full body, whole creature in frame with space around it, standing three-quarter view facing left, on a plain flat solid light-gray background with no shadow, no floor and no scenery.

**Negative prompt for every image:** text, letters, logo, watermark, signature, frame, border, extra limbs, blurry, low resolution, photo, 3D render

## Creatures (3:4, flat background) → `import_art.py monster <id>`

| id | Name | Prompt |
|---|---|---|
| ant | Hive Soldier | A dog-sized armored giant ant soldier with a glossy black-green carapace, oversized serrated mandibles, acid-green glowing joints and eyes, a dripping acid gland under its jaw, crouched ready to lunge. |
| golem | Stone Golem | A hulking stone golem built from cracked gray city paving slabs and broken concrete, a pale frost-blue glow seeping through the cracks, small rocks floating around its shoulders, huge fists resting on the ground. |
| orc | Red Orc | A towering red-skinned orc raider with heavy shoulders and tusks, scavenged steel plates strapped over a leather harness, a notched cleaver blade in one hand, ember-orange glowing war paint and eyes. |
| demon | Rift Imp | A small wiry rift imp with violet-black skin, curled horns, bat-like torn wings and a long barbed tail, magenta hellfire flickering between its claws, a sly grin. |
| wraith | Eclipse Wraith | A floating hooded wraith of torn dark cloth and drifting mist, no legs, a pale blue frost glow where a face should be, long thin skeletal hands trailing ice crystals. |
| drake | Starfall Drake | A lean horse-sized drake with charcoal scales cracked like cooling lava, star-like orange embers glowing along its spine and wing edges, wings half spread, a faint fiery glow in its throat. |

## Bosses (3:4, flat background) → `import_art.py boss <id>`

Each boss is its creature, bigger and crowned, so the two read as one family.

| id | Boss | Prompt |
|---|---|---|
| wolf | Moonfang Alpha | A massive alpha breach wolf the size of a car, shaggy black-orange fur with ember-orange glowing veins, a jagged pale crescent-moon mark on its brow, scarred muzzle, breath steaming, a broken chain collar. |
| ant | Hive Knight | A knight-sized armored ant queen's guard standing upright on four legs, black-green carapace shaped like plate armor with a crested helm, two forelimbs ending in long blade-like claws, acid-green glow in its joints and eyes. |
| golem | Iron Colossus | A colossal golem fused from steel girders, concrete and a skyscraper's broken glass, a cold blue core glowing in its chest, rebar sticking out of its shoulders, floating debris orbiting its head like a crown. |
| orc | Crimson Warlord | An orc warlord in crimson-lacquered scavenged plate armor and a horned iron helm, a tattered red banner on his back, a huge two-handed cleaver, burning ember-orange eyes and war paint. |
| demon | Rift Sovereign | A tall regal demon lord with four curved horns forming a crown, long violet robes edged in magenta flame, six-fingered clawed hands, cracked obsidian skin with glowing magenta fissures, a ring of small rifts behind its head. |
| drake | Eclipse Wyrm | An enormous serpentine wyrm with black scales and wings like torn night sky, a black sun with a burning gold corona glowing in its chest, star-ember spines along its back, eyes like eclipses. |

## Boss cut-ins (4:5, full scene) → `import_art.py boss-cutin <id>`

The same boss as above, close and dramatic, in its district. Add "dramatic low angle close-up, the boss filling the frame and roaring toward the viewer, background:" and the district scene below.

| id | Background |
|---|---|
| wolf | the Harbor 7 docks at night under a huge moon, stacked containers and crane silhouettes |
| ant | a collapsed subway tunnel of Line 9, cracked tiles and a derailed train car, hive resin on the walls |
| golem | the top of the Skyline Towers at night, broken glass floors and a storm of city lights below |
| orc | the base of the Red Spire at night, a burning barricade and rival guild banners |
| demon | the Rift Core, a cavern of floating rock and violet rifts, a ruined city upside down above |
| drake | the cracked sky over the old observatory with a black sun hanging above |

## Story (4:5, full scene) → `import_art.py portrait veyra`

**Veyra, the Hollow Herald:** Vertical 3:4 character card illustration, three-quarter body. An androgynous former S-rank hunter in their thirties, pale skin, long silver-white hair drifting as if underwater, calm half-closed violet eyes and a soft, almost kind smile. Wearing a long tattered white-and-black hunter's coat with a high collar, its hem dissolving into black motes, a black sun sigil glowing faintly at the chest. One open hand raised with a small black sun hovering above the palm. Background: a dark void with a faint eclipse behind them.

## District backdrops (9:16, no characters) → `import_art.py backdrop <district id>`

Start each with "Vertical 9:16 mobile game background painting, no characters, no creatures, the lower third darker and quieter for menus," then:

| id | District | Scene |
|---|---|---|
| harbor-7 | Harbor 7 | Kaelport's container port at night, stacked shipping containers, gantry cranes, wet asphalt reflecting sodium lights, a thin breach glowing orange over the water. |
| subway-9 | Subway Line 9 | An abandoned subway station platform, cracked white tiles, flickering fluorescent lights, a stalled train with open doors, green glowing hive resin creeping along the ceiling. |
| skyline | Skyline Towers | A rooftop between tall glass towers at dusk, a broken helipad, wind-blown papers, a frost-blue breach splitting the clouds above the city lights. |
| red-spire | Red Spire | A plaza at the foot of a jagged red crystal spire rising from the city at night, rival guild banners, overturned cars, embers drifting. |
| rift-core | Rift Core | Inside the rift: floating islands of broken city streets and buildings, violet and magenta rifts, a pale road of light leading into the dark. |
| hollow-sun | Hollow Sun | The old observatory courtyard at night under a cracked sky, a huge black sun with a gold corona hanging above the cracked dome, pale wraith mist drifting. |
