// VIEW: liga teclado, ponteiro e tela ao viewmodel.
import * as T from '../../../../web/tray/model.js';
import { followLight } from '../../../../web/tray/glass.js';
import { gulp } from '../../../../web/tray/motion.js';
import { createViewModel } from '../viewmodel.js';
import { SHAPES, centerFor, outline } from '../model.js';
import { BACKS, loadBacks, drawFiles, pixelsBehind } from './desk.js';
import { createWheel } from './wheel.js';
import { plate } from './icons.js';

const $ = s => document.querySelector(s),
  KEY = 'winfy-roletas';
const read = () => {
  try {
    return JSON.parse(localStorage.getItem(KEY)) || {};
  } catch {
    return {};
  }
};
const vm = createViewModel(read()),
  stage = $('#stage'),
  folder = $('#folder'),
  files = $('#files'),
  ghost = $('#ghost'),
  hint = $('#hint'),
  wheel = createWheel($('#layer'), vm);
let pointer = { x: 0, y: 0 },
  opened = null,
  center = null,
  back = null,
  toast = 0,
  press = null;

const seg = (id, key, list) => {
  $(id).innerHTML = list.map(([v, n]) => `<button type="button" data-set="${key}" data-value="${v}">${n}</button>`).join('');
};
$('#shapes').innerHTML = Object.entries(SHAPES)
  .map(
    ([id, s]) =>
      `<button type="button" class="shape" data-set="shape" data-value="${id}">${
        id === 'gotas'
          ? `<svg viewBox="0 0 420 420" aria-hidden="true">${[...Array(7)]
              .map((_, i) => {
                const a = ((-90 + (i * 360) / 7) * Math.PI) / 180;
                return `<circle cx="${210 + 138 * Math.cos(a)}" cy="${210 + 138 * Math.sin(a)}" r="45" class="${i ? '' : 'hot'}"/>`;
              })
              .join('')}</svg>`
          : `<svg viewBox="${-(420 - 2 * s.outer) / 2} ${-(420 - 2 * s.outer) / 2} 420 420" aria-hidden="true"><path fill-rule="evenodd" d="${outline(id)}"/><circle class="hot" cx="${s.outer}" cy="${s.outer - (s.outer + s.inner) / 2}" r="30"/></svg>`
      }<b>${s.name}</b><small>${s.note}</small></button>`,
  )
  .join('');
seg(
  '#looks',
  'look',
  T.LOOKS.map(l => [l.id, l.name]),
);
seg('#colors', 'color', [
  ['branco', 'Neutro'],
  ['codfy', 'Codfy'],
]);
seg(
  '#backs',
  'back',
  Object.entries(BACKS).map(([k, [n]]) => [k, n]),
);

const local = e => {
  const s = stage.getBoundingClientRect();
  return { x: e.clientX - s.left, y: e.clientY - s.top };
};
function choices() {
  stage.style.backgroundImage = `url(${BACKS[vm.back][1]})`;
  document.querySelectorAll('[data-set]').forEach(b => b.setAttribute('aria-pressed', String(vm[b.dataset.set] === b.dataset.value)));
  try {
    localStorage.setItem(KEY, JSON.stringify({ shape: vm.shape, look: vm.look, color: vm.color, back: vm.back }));
  } catch {
    /* sem armazenamento, a escolha vale até fechar */
  }
}
function showHint() {
  const text = vm.wheel?.drag ? 'Solte em cima do formato' : vm.held && !vm.wheel ? "Agora aperte a tecla '" : '';
  hint.textContent = text;
  hint.hidden = !text;
}
function drawGhost() {
  const show = (vm.held && press?.moved) || vm.wheel?.drag;
  ghost.hidden = !show;
  stage.toggleAttribute('data-drag', !!vm.held);
  if (!show) return;
  const f = vm.wheel?.file || vm.held;
  if (ghost.dataset.id !== String(f.id)) {
    ghost.dataset.id = f.id;
    ghost.innerHTML = plate(f.kind);
  }
  ghost.style.transform = `translate(${pointer.x}px,${pointer.y}px)`;
}
function run(file) {
  // só simula o andamento; no Winfy quem informa é o conversor
  const began = performance.now(),
    tick = now => {
      if (vm.progress(file.id, (now - began) / 1900)) requestAnimationFrame(tick);
    };
  requestAnimationFrame(tick);
}
vm.listen((what, data) => {
  if (what === 'choice') {
    wheel.remove();
    choices();
  }
  if (what === 'open') {
    back = document.activeElement;
    center = centerFor(pointer.x, pointer.y, stage.clientWidth, stage.clientHeight, vm.shape);
    opened = { ...pointer };
    wheel.open(center, pixelsBehind(stage, folder, vm.back, center, SHAPES[vm.shape].outer));
  }
  if (what === 'select') wheel.select();
  if (what === 'close') {
    wheel.close(!!data);
    if (back?.isConnected) back.focus({ preventScroll: true });
  }
  if (what === 'files') {
    drawFiles(files, vm.files, data);
    if (data) run(data);
  }
  if (what === 'progress') files.querySelector(`[data-id="${data.id}"] .arc`)?.style.setProperty('--p', data.progress);
  if (what === 'done') {
    drawFiles(files, vm.files);
    gulp(files.querySelector(`[data-id="${data.id}"] .plate`));
  }
  if (what === 'message') {
    const m = vm.message,
      box = $('#toast');
    clearTimeout(toast);
    box.querySelector('span').textContent = m.text;
    box.querySelector('button').hidden = !m.undo;
    box.classList.add('show');
    toast = setTimeout(() => box.classList.remove('show'), 4200);
  }
  drawGhost();
  showHint();
});

