// Liga os dados à tela: navegação, barra de ações, avisos e respostas do programa.
import { send, onMessage } from './model/bridge.js';
import { Cursors } from './model/cursors.js';
import { createLivePointers } from './view/livepointers.js';
import { createTheme } from './viewmodel/theme.js';
import { valueOf } from './model/theme.js';
import { createPointer } from './viewmodel/pointer.js';
import { MENU, page, home, stage, viewTabs, targetOf, monitor } from './view/sections.js';
import { paintPreview, fit, esc } from './view/preview.js';
import { glyph } from './view/glyphs.js';
import { ask, toast } from './view/dialogs.js';
import * as motion from './view/motion.js';

const $ = q => document.querySelector(q),
  $$ = q => document.querySelectorAll(q);
const theme = createTheme(),
  pointer = createPointer(),
  vms = { theme, pointer },
  pointers = createLivePointers(pointer);
const DEFAULT_VIEW = { fundo: 0, icones: 1, barra: 0, bandeja: 0, cores: 2, pastas: 0 };
const [startPage, startLook] = location.hash.slice(1).split('@');
let now = '',
  view = 0,
  job = null,
  message = null,
  admin = true;

// ---- aparência do próprio Winfy ----
const setLook = dark => {
  document.documentElement.dataset.look = dark ? 'dark' : 'light';
  $('#look').innerHTML = glyph(dark ? 'tema' : 'lua', 22) + `<span>${dark ? 'Modo claro' : 'Modo escuro'}</span>`;
};
const savedLook = startLook || localStorage.getItem('look') || 'escuro';

// ---- telas ----
const vmNow = () => vms[targetOf(now)];
function go(name) {
  if (!MENU.some(m => m[0] === name)) name = name === 'windows' ? 'fundo' : 'inicio';
  if (name === now) return;
  now = name;
  view = DEFAULT_VIEW[name] ?? 0;
  message = null;
  $('main').innerHTML =
    name === 'inicio'
      ? '<div id="home"></div>'
      : `<header class="head"><h1></h1><p></p></header><div class="split"><div id="options"></div><aside id="side">${name === 'ponteiro' ? stage : `<div id="tabs"></div><div id="frame"></div><button id="big" class="quiet">${glyph('ampliar', 20)} Ver em tela cheia</button>`}</aside></div>`;
  $$('#menu a').forEach(a =>
    a.getAttribute('href') === '#' + name ? a.setAttribute('aria-current', 'page') : a.removeAttribute('aria-current'),
  );
  render();
  $('main').scrollTop = 0;
  motion.enter($$(name === 'inicio' ? '.now,.combo' : '.group,.folders label'));
  if (targetOf(name) === 'theme') theme.drawAll();
}

function render(live) {
  const focus = document.activeElement,
    key =
      focus?.name && focus.type === 'radio'
        ? `input[name="${focus.name}"]:checked`
        : focus?.dataset?.folder
          ? `[data-folder="${focus.dataset.folder}"]`
          : null;
  if (now === 'inicio') $('#home').innerHTML = home(theme, pointer);
  else {
    const vm = vmNow();
    if (!live) {
      const p = page(now, vm),
        find = $('#find')?.value;
      $('.head h1').textContent = p.title;
      $('.head p').textContent = p.lead;
      setOptions(p.options);
      if (find) {
        $('#find').value = find;
        filter(find);
      }
      if (key) $(key)?.focus();
    }
    if (vm === theme) preview();
  }
  pointers.refresh();
  bar();
}
// Ao marcar uma opção, quase sempre só muda qual está marcada: nesse caso não remonta a lista inteira.
const bare = html => html.replace(/(<input type="radio"[^>]*?) checked>/g, '$1>');
let shown = {};
function setOptions(html) {
  const host = $('#options'),
    plain = bare(html);
  // Controles que a pessoa arrasta guardam o próprio valor: esses são sempre refeitos.
  if (shown.host === host && shown.plain === plain && !html.includes('data-live')) {
    for (const [, name, value] of html.matchAll(/<input type="radio" name="(\w+)" value="([^"]*)"[^>]*? checked>/g)) {
      const i = host.querySelector(`input[name="${name}"][value="${value}"]`);
      if (i) i.checked = true;
    }
  } else host.innerHTML = html;
  shown = { host, plain };
}
function preview() {
  if (targetOf(now) !== 'theme') return;
  $('#tabs').innerHTML = now === 'barra' || now === 'bandeja' || now === 'avisos' || now === 'roletas' ? '' : viewTabs(view);
  paintPreview($('#frame'), theme, view, now);
}
const filter = text =>
  $$('.folders label').forEach(l => {
    l.hidden = !l.dataset.name.includes(text.trim().toLowerCase());
  });

