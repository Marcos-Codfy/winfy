// VIEW: liga a tela ao viewmodel.
import * as M from '../../../../web/tray/model.js';
import { createViewModel } from '../viewmodel.js';
import { tray, popup, time } from '../../../../web/tray/tray.js';
import { fitGlass, followLight } from '../../../../web/tray/glass.js';
import { loadBacks, paint, pixelsBehind } from './backdrop.js';
import { morph } from '../../../../web/tray/morph.js';
import * as motion from '../../../../web/tray/motion.js';

const $ = s => document.querySelector(s),
  KEY = 'winfy-bandeja';
const read = () => {
  try {
    return JSON.parse(localStorage.getItem(KEY)) || {};
  } catch {
    return {};
  }
};
const vm = createViewModel(read()),
  stage = $('#stage'),
  island = $('#tray');
let box = null,
  boxName = null,
  opener = null;

const choices = (id, list, key) => {
  $(id).innerHTML = list.map(([v, n]) => `<button type="button" data-set="${key}" data-value="${v}">${n}</button>`).join('');
};
choices('#layouts', M.LAYOUTS, 'layout');
choices('#icons', M.ICONS, 'icons');
choices('#colors', M.COLORS, 'color');
choices('#backs', M.BACKS, 'back');
choices('#places', M.PLACES, 'place');
choices('#sizes', M.SIZES, 'size');
$('#looks').innerHTML = M.LOOKS.map(
  l =>
    `<button type="button" class="look" data-look="${l.id}"><span class="mini-stage"><span class="tray"></span></span><b>${l.name}</b><small>${l.note}</small></button>`,
).join('');

function dress(host, look, icons, color) {
  host.dataset.icons = icons;
  host.dataset.color = color;
  host.dataset.ink = M.isLight(look) ? 'escuro' : 'claro';
  host.style.setProperty('--ink', look.ink);
  host.style.setProperty('--lift', M.tileLift(look));
  host.style.setProperty('--on-ink', M.onColors(look, color, 0)[1]);
  [0, 1, 2, 3].forEach(i => host.style.setProperty('--on' + (i + 1), M.onColors(look, color, i)[0]));
  M.palette(look, color).forEach((c, i) => host.style.setProperty('--c' + (i + 1), c));
}
/** Devolve o pior contraste do texto entre os vidros do grupo. */
function glaze(host, scene, look, color, alpha, k, lift = 0) {
  return Math.min(
    21,
    ...[...host.querySelectorAll('.glass')].map(el => {
      const px = pixelsBehind(el, scene, vm.back, k, vm.place),
        a = vm.protect ? M.safeAlpha(px, look, alpha, color, lift) : alpha;
      fitGlass(el, look, a, k);
      return M.worst(px, look, a, look.ink, lift);
    }),
  );
}
function drawBox() {
  if (box) {
    box.style.setProperty('--k', vm.size);
    glaze(box, stage, M.lookOf(vm.look), vm.color, vm.alpha, vm.size, M.tileLift(M.lookOf(vm.look)));
  }
}
function drawLook() {
  const look = M.lookOf(vm.look);
  paint(stage, vm.back, vm.size, vm.place);
  stage.style.setProperty('--k', vm.size);
  dress(stage, look, vm.icons, vm.color);
  if (island.dataset.layout !== vm.layout) {
    island.dataset.layout = vm.layout;
    island.innerHTML = tray(vm.pc, vm.layout);
  }
  const c = glaze(island, stage, look, vm.color, vm.alpha, vm.size);
  drawBox();
  const good = c >= 4.5;
  $('#reading').dataset.ok = good;
  $('#reading').textContent =
    `Contraste do texto: ${c.toFixed(1).replace('.', ',')}:1. ${good ? 'Leitura confortável.' : 'Abaixo de 4,5:1, cansa a vista. Ligue a proteção.'}`;
  document.querySelectorAll('[data-set]').forEach(b => b.setAttribute('aria-pressed', String(vm[b.dataset.set]) === b.dataset.value));
  $('#alpha').value = Math.round(vm.alpha * 100);
  $('#alpha-text').textContent = Math.round(vm.alpha * 100) + '%';
  $('#protect').checked = vm.protect;
  document.querySelectorAll('.look').forEach(b => {
    const l = M.lookOf(b.dataset.look),
      scene = b.querySelector('.mini-stage'),
      t = b.querySelector('.tray');
    b.setAttribute('aria-pressed', l.id === vm.look);
    paint(scene, vm.back, 1, vm.place);
    dress(scene, l, l.icons, l.color);
    if (!t.firstChild) t.innerHTML = tray(vm.pc, 'ilha', true);
    glaze(scene, scene, l, l.color, l.alpha, 1);
  });
  try {
    localStorage.setItem(KEY, JSON.stringify(vm.keep()));
  } catch {
    /* sem armazenamento, a prévia funciona igual */
  }
}
function drawPc() {
  morph(island, tray(vm.pc, vm.layout));
  if (box) morph(box, popup(boxName, vm.pc));
}
function drawOpen() {
  const old = box;
  box = null;
  if (old) {
    old.inert = true;
    motion.sink(old, island.firstElementChild).then(() => old.remove());
  }
  if (vm.open) {
    box = document.createElement('div');
    box.className = 'popbox';
    boxName = vm.open;
    box.innerHTML = popup(vm.open, vm.pc);
    stage.append(box);
    drawBox();
    motion.grow(box.firstElementChild, opener?.closest('.glass') || island);
    box.querySelector('button')?.focus({ preventScroll: true });
  }
  island.querySelectorAll('[data-act]').forEach(b => {
    if (['panel', 'hidden', 'calendar'].includes(b.dataset.act)) b.setAttribute('aria-expanded', b.dataset.act === vm.open);
  });
}
vm.subscribe(what => ({ look: drawLook, pc: drawPc, level: drawPc, open: drawOpen })[what]());