// ---- ponteiro ----
stage.addEventListener('pointerdown', e => {
  pointer = local(e);
  if (e.button) return;
  if (vm.wheel) {
    const i = e.target.closest('.item');
    if (i) vm.select(+i.dataset.i);
    else vm.point(pointer.x - center.x, pointer.y - center.y);
    e.preventDefault();
    press = null;
    vm.choose();
    return;
  }
  const f = e.target.closest('.grab')?.closest('.file');
  if (!f) return;
  press = { ...pointer, moved: false };
  vm.hold(+f.dataset.id);
});
addEventListener('pointermove', e => {
  pointer = local(e);
  if (press && Math.hypot(pointer.x - press.x, pointer.y - press.y) > 5) press.moved = true;
  if (vm.wheel && opened && Math.hypot(pointer.x - opened.x, pointer.y - opened.y) > 8) {
    opened = { x: -1e4, y: 0 };
    vm.point(pointer.x - center.x, pointer.y - center.y);
  }
  drawGhost();
});
addEventListener('pointerup', () => {
  if (!press) return;
  press = null;
  if (vm.wheel?.drag || !vm.wheel) vm.choose();
});
addEventListener('pointercancel', () => {
  press = null;
  vm.close();
});
addEventListener('blur', () => {
  press = null;
  vm.close();
});
stage.addEventListener('dragstart', e => e.preventDefault());
stage.addEventListener('click', e => {
  const s = e.target.closest('.stop');
  if (s) vm.remove(+s.closest('.file').dataset.id);
});

// ---- teclado ----
const isQuote = e => e.code === 'Backquote' || e.key === "'" || e.key === '"';
const spotOf = el => {
  const s = stage.getBoundingClientRect(),
    b = el.getBoundingClientRect();
  pointer = { x: b.left + b.width / 2 - s.left, y: b.top + b.height / 2 - s.top };
};
function convertFocused() {
  const f = document.activeElement?.closest?.('.file') || files.querySelector('.file');
  spotOf(f);
  vm.openConvert(+f.dataset.id, false);
}
addEventListener('keydown', e => {
  if (e.ctrlKey && e.code === 'Space') {
    e.preventDefault();
    if (e.repeat) return;
    if (!pointer.x && !pointer.y) spotOf(stage);
    vm.openTools();
    return;
  }
  if (isQuote(e) && !e.repeat && !e.ctrlKey && !e.altKey) {
    if (vm.held && !vm.wheel) {
      e.preventDefault();
      vm.openConvert(vm.held.id, true);
      return;
    }
    if (!vm.wheel && document.activeElement?.closest('.file')) {
      e.preventDefault();
      convertFocused();
      return;
    }
  }
  if (!vm.wheel) return;
  const n = +e.key;
  if (e.key === 'Escape') {
    press = null;
    vm.close();
  } else if (e.key === 'ArrowRight' || e.key === 'ArrowDown') vm.step(1);
  else if (e.key === 'ArrowLeft' || e.key === 'ArrowUp') vm.step(-1);
  else if (e.key === 'Tab') vm.step(e.shiftKey ? -1 : 1);
  else if (e.key === 'Enter' || e.key === ' ') vm.choose();
  else if (n >= 1 && n <= vm.wheel.items.length) {
    vm.select(n - 1);
    vm.choose();
  } else return;
  e.preventDefault();
});
$('#try-convert').addEventListener('click', () => {
  stage.scrollIntoView({ block: 'nearest' });
  const f = files.querySelector('.file');
  spotOf(f);
  vm.openConvert(+f.dataset.id, false);
});
$('#try-tools').addEventListener('click', () => {
  stage.scrollIntoView({ block: 'nearest' });
  spotOf(stage);
  vm.openTools();
});
$('#toast button').addEventListener('click', () => vm.message?.undo?.());
document.addEventListener('click', e => {
  const b = e.target.closest('[data-set]');
  if (b) vm.set(b.dataset.set, b.dataset.value);
});
$('#copy').addEventListener('click', async () => {
  const text = `Roletas do Winfy: formato ${SHAPES[vm.shape].name}, vidro ${T.lookOf(vm.look).name}, cor ${vm.color === 'branco' ? 'Neutro' : 'Codfy'}`;
  try {
    await navigator.clipboard.writeText(text);
    $('#copied').textContent = 'Copiado. É só colar na conversa.';
  } catch {
    $('#copied').textContent = text;
  }
});
followLight(stage);
loadBacks().then(() => {
  choices();
  drawFiles(files, vm.files);
  document.body.dataset.ready = '';
});
window.roletas = vm;
