// Injected into every page: window.__probe(rootSelector) returns compact typography signatures.
window.__probe = function (rootSel) {
  const all = rootSel ? document.querySelectorAll(rootSel) : [document.body];
  const root = all[all.length - 1];
  if (!root) return { error: 'no root ' + rootSel };
  const ff = (c) => c.fontFamily.split(',')[0].replace(/"/g, '').trim();
  const sig = (c) => `${ff(c)} ${c.fontSize}/${c.lineHeight} w${c.fontWeight} ls:${c.letterSpacing} ${c.textTransform !== 'none' ? c.textTransform + ' ' : ''}${c.color}`;
  const ownText = (el) => [...el.childNodes].filter(n => n.nodeType === 3).map(n => n.textContent).join('').trim();
  const visible = (el) => { const r = el.getBoundingClientRect(); return r.width > 0 && r.height > 0 && getComputedStyle(el).visibility !== 'hidden'; };
  const cls = (el) => (typeof el.className === 'string' ? el.className : (el.className && el.className.baseVal) || '').split(/\s+/).filter(x => x && !x.startsWith('b-')).slice(0, 4).join('.');
  const desc = (el) => el.tagName.toLowerCase() + (cls(el) ? '.' + cls(el) : '') + (el.parentElement ? ' < ' + el.parentElement.tagName.toLowerCase() + (cls(el.parentElement) ? '.' + cls(el.parentElement) : '') : '');
  const groups = {
    headings: 'h1,h2,h3,h4,h5,h6,.rz-text-h1,.rz-text-h2,.rz-text-h3,.rz-text-h4,.rz-text-h5,.rz-text-h6,.rz-text-subtitle1,.rz-text-subtitle2,.bm-title,.rz-card-title,legend,.rz-fieldset-legend,.rz-panel-title,.rz-dialog-titlebar,.rz-dialog-side-title,.rz-dialog-title',
    tabs: '.rz-tabview-nav .rz-tabview-title, .rz-tabview-nav a',
    labels: 'label,.rz-label,.rz-form-field-label',
    captions: '.rz-text-caption,small,.rz-text-body2',
    grid: '.rz-grid-table th .rz-column-title, .rz-grid-table td .rz-cell-data, .rz-grid-table td',
    buttons: '.rz-button',
    empty: '.rz-datatable-emptymessage, .rz-datatable-emptymessage-row td',
    inputs: '.rz-textbox, .rz-dropdown-label, .rz-textarea, .rz-numeric-input',
    tree: '.rz-treenode-label',
    nav: '.rz-header, .rz-header .rz-button, .rz-panel-menu .rz-navigation-item-text',
  };
  const out = {};
  out.body = sig(getComputedStyle(document.body));
  for (const [k, sel] of Object.entries(groups)) {
    const m = {};
    root.querySelectorAll(sel).forEach(el => {
      if (!visible(el)) return;
      const t = (el.innerText || '').trim().replace(/\s+/g, ' ').slice(0, 30);
      if (!t) return;
      const c = getComputedStyle(el);
      const s = sig(c) + ' mt' + c.marginTop + ' mb' + c.marginBottom;
      const key = desc(el) + ' :: ' + s;
      if (!m[key]) m[key] = { n: 0, ex: t };
      m[key].n++;
    });
    out[k] = Object.entries(m).map(([key, v]) => `${v.n}x ${key} "${v.ex}"`);
  }
  // Anything else that looks like a heading: own text, >=17px or weight>=600, not an icon
  const hs = {};
  root.querySelectorAll('*').forEach(el => {
    if (el.matches(groups.headings + ',' + groups.buttons + ',.rz-button *,' + groups.tabs + ', .rz-tabview-nav *, .rz-header *, i, .rzi, .material-icons, .rz-badge, th *')) return;
    const t = ownText(el); if (!t || t.length < 2 || !visible(el)) return;
    const c = getComputedStyle(el);
    if (/Material/.test(c.fontFamily)) return;
    if (parseFloat(c.fontSize) >= 17 || parseInt(c.fontWeight) >= 600) {
      const key = desc(el) + ' :: ' + sig(c);
      if (!hs[key]) hs[key] = { n: 0, ex: t.slice(0, 30) };
      hs[key].n++;
    }
  });
  out.otherHeadingLike = Object.entries(hs).map(([key, v]) => `${v.n}x ${key} "${v.ex}"`);
  // Any element whose family is not the body's (and not an icon/monospace)
  const fams = {};
  root.querySelectorAll('*').forEach(el => {
    const t = ownText(el); if (!t || !visible(el)) return;
    const f = ff(getComputedStyle(el));
    if (/Material|monospace|Consolas|Courier/.test(f)) return;
    fams[f] = (fams[f] || 0) + 1;
    if (f !== ff(getComputedStyle(document.body)) && (!fams['_ex_' + f])) fams['_ex_' + f] = desc(el) + ' "' + t.slice(0, 25) + '"';
  });
  out.families = fams;
  return out;
};