const act = {
  panel: b => {
    opener = b;
    vm.show('panel');
    motion.tell(b.querySelector('.ic-battery'));
  },
  hidden: b => {
    opener = b;
    vm.show('hidden');
  },
  calendar: b => {
    opener = b;
    vm.show('calendar');
  },
  language: b => {
    vm.language();
    motion.roll(b.querySelector('.lang'));
  },
  toggle: b => {
    const k = b.dataset.key;
    vm.toggle(k);
    motion.tell(b.querySelector('.ic'), vm.pc[k]);
    if (k === 'wifi' || k === 'plane') motion.tell(island.querySelector('.ic-wifi'), vm.pc.wifi);
  },
  mute: b => {
    vm.toggle('muted');
    [b.querySelector('.ic'), island.querySelector('.ic-sound')].forEach(i => motion.tell(i, !vm.pc.muted));
  },
  play: b => {
    vm.toggle('playing');
    motion.tell(b.querySelector('.ic'));
  },
  prev: b => motion.tell(b.querySelector('.ic')),
  next: b => motion.tell(b.querySelector('.ic')),
  photo: b => {
    motion.tell(b.querySelector('.ic'));
    vm.close();
    motion.snapshot(stage, island);
  },
  nudge: b => motion.tell(b.querySelector('.ic')),
  project: b => {
    vm.project();
    motion.tell(b.querySelector('.ic'));
    motion.roll(b.querySelector('small'));
  },
};
stage.addEventListener('click', e => {
  const b = e.target.closest('[data-act]');
  if (b) {
    motion.drop(b, e);
    act[b.dataset.act](b);
  } else if (vm.open && !e.target.closest('.popbox')) vm.close();
});
stage.addEventListener('input', e => {
  const k = e.target.dataset.level;
  if (k) vm.level(k, +e.target.value);
});
stage.addEventListener('change', e => {
  if (e.target.dataset.level === 'volume') motion.tell(island.querySelector('.ic-sound'));
});
addEventListener('keydown', e => {
  if (e.key === 'Escape' && vm.open) {
    const b = opener;
    vm.close();
    b?.focus();
  }
});
followLight(stage);

document.querySelector('main').addEventListener('click', e => {
  const l = e.target.closest('[data-look]'),
    s = e.target.closest('[data-set]');
  if (l) {
    vm.pick(l.dataset.look);
    motion.gulp(island);
  }
  if (s) {
    vm.set({ [s.dataset.set]: s.dataset.set === 'size' ? +s.dataset.value : s.dataset.value });
    if (s.dataset.set !== 'back' && s.dataset.set !== 'place') motion.gulp(island);
  }
});
$('#alpha').addEventListener('input', e => vm.set({ alpha: e.target.value / 100 }));
$('#protect').addEventListener('change', e => vm.set({ protect: e.target.checked }));
$('#copy').addEventListener('click', async () => {
  const text = vm.summary(),
    out = $('#copied');
  try {
    await navigator.clipboard.writeText(text);
    out.textContent = 'Copiado. Cole no chat.';
  } catch {
    out.textContent = text;
  }
});
setInterval(
  () =>
    document.querySelectorAll('.clock').forEach(c => {
      const t = time();
      if (c.textContent !== t) {
        c.textContent = t;
        motion.roll(c);
      }
    }),
  5000,
);
let wait;
addEventListener('resize', () => {
  clearTimeout(wait);
  wait = setTimeout(drawLook, 120);
});
Promise.all([loadBacks(), document.fonts.ready]).then(() => {
  drawLook();
  document.documentElement.dataset.ready = '1';
  if (vm.open) drawOpen();
});
window.preview = vm;
