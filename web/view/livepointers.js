// Ponteiros animados da página. O relógio só anda com a janela em uso e algum ponteiro animado à vista.
import { Cursors } from '../model/cursors.js';

const STEP = 60;
export function createLivePointers(vm) {
  const near = new Set();
  let timer = 0,
    role = 'Arrow';
  const eye = new IntersectionObserver(
    list => {
      for (const e of list) e.isIntersecting ? near.add(e.target) : near.delete(e.target);
      wake();
    },
    { root: null },
  );
  const comboOf = el =>
    el.id === 'ghost'
      ? vm.draft
      : el.classList.contains('pv')
        ? { ...vm.draft, style: el.dataset.style }
        : el.dataset.i === 'used'
          ? vm.used || vm.draft
          : vm.favorites[+el.dataset.i];
  const spins = el => el.id === 'ghost' && role !== 'Arrow' && role !== 'Hand',
    moves = el => spins(el) || comboOf(el)?.mode !== 'fixa';

  function paint(el, n) {
    const c = comboOf(el),
      sec = performance.now() / 1000;
    if (!c) return;
    const phase = (sec / c.speed) % 1;
    el.innerHTML =
      el.id === 'ghost'
        ? Cursors.svg(role, c, phase, (sec * 360) % 360, c.size, 'ghost-fill')
        : Cursors.svg('Arrow', c, phase, 0, el.classList.contains('pv') ? 44 : 64, 'p' + n);
  }
  const all = () => document.querySelectorAll('.pv,.fav,#ghost');
  function tick() {
    timer = 0;
    let live = false,
      n = 0;
    for (const el of all()) {
      n++;
      if (near.has(el) && moves(el)) {
        paint(el, n);
        live = true;
      }
    }
    if (live && document.hasFocus() && !document.hidden) timer = setTimeout(() => requestAnimationFrame(tick), STEP);
  }
  function wake() {
    if (!timer) timer = setTimeout(() => requestAnimationFrame(tick), STEP);
  }
  addEventListener('focus', wake);
  document.addEventListener('visibilitychange', wake);

  return {
    /** Depois de montar ou mudar a página: desenha tudo uma vez e volta a observar. */
    refresh() {
      eye.disconnect();
      near.clear();
      let n = 0;
      for (const el of all()) {
        paint(el, ++n);
        eye.observe(el);
      }
    },
    setRole(name) {
      if (name === role) return;
      role = name;
      const g = document.querySelector('#ghost');
      if (g) paint(g, 0);
      wake();
    },
  };
}
