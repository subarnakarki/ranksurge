"""Packs fights from ../battle-report into fights.json, the numbers behind the battle report mocks.
usage: python pack_fights.py <name>=<fight.json>[,<fight.json>...] ...     several files make one climb of floors, a repeat file its runs
"""
import json, os, sys
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'fights.json')
ADD = 'dealt taken blocked healed healOver healGot shield shieldOver shieldGot overTime hits crits kills turns lost cost missed madeMiss'.split()

def tidy(units):
    for u in units:
        for x, v in u.items():
            if isinstance(v, float): u[x] = round(v)
        u['from'] = {a: round(b) for a, b in u['from'].items()}
        for m in u['moves'].values():
            for x in m: m[x] = round(m[x])
        u.pop('pushed', 0); u.pop('reflected', 0)
    return units

def merge(runs):
    """Every fight added up. The same fighter in two fights is one row; two of a kind in one fight stay two."""
    rows, order = {}, []
    for run in runs:
        ids, seen = {}, {}
        for u in run['units']:
            k = (u['side'], u['key'], u['boss']); seen[k] = seen.get(k, 0) + 1; k += (seen[k],)
            if k not in rows:
                rows[k] = {**{x: v for x, v in u.items() if x not in ADD}, **{x: 0 for x in ADD}, 'id': 'm' + str(len(rows)), 'best': 0, 'bestMove': None, 'bestOn': None, 'fell': 0, 'falls': 0, 'fights': 0, 'moves': {}, 'from': {}, 'gave': {}, 'got': {}}
                order.append(k)
            ids[u['id']] = rows[k]['id']
        seen = {}
        for u in run['units']:
            k = (u['side'], u['key'], u['boss']); seen[k] = seen.get(k, 0) + 1; r = rows[k + (seen[k],)]
            for x in ADD: r[x] += u[x]
            r['falls'] += u['fell'] > 0; r['fights'] += 1; r['level'] = u['level']
            if u['best'] > r['best']: r.update(best=u['best'], bestMove=u['bestMove'], bestOn=ids[u['bestOn']])
            for a, b in u['from'].items(): a = ids.get(a, a); r['from'][a] = r['from'].get(a, 0) + b
            for x in ('gave', 'got'):
                for a, b in u[x].items(): r[x][a] = r[x].get(a, 0) + b
            for a, m in u['moves'].items():
                t = r['moves'].setdefault(a, dict(used=0, damage=0, healed=0, shield=0))
                for x in t: t[x] += m[x]
    rows = [rows[k] for k in sorted(order, key=lambda k: k[0] != 'Ally')]
    return dict(won=all(r['won'] for r in runs), turns=sum(r['turns'] for r in runs), units=rows)

def main(args):
    out = json.load(open(OUT)) if os.path.exists(OUT) else {}
    for a in args:
        name, files = a.split('=', 1); d = [json.load(open(f)) for f in files.split(',')]
        runs = d[0].get('runs') if len(d) == 1 else d
        for r in runs or d: tidy(r['units'])
        one = {k: v for k, v in d[0].items() if k != 'units'} if len(d) == 1 else {}
        out[name] = {**one, 'runs': [merge(runs)] + [dict(won=r['won'], turns=r['turns'], units=r['units']) for r in runs]} if runs else d[0]
    json.dump(out, open(OUT, 'w'), separators=(',', ':'), ensure_ascii=False)

if __name__ == '__main__':
    if len(sys.argv) < 2: sys.exit(__doc__)
    main(sys.argv[1:])
