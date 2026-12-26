"""Builds the UI mocks from screens.py, gear_screens.py, theme_screens.py and report_screens.py.
usage: python build.py <asset-dir> <out-dir> [urls.json|-] [only]
Without urls.json the pages point at the asset files and carry a small stand-in for the canvas runtime, for shoot.js.
`only` builds just the screens whose names start with it, e.g. Report.
With urls.json ({"file": "url"}) they are canvas artboards.
"""
import json, os, re, sys
from screens import S
import gear_screens, theme_screens, report_screens  # add the team, gear and stash screens, the three other looks and the battle report to S

def main(assets, out, urls=None, only=None):
    os.makedirs(out, exist_ok=True)
    table = json.load(open(urls)) if urls and urls != '-' else None
    rt = '' if table else '<script>' + open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'preview.js')).read() + '</script>'
    def link(t): return re.sub(r'\[\[([\w.-]+)\]\]', lambda m: table[m[1]] if table else 'file://' + os.path.join(os.path.abspath(assets), m[1]), t)
    faces = [('Big Shoulders', 700, 'big-shoulders-latin-700-normal.woff2'), ('Big Shoulders', 900, 'big-shoulders-latin-900-normal.woff2'), ('Nunito Sans', 400, 'NunitoSans-SemiBold.ttf'),
             ('Nunito Sans X', 400, 'NunitoSans-ExtraBold.ttf'), ('Marcellus', 400, 'Marcellus-Regular.ttf')]
    themed = [('Overpass', 700, 'overpass-latin-700-normal.woff2'), ('Overpass', 900, 'overpass-latin-900-normal.woff2'), ('Kaisei Decol', 700, 'kaisei-decol-latin-700-normal.woff2'), ('Dela Gothic One', 400, 'dela-gothic-one-latin-400-normal.woff2')]  # theme_screens.py only; all SIL OFL
    face = lambda l: ''.join(f"@font-face{{font-family:'{n}';font-weight:{w};src:url('[[{f}]]')}}" for n, w, f in l)
    css = face(faces) + 'body{margin:0;background:#0B0912}a:focus-visible,button:focus-visible{outline:3px solid #F5F0E8;outline-offset:-3px}'
    if only: [S.pop(k) for k in list(S) if not k.startswith(only)]
    for k, s in S.items():
        html = f'''<!doctype html>
<html lang="en"><head><meta charset="utf-8"><title>{s['title']}</title>{'<script src="./support.js"></script>' if table else ''}</head><body>
<x-dc><helmet><style>{css}{face([f for f in themed if f[0] in s['body']])}</style></helmet>
{s['body']}
</x-dc>
<script type="text/x-dc" data-dc-script data-props='{{"$preview":{{"width":390,"height":844}}}}'>
{s['js']}
</script>{rt}</body></html>'''
        open(f'{out}/{k}.dc.html', 'w').write(link(html))
    used = sorted(set(re.findall(r'\[\[([\w.-]+)\]\]', css + face(themed) + json.dumps([s['body'] + s['js'] for s in S.values()], ensure_ascii=False))))
    json.dump(used, open(f'{out}/assets.json', 'w')); print(len(S), 'screens,', len(used), 'assets')

if __name__ == '__main__':
    if len(sys.argv) < 3: sys.exit(__doc__)
    main(*sys.argv[1:5])
