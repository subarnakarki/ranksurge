"""Cuts the game's own art down to phone size for the UI mocks.
The renders are two folders from hunter-shots.js, made with RIM=ff7a3c HEIGHT=1300, with YAW=155 for the backs,
and with HEIGHT=800 RIM=ff7a3c TURN=24 for the turn sheets. The battle shots come from: node ../battle-shot.js battle.json <dir>
usage: python assets.py <out-dir> [<front renders> <back renders> <turn sheets> <battle shots>]
"""
import os, shutil, sys
from PIL import Image
REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
ART = REPO + '/unity/Assets/Resources/Art/'
# Face centre in each cut-in, in 200ths of its width.
FACES = dict(kai=('kai-d', 88, 38), haru=('haru', 96, 55), noelle=('noelle', 92, 45), toma=('toma', 92, 32), mina=('mina', 98, 38),
             doha=('doha', 98, 38), yuna=('yuna', 92, 45), aya=('aya', 95, 50), lio=('lio', 110, 45), jax=('jax', 102, 35), sera=('sera', 98, 35),
             ezra=('ezra', 102, 52), teo=('teo', 92, 65), pip=('pip', 105, 50), dex=('dex', 90, 50), rowan=('rowan', 100, 37), juno=('juno', 85, 48),
             calla=('calla', 95, 45), isolde=('isolde', 95, 55), liv=('liv', 100, 50), kiri=('kiri', 102, 47), diego=('diego', 102, 62))
BACK = dict(roof=ART + 'Backdrops/backdrop-skyline-1.jpg', harbor=ART + 'Backdrops/backdrop-harbor-7-1.jpg', hive=ART + 'Backdrops/backdrop-subway-9-4.jpg', street=ART + 'Backdrops/backdrop-old-market-1.jpg',
            map=ART + 'Maps/map-kaelport.jpg', **{'map-' + k: f'{ART}Maps/map-{k}.jpg' for k in ('old-market', 'harbor-7', 'subway-9')})
ITEMS = 'dagger longsword katana war-lance rune-staff gauntlets storm-bow chain-blade hunter-coat breach-plate shade-cloak raid-vest mana-ring rift-amulet echo-earring guild-sigil'.split()
ICONS = ('oath-nohealing oath-noultimate oath-halfhealth cur-arena-ticket cur-gear-crate slot-weapon slot-armor slot-accessory slot-helm slot-boots slot-ring slot-relic '
         'aff-ember aff-frost aff-storm aff-surge cur-crystals cur-gold cur-energy cur-skill-book cur-xp forged-hive-knight-s-crest skill-ember-cleave '
         'skill-solar-flare skill-supernova nav-home nav-hunters nav-map nav-missions nav-recruit line-back line-swap line-info '
         'line-check line-lock skill-chain-lash skill-surge-hook skill-tether-storm skill-warlord-s-sweep skill-moonfang-rush '
         'aff-venom aff-umbral aff-radiant status-atkup status-defdown status-burn status-poison status-stun status-charm status-blind status-mark').split()

def main(out, front=None, back=None, turns=None, fights=None):
    os.makedirs(out, exist_ok=True)
    for k, (f, cx, cy) in FACES.items():
        im = Image.open(ART + f + '-cutin.png').convert('RGB'); u = im.width / 200
        x, y = max(0, cx - 42), max(0, cy - 32)
        im.crop([int(v * u) for v in (x, y, x + 84, y + 112)]).resize((330, 440), Image.LANCZOS).save(f'{out}/p-{k}.jpg', quality=86)
    for k, f in BACK.items():
        im = Image.open(f).convert('RGB'); im.resize((1000, 1000 * im.height // im.width), Image.LANCZOS).save(f'{out}/{k}.jpg', quality=84)
    Image.open(ART + 'haru-cutin.png').convert('RGB').save(out + '/haru-full.jpg', quality=88)
    Image.open(ART + 'ant-boss-cutin.png').convert('RGB').save(out + '/hive-photo.jpg', quality=88)
    for k, f in dict(boss='ant-boss', soldier='monster-ant', wolf='monster-wolf', **{'monster-lurker': 'monster-lurker', 'monster-stallskulk': 'monster-stallskulk', 'golem': 'golem-boss', 'monster-rivetling': 'monster-rivetling', 'monster-broodling': 'monster-broodling'}).items(): shutil.copy(ART + f + '.png', f'{out}/{k}.png')
    for k in ICONS: Image.open(f'{ART}Icons/{k}.png').convert('RGBA').resize((128, 128), Image.LANCZOS).save(f'{out}/{k}.png')
    for k in ITEMS: Image.open(f'{ART}Items/{k}.png').convert('RGBA').resize((128, 128), Image.LANCZOS).save(f'{out}/it-{k}.png')
    for folder, pre in ((front, 'front'), (back, 'back')):
        for f in os.listdir(folder) if folder else ():
            im = Image.open(f'{folder}/{f}'); w, h = im.size; half = int(h * .4)      # 2.4 m wide, 3 m tall, feet 5% up, centred on the hunter
            im.crop((w // 2 - half, 0, w // 2 + half, h)).resize((880, 1100), Image.LANCZOS).save(f'{out}/{pre}-{f[:-4]}.webp', quality=88)
    for f in os.listdir(turns) if turns else (): Image.open(f'{turns}/{f}').save(f'{out}/turn-{f[:-4]}.webp', quality=82)
    for f in os.listdir(fights) if fights else ():
        if f.endswith('.jpg'): Image.open(f'{fights}/{f}').save(f'{out}/fight-{f}', quality=84)

if __name__ == '__main__':
    if len(sys.argv) < 2: sys.exit(__doc__)
    main(*sys.argv[1:6])
