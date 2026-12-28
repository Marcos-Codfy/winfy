// VIEW: atualiza o que mudou sem refazer os elementos, para não perder foco nem transição.
const own = el => [...el.childNodes].filter(n => !n.classList?.contains('drop') && (n.nodeType !== 3 || n.data.trim()));
export function morph(el, html) {
  const t = document.createElement('template');
  t.innerHTML = html;
  walk(el, t.content);
}
function walk(now, next) {
  const a = own(now),
    b = own(next);
  if (a.length !== b.length || a.some((n, i) => n.nodeName !== b[i].nodeName)) {
    now.replaceChildren(...b);
    return;
  }
  a.forEach((n, i) => {
    if (n.nodeType === 3) {
      if (n.data !== b[i].data) n.data = b[i].data;
      return;
    }
    if (n.nodeName === 'INPUT') return;
    for (const { name, value } of b[i].attributes)
      if (n.getAttribute(name) !== value && !(name === 'class' && n.classList.contains('glass'))) n.setAttribute(name, value);
    walk(n, b[i]);
  });
}