// ---- barra de ações: sempre diz se o que está na tela já está no Windows ----
const FIELDS_OF = {
  fundo: ['w', 'svg', 'right'],
  icones: ['i', 'apps'],
  barra: ['islands', 'glass', 'left', 'bar', 'start'],
  bandeja: ['tray', 'trayIcons', 'trayColor', 'trayOwn', 'trayDrops'],
  avisos: ['notices'],
  roletas: ['wheelConvert', 'wheelTools', 'wheelGlass', 'wheelColor', 'wheelKey', 'wheelShortcut', 'wheelEditors'],
  cores: ['light', 'a', 'title', 'term'],
};
// Marca no menu a seção que tem algo por aplicar.
const isDirty = id => {
  if (id === 'ponteiro') return !!pointer.used && pointer.pending().length > 0;
  if (!theme.used) return false;
  if (id === 'pastas') return theme.pending().some(t => t.includes('outro símbolo'));
  return (FIELDS_OF[id] || []).some(k => valueOf(theme.used, k) !== valueOf(theme.draft, k));
};
function bar() {
  $$('#menu a').forEach(a => a.classList.toggle('dirty', isDirty(a.hash.slice(1))));
  const vm = vmNow(),
    list = vm ? vm.pending() : [],
    fresh = vm && !vm.used,
    dirty = fresh || list.length > 0;
  $('#bar').hidden = !vm && !job && !message;
  $('#bar').classList.toggle('busy', !!job);
  $('#actions').hidden = !vm || !!job;
  $('#gauge').hidden = !job;
  $('main').inert = $('#menu').inert = !!job;
  const state = job
    ? ['', job.text]
    : message
      ? message
      : !vm
        ? ['', '']
        : fresh
          ? ['warn', 'Prévia. O Windows ainda está com a aparência original.']
          : dirty
            ? [
                'warn',
                `${list.length === 1 ? '1 alteração não aplicada' : list.length + ' alterações não aplicadas'}`,
                (vm === theme && !theme.ready ? 'Lendo os programas do PC para poder aplicar. ' : '') + list.join(' · '),
              ]
            : ['ok', 'Em uso no Windows'];
  $('#status').className = state[0];
  $('#status').innerHTML = `<b>${esc(state[1])}</b>${state[2] ? `<small title="${esc(state[2])}">${esc(state[2])}</small>` : ''}`;
  if (job) {
    $('#gauge i').style.width = (job.ratio == null ? 100 : job.ratio * 100) + '%';
    $('#gauge').classList.toggle('open', job.ratio == null);
  }
  if (!vm) return;
  $('#undo').disabled = !vm.canUndo();
  $('#discard').hidden = fresh || !dirty;
  $('#keep').disabled = !!vm.findSaved(vm.draft);
  $('#keep').title = $('#keep').disabled ? 'Esta combinação já está salva' : '';
  $('#apply').disabled = !dirty || (vm === theme && !theme.ready);
  $('#apply').title = vm === theme && !theme.ready ? 'Ainda lendo os programas do PC' : !dirty ? 'Já está em uso' : '';
}
const say = (kind, text, more) => {
  message = [kind, text, more];
  bar();
};

// ---- ações ----
async function apply(vm) {
  if (job) return;
  message = null;
  job = { kind: 'apply', vm, sent: { draft: { ...vm.draft }, kinds: { ...vm.kinds } }, text: 'Preparando' };
  bar();
  try {
    await vm.apply((text, ratio) => {
      job.text = text;
      job.ratio = ratio;
      bar();
    });
  } catch (e) {
    send({ type: 'error', text: String((e && e.stack) || e) });
  }
}
async function restore(vm) {
  const win = vm === theme;
  if (
    !(await ask({
      title: win ? 'Voltar o Windows ao original?' : 'Voltar o ponteiro ao original?',
      text: win
        ? 'Papel de parede, ícones, cores e barra de tarefas voltam ao que eram antes do Winfy. Suas combinações continuam salvas.'
        : 'O ponteiro volta ao que era antes do Winfy. Suas combinações continuam salvas.',
      ok: 'Voltar ao original',
    }))
  )
    return;
  job = { kind: 'restore', vm, text: 'Voltando ao original' };
  message = null;
  bar();
  vm.restore();
}
async function keep(vm) {
  const name = await ask({
    title: 'Salvar combinação',
    text: 'Ela aparece no Início, pronta para usar com um clique.',
    field: 'Nome',
    hint: vm.titleOf(vm.draft),
    ok: 'Salvar',
  });
  if (!name) return;
  const from = $('#frame') || $('#stage');
  vm.keep(name === true ? '' : name);
  toast('Combinação salva no Início');
  motion.fly(from, $('#menu a[href="#inicio"]'));
}
const pick = ref => {
  const [t, i] = ref.split(':');
  return [vms[t], +i, vms[t].favorites[+i]];
};

