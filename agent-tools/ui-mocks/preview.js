// Stand-in for the canvas runtime, so the mocks can be opened and photographed locally: holes, sc-if, sc-for and any on… handler.
class DCLogic { constructor(p) { this.props = p || {}; this.state = {}; } setState(s) { Object.assign(this.state, s); paint(); } }
const root = document.querySelector('x-dc'), tpl = root.cloneNode(true);
const C = new Function('DCLogic', document.querySelector('[data-dc-script]').textContent + ';return Component')(DCLogic), it = new C({});
const get = (p, v) => p === 'true' ? true : p === 'false' ? false : p.split('.').reduce((o, k) => o == null ? o : o[k], v);
const fill = (t, v) => t.replace(/\{\{\s*([^}]+?)\s*\}\}/g, (_, p) => { const x = get(p, v); if (x === undefined) console.error('missing hole ' + p); return x ?? ''; });
function walk(n, v, to) {
  if (n.nodeType === 3) return void to.append(fill(n.data, v));
  if (n.nodeType !== 1) return;
  const kids = (w, d) => n.childNodes.forEach(c => walk(c, w, d)), hole = a => get(n.getAttribute(a).replace(/[{}\s]/g, ''), v);
  if (n.localName === 'sc-if') return hole('value') ? kids(v, to) : undefined;
  if (n.localName === 'sc-for') return hole('list').forEach((x, i) => kids({ ...v, [n.getAttribute('as')]: x, $index: i }, to));
  const e = n.cloneNode(false);
  for (const a of [...e.attributes]) {
    if (a.name.startsWith('on')) { const f = hole(a.name); if (!f) console.error('no handler ' + a.value); e.removeAttribute(a.name); e.addEventListener(a.name === 'onchange' ? 'input' : a.name.slice(2), f); }
    else e.setAttribute(a.name, fill(a.value, v));
  }
  kids(v, e); to.append(e);
}
function paint() { const d = document.createDocumentFragment(); tpl.childNodes.forEach(c => walk(c, it.renderVals(), d)); root.replaceChildren(d); }
paint();
