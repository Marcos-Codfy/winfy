// VIEW: desenha a roleta nos três formatos, com o mesmo vidro da bandeja.
import * as T from '../../../../web/tray/model.js';
import { fitGlass, glassLayers } from '../../../../web/tray/glass.js';
import { move } from '../../../../web/tray/motion.js';
import { SHAPES, angleOf, outline } from '../model.js';
import { glyph } from './icons.js';

const SPRING = 'cubic-bezier(.25,1.28,.45,1)',
  NS = 'http://www.w3.org/2000/svg';
const spot = (i, n, shape, d) => {
  const a = (angleOf(i, n, shape) * Math.PI) / 180;
  return [Math.cos(a) * d, Math.sin(a) * d];
};

/** Fatia de destaque, desenhada apontando para a direita; quem a leva até o item é o giro. */
function slice(s, n) {
  const half = ((s.span / n / 2) * Math.PI) / 180,
    R = s.outer - 13,
    r = s.inner + 13,
    cut = 11,
    p = (a, d) => [Math.cos(a) * d, Math.sin(a) * d].map(v => v.toFixed(2)).join(' ');
  const o = half - cut / R,
    i = half - cut / r;
  return `M${p(-o, R)}A${R} ${R} 0 0 1 ${p(o, R)}L${p(i, r)}A${r} ${r} 0 0 0 ${p(-i, r)}Z`;
}

export function createWheel(host, vm) {
  let el = null,
    turned = 0;
  function open(at, pixels) {
    remove();
    const w = vm.wheel,
      s = SHAPES[vm.shape],
      n = w.items.length,
      R = s.outer,
      look = T.lookOf(vm.look),
      drops = vm.shape === 'gotas',
      mid = (s.outer + s.inner) / 2;
    const alpha = T.safeAlpha(pixels, look, look.alpha, vm.color),
      on = T.onColors(look, vm.color, 0);
    el = document.createElement('div');
    el.className = 'wheel ' + vm.shape;
    el.setAttribute('role', 'menu');
    el.setAttribute('aria-label', w.type === 'tools' ? 'Ferramentas' : 'Converter ' + w.file.name);
    el.style.cssText = `left:${at.x}px;top:${at.y}px;--ink:${look.ink};--on:${on[0]};--on-ink:${on[1]}`;
    const button = (it, i) => {
      const [x, y] = spot(i, n, vm.shape, mid);
      return `<button type="button" role="menuitem" tabindex="-1" class="item ${drops ? 'glass' : ''} ${vm.active.has(it.id) ? 'live' : ''}" data-i="${i}" style="left:${x.toFixed(1)}px;top:${y.toFixed(1)}px">${drops ? glassLayers : ''}<span class="in">${w.type === 'tools' ? glyph(it.id) + `<small>${it.name}</small>` : `<b>${it.name}</b>`}</span></button>`;
    };
    const path = outline(vm.shape);
    el.innerHTML =
      (drops
        ? ''
        : `<div class="body" style="width:${2 * R}px;height:${2 * R}px;border-radius:${R}px"><i class="lens" style="clip-path:path(evenodd,'${path}')"></i><i class="film" style="clip-path:path(evenodd,'${path}')"></i>
      <svg viewBox="0 0 ${2 * R} ${2 * R}" aria-hidden="true"><defs><linearGradient id="edge" x1="0" y1="0" x2="1" y2="1"><stop stop-color="#fff" stop-opacity=".9"/><stop offset=".35" stop-color="#fff" stop-opacity=".18"/><stop offset=".65" stop-color="#fff" stop-opacity=".14"/><stop offset="1" stop-color="#fff" stop-opacity=".7"/></linearGradient></defs>
      <g transform="translate(${R} ${R})"><g class="mark"><path d="${slice(s, n)}"/></g></g><path class="edge" d="${path}"/></svg></div>`) +
      `<div class="hub glass">${glassLayers}<span class="in"><b></b><small></small><em></em></span></div>` +
      w.items.map(button).join('');
    host.append(el);
    turned = 0;
    if (!drops) fitGlass(el.querySelector('.body'), look, alpha, 1);
    el.querySelectorAll('.glass').forEach(g => fitGlass(g, look, Math.max(alpha, g.classList.contains('hub') ? 0.62 : 0), 1));
    if (!drops)
      move(
        el.querySelector('.body'),
        [
          { transform: 'translate(-50%,-50%) scale(.3) rotate(-24deg)', opacity: 0 },
          { transform: 'translate(-50%,-50%)', opacity: 1 },
        ],
        { duration: 380, easing: SPRING },
      );
    move(
      el.querySelector('.hub'),
      [
        { transform: 'translate(-50%,-50%) scale(.4)', opacity: 0 },
        { transform: 'translate(-50%,-50%)', opacity: 1 },
      ],
      { duration: 300, easing: SPRING },
    );
    el.querySelectorAll('.item').forEach((b, i) =>
      move(
        b,
        [
          { transform: `translate(-50%,-50%) translate(${-b.offsetLeft * 0.8}px,${-b.offsetTop * 0.8}px) scale(.3)`, opacity: 0 },
          { transform: 'translate(-50%,-50%)', opacity: 1 },
        ],
        { duration: 340, delay: 30 + i * 22, easing: SPRING, fill: 'backwards' },
      ),
    );
    select();
  }
  function select() {
    if (!el || !vm.wheel) return;
    const w = vm.wheel,
      i = w.index,
      it = w.items[i],
      hub = el.querySelector('.hub'),
      mark = el.querySelector('.mark');
    el.querySelectorAll('.item').forEach((b, k) => b.classList.toggle('on', k === i));
    if (mark) {
      const first = !mark.classList.contains('show');
      if (it) {
        const to = angleOf(i, w.items.length, vm.shape);
        turned += ((((to - turned + 180) % 360) + 360) % 360) - 180;
        mark.style.transition = first ? 'opacity .12s' : '';
        mark.style.transform = `rotate(${turned}deg)`;
      }
      mark.classList.toggle('show', !!it);
    }
    const [b, small, em] = ['b', 'small', 'em'].map(t => hub.querySelector(t));
    b.textContent = it ? it.name : w.type === 'tools' ? 'Ferramentas' : w.file.name;
    small.textContent = it ? it.note : w.type === 'tools' ? 'Aponte e clique' : w.drag ? 'Arraste até o formato' : 'Escolha o formato';
    em.textContent = it ? it.quality || (vm.active.has(it.id) ? 'Ligado' : '') : w.drag ? 'Solte aqui para cancelar' : 'Esc cancela';
    em.dataset.quality = it?.quality === 'Sem perda' ? 'ok' : it?.quality === 'Com perda' ? 'loss' : '';
    if (it && !w.drag) el.querySelectorAll('.item')[i].focus({ preventScroll: true });
  }
  function remove() {
    if (el) el.remove();
    el = null;
  }
  function close(done) {
    if (!el) return;
    const old = el;
    el = null;
    old.inert = true;
    old.classList.add('leaving');
    const a = move(
      old,
      done
        ? [
            { transform: 'none', opacity: 1 },
            { transform: 'scale(1.06)', opacity: 1, offset: 0.35 },
            { transform: 'scale(.5)', opacity: 0 },
          ]
        : [
            { transform: 'none', opacity: 1 },
            { transform: 'scale(.7)', opacity: 0 },
          ],
      { duration: done ? 260 : 140, easing: 'ease-in', fill: 'forwards' },
    );
    if (a) a.finished.catch(() => {}).then(() => old.remove());
    else old.remove();
  }
  return {
    open,
    select,
    close,
    remove,
    get el() {
      return el;
    },
  };
}