document.addEventListener('click', async e => {
  const b = e.target.closest('button');
  if (!b) return;
  const d = b.dataset;
  if (d.view) {
    view = +d.view;
    preview();
    $(`[data-view="${view}"]`).focus();
  } else if (d.use) {
    const [vm, , c] = pick(d.use);
    vm.preview(c);
    apply(vm);
  } else if (d.see) {
    const [vm, , c] = pick(d.see);
    vm.preview(c);
    location.hash = vm === theme ? 'fundo' : 'ponteiro';
  } else if (d.rename) {
    const [vm, i, c] = pick(d.rename),
      name = await ask({
        title: 'Renomear combinação',
        text: 'Deixe em branco para usar o nome automático.',
        field: 'Nome',
        value: c.name || '',
        hint: vm.titleOf({ ...c, name: '' }),
        ok: 'Renomear',
      });
    if (name) vm.rename(i, name === true ? '' : name);
  } else if (d.remove) {
    const [vm, i, c] = pick(d.remove),
      title = vm.titleOf(c);
    await motion.crumple(b.closest('.combo'));
    const undo = vm.remove(i);
    toast(`${title} removida`, undo);
  } else if ('trayReset' in d) theme.resetTrayColors();
  else if (d.restore) restore(vms[d.restore]);
});
document.addEventListener('change', e => {
  const t = e.target,
    vm = vmNow();
  if (t.dataset.folder) return theme.setKind(theme.desktop.folders[+t.dataset.folder], t.value);
  if (t.dataset.live) {
    vm.endGroup();
    if (vm === theme) render();
    return;
  }
  if (t.type !== 'radio' || !vm) return;
  if (vm === pointer) return vm.change({ [t.name]: t.value });
  if (t.name === 'w') vm.setWallpaper(+t.value);
  else if (t.name === 'tray') vm.setTray(+t.value);
  else if (t.name === 'trayColor') vm.setTrayColor(+t.value);
  else vm.change({ [t.name]: +t.value });
});
document.addEventListener('input', e => {
  const t = e.target,
    k = t.dataset.live;
  if (t.id === 'find') return filter(t.value);
  if (!k) return;
  if (t.type === 'range') t.nextElementSibling.value = t.value + t.dataset.unit;
  vmNow().change({ [k]: t.type === 'range' ? +t.value : t.value }, k);
});
document.addEventListener('keydown', e => {
  if (!e.ctrlKey || job || $('#ask').open || /^(text|search)$/.test(e.target.type)) return;
  const k = e.key.toLowerCase();
  if (k === 'z' && vmNow()) {
    e.preventDefault();
    vmNow().undo();
  }
  if (k === 's' && vmNow() && !$('#keep').disabled) {
    e.preventDefault();
    keep(vmNow());
  }
});
document.addEventListener('pointermove', e => {
  const s = e.target.closest?.('#stage');
  if (!s) return;
  const box = s.getBoundingClientRect(),
    k = pointer.draft.size / 32;
  const role = e.target.dataset.role || 'Arrow',
    [hx, hy] = Cursors.HOTSPOT[role];
  pointers.setRole(role);
  $('#ghost').style.left = e.clientX - box.left - hx * k + 'px';
  $('#ghost').style.top = e.clientY - box.top - hy * k + 'px';
});
document.addEventListener('click', e => {
  if (e.target.closest('#big')) $('#frame').requestFullscreen();
});
document.addEventListener('fullscreenchange', () => {
  const f = $('#frame');
  if (!f) return;
  fit(f);
});

// ---- montagem ----
$('#menu').insertAdjacentHTML(
  'afterbegin',
  `<div class="brand">${monitor()}<b>win<i>f</i><u>y</u></b></div><nav aria-label="Seções">${MENU.map(([id, name, group]) => `${group ? `<h2>${group}</h2>` : ''}<a href="#${id}">${glyph(id)}<span>${name}</span></a>`).join('')}</nav>`,
);
$('#undo').innerHTML = glyph('desfazer', 20) + '<span>Desfazer</span>';
$('#discard').innerHTML = glyph('descartar', 20) + '<span>Descartar</span>';
$('#keep').innerHTML = glyph('salvar', 20) + '<span>Salvar combinação</span>';
$('#apply').innerHTML = glyph('aplicar', 20) + '<span>Aplicar no Windows</span>';
$('#undo').onclick = () => vmNow().undo();
$('#discard').onclick = () => vmNow().discard();
$('#keep').onclick = () => keep(vmNow());
$('#apply').onclick = () => apply(vmNow());
$('#look').onclick = () => {
  const dark = document.documentElement.dataset.look !== 'dark';
  localStorage.setItem('look', dark ? 'escuro' : 'claro');
  motion.ripple($('#look'), () => setLook(dark));
};
setLook(savedLook !== 'claro');
new ResizeObserver(() => requestAnimationFrame(() => $('#frame') && fit($('#frame')))).observe($('main'));
addEventListener('hashchange', () => go(location.hash.slice(1).split('@')[0]));

let lastWall;
for (const vm of Object.values(vms))
  vm.subscribe(what => {
    if (what === 'draft' || what === 'live') message = null;
    if (now === 'inicio' && (what === 'live' || what === 'draft')) return bar();
    render(what === 'live');
    const c = theme.draft,
      wall = [c.w, c.svg, c.right].join();
    if (vm === theme && what === 'draft' && wall !== lastWall) {
      lastWall = wall;
      theme.drawAll();
    }
  });

// ---- respostas do programa ----
const read = text => {
  try {
    return text ? JSON.parse(text) : {};
  } catch {
    toast('Uma configuração salva estava ilegível; usei o padrão');
    return {};
  }
};
onMessage(async msg => {
  if (msg.type === 'state') {
    const c = msg.config;
    admin = c.admin;
    theme.load(read(c.theme), c.applied);
    pointer.load(read(c.cursor), c.cursorApplied);
    const first = startPage || 'inicio';
    go(first);
    if (msg.auto && first === 'ponteiro') return apply(pointer);
    if (msg.shot && first === 'ponteiro') return setTimeout(() => send({ type: 'shot' }), 700);
    send({ type: 'catalog' });
    if (first === 'inicio') theme.drawAll();
  }
  if (msg.type === 'catalog') {
    await theme.loadCatalog(msg.config);
    if (msg.auto) return apply(theme);
    if (!admin && !msg.shot) toast('Sem administrador, a pasta padrão e alguns atalhos não mudam.');
    if (msg.shot) {
      if (/inicio|fundo/.test(now)) await theme.drawAll();
      else while (!theme.isDrawn(theme.draft)) await new Promise(r => setTimeout(r, 100));
      setTimeout(() => send({ type: 'shot' }), 700);
    }
  }
  if (msg.type === 'applied') {
    if (msg.config?.iconKeys) theme.setStock(msg.config);
    const { vm, sent } = job;
    job = null;
    vm.confirm(sent);
    if (msg.config.failed) say('ok', 'Aplicado no Windows', `${msg.config.failed} atalhos não puderam mudar`);
    else say('ok', 'Aplicado no Windows');
    motion.stamp($('#monitor'));
    if (now === 'inicio') {
      toast('Aplicado no Windows');
      message = null;
      bar();
    }
  }
  if (msg.type === 'restored') {
    const { vm } = job;
    job = null;
    vm.restored();
    toast(vm === theme ? 'O Windows voltou à aparência original' : 'O ponteiro voltou ao original');
    bar();
  }
  if (msg.type === 'failed') {
    const old = job;
    job = null;
    if (old?.kind === 'apply') {
      if (old.vm.thumbBefore !== undefined) old.vm.thumb = old.vm.thumbBefore;
      old.vm.save();
    } // a combinação não entrou em uso
    say('bad', 'Não deu certo. Tente de novo.', msg.config);
  }
});
send({ type: 'home' });
