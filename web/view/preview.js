// Prévia da área de trabalho em 1920x1080, reduzida para caber no quadro.
import { ICON_STYLES } from '../art/icons.js';
import { paintTray, paintApps, paintNotice, paintWheels } from './glasstray.js';
import {
  ACCENTS,
  KINDS,
  PLACES,
  isLight,
  hasTray,
  trayOf,
  glassOf,
  glassLook,
  barLook,
  barAlpha,
  hasWheels,
  wheelLook,
} from '../model/theme.js';
import { folderIcon, placeIcon, binIcon, startButton, itemIcon } from './artwork.js';

export const VIEWS = ['Área de trabalho', 'Explorador', 'Janelas'];
export const esc = t => String(t).replace(/[&<>"]/g, c => `&#${c.charCodeAt(0)};`);
const fl = (code, size = 16) => `<i class="fl" style="font-size:${size}px">&#x${code};</i>`;
const caption = `<span class="cap">${fl('E921', 11)}${fl('E922', 11)}${fl('E8BB', 11)}</span>`;

const explorer = (
  c,
  vm,
) => `<section class="win" style="left:560px;top:120px;width:1080px;height:680px"><header><span class="tab">${folderIcon('pasta', 18, c)} Área de Trabalho ${fl('E8BB', 9)}</span>${caption}</header>
  <div class="tools">${fl('E72B')}${fl('E72A')}${fl('E74A')}${fl('E72C')}<span class="addr">Usuário  ›  Área de Trabalho</span><span class="addr find">Pesquisar</span></div>
  <div class="body"><nav>${Object.keys(PLACES)
    .slice(0, 12)
    .map((s, i) => `<div class="${i === 2 ? 'on' : ''}">${placeIcon(s, 18, c)}${PLACES[s][0]}</div>`)
    .join('')}</nav><div class="files">${vm.desktop.folders
    .slice(0, 24)
    .map((f, i) => `<div class="${i === 1 ? 'sel' : ''}">${folderIcon(vm.kindOf(f), 64, c)}<span>${esc(f)}</span></div>`)
    .join('')}</div></div></section>`;
const browser = (c, vm) => {
  const brave = [...vm.desktop.files, ...vm.desktop.pins].find(x => /^brave$/i.test(x.name));
  return `<section class="win" style="left:520px;top:70px;width:1000px;height:620px"><header><span class="tab">${brave ? itemIcon(brave, 20, c, vm) : ''} Nova guia ${fl('E8BB', 9)}</span>${caption}</header>
  <div class="tools">${fl('E72B')}${fl('E72A')}${fl('E72C')}<span class="addr">Pesquisar ou digitar um endereço</span></div><div class="page"><div class="search">${fl('E721')} O navegador mantém a própria aparência</div></div></section>
  <section class="win${c.term ? ' term' : ''}" style="left:980px;top:430px;width:820px;height:440px"><header><span class="tab">Windows PowerShell ${fl('E8BB', 9)}</span>${caption}</header>
  <pre${c.term ? '' : ' class="plain"'}>PS C:\\Users\\Voce> <b class="y">git</b> status
On branch <b class="c">main</b>
nothing to commit, working tree clean

PS C:\\Users\\Voce> <b class="y">flutter</b> test
<b class="c">All tests passed!</b>

PS C:\\Users\\Voce> <u></u></pre></section>`;
};

// Refaz uma parte só quando o que ela mostra mudou.
const made = new WeakMap(),
  put = (el, key, make) => {
    if (made.get(el) === key) return;
    made.set(el, key);
    make(el);
  };

// Trecho mostrado: [x, y, largura]. Aproxima o que está sendo configurado; em tela cheia aparece tudo.
const ALL = [0, 0, 1920],
  CLOSE = { 1: [455, 95, 1290], 2: [440, 66, 1440] };
/** Desenha a combinação no quadro. "close" aproxima uma parte: "barra" ou "bandeja". */
export function paintPreview(frame, vm, view, close) {
  const c = vm.draft;
  if (!frame.firstElementChild)
    frame.innerHTML = `<div class="screen"><div class="wall"></div><div class="icons"></div><div class="wins"></div><div class="task"><div class="pins"></div><div class="plaintray">${fl('E70E')}${fl('E701')}${fl('E767')}${fl('E83F', 20)}<span class="clock"></span></div></div><div class="glasstray"></div><div class="glasstray notice"></div><div class="glasstray wheels"></div></div>`;
  const s = frame.firstElementChild,
    part = q => s.querySelector(q),
    url = vm.bigOf(c),
    look = [c.i, c.apps, isLight(c)].join(),
    items = vm.ready ? JSON.stringify(vm.kinds) : '';
  s.className = [
    'screen',
    isLight(c) && 'light',
    c.light === 2 && 'soft',
    'glass' + glassOf(c),
    c.islands && 'islands',
    barLook(c) && 'drawn',
    c.bar && !isLight(c) && 'accentbar',
    c.title && 'accentborder',
    c.left && 'left',
    hasTray(c) && 'glassy',
  ]
    .filter(Boolean)
    .join(' ');
  s.style.setProperty('--a', ACCENTS[c.a][1]);
  s.style.setProperty('--see', (barAlpha(c) / 2.55).toFixed(1) + '%');
  if (url)
    put(part('.wall'), url, el => {
      el.style.backgroundImage = `url(${url})`;
    });
  frame.classList.toggle('drawing', !vm.isDrawn(c));
  put(
    part('.icons'),
    look + items,
    el =>
      (el.innerHTML =
        `<div>${binIcon(false, 52, c)}<span>Lixeira</span></div>` +
        vm.desktop.folders.map(f => `<div>${folderIcon(vm.kindOf(f), 52, c)}<span>${esc(f)}</span></div>`).join('') +
        vm.desktop.files.map(f => `<div>${itemIcon(f, 52, c, vm)}<span>${esc(f.name)}</span></div>`).join('')),
  );
  put(part('.wins'), [view, look, items, c.term].join(), el => (el.innerHTML = [() => '', explorer, browser][view](c, vm)));
  put(part('.pins'), [look, items, c.start].join(), el => {
    el.innerHTML = `<span>${startButton(c, 40)}</span>` + vm.desktop.pins.map(p => `<span>${itemIcon(p, 32, c, vm)}</span>`).join('');
  });
  part('.plaintray .clock').innerHTML =
    new Date().toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' }) + '<br>' + new Date().toLocaleDateString('pt-BR');
  frame.classList.toggle('near', close === 'bandeja');
  frame.dataset.area = JSON.stringify(
    close === 'barra'
      ? [c.left ? 0 : 680, 382.5, 1240]
      : close === 'avisos'
        ? [640, 720, 640]
        : close === 'roletas'
          ? c.wheelConvert && c.wheelTools
            ? [410, 185, 1100]
            : [560, 275, 800]
          : close === 'bandeja'
            ? [1380, 540, 540]
            : CLOSE[view] || ALL,
  );
  const glass = JSON.stringify(glassLook(c)),
    near = close === 'bandeja',
    tray = part('.glasstray:not(.under)');
  if (hasTray(c)) put(tray, JSON.stringify(trayOf(c)) + near + url, el => paintTray(el, trayOf(c), url, near));
  else put(tray, '', el => (el.innerHTML = ''));
  let under = part('.under');
  const drawn = barLook(c);
  if (!drawn) under?.remove();
  else {
    if (!under) part('.pins').prepend((under = Object.assign(document.createElement('i'), { className: 'glasstray under' })));
    put(under, [JSON.stringify(drawn), c.left, c.start, vm.desktop.pins.length, url].join(), el => paintApps(el, drawn, url));
  }
  const warn = part('.notice');
  if (close !== 'avisos') put(warn, '', el => (el.innerHTML = ''));
  else if (c.notices) put(warn, glass + url, el => paintNotice(el, glassLook(c), url));
  else put(warn, 'windows', el => (el.innerHTML = `<div class="plainnotice">${fl('E767', 18)}<i><b></b></i><span>45</span></div>`));
  const wheels = part('.wheels');
  if (close !== 'roletas' || !hasWheels(c)) put(wheels, '', el => (el.innerHTML = ''));
  else
    put(wheels, [JSON.stringify(wheelLook(c)), url, c.wheelConvert, c.wheelTools].join(), el =>
      paintWheels(el, wheelLook(c), url, c.wheelConvert, c.wheelTools),
    );
  fit(frame);
}
export function fit(frame) {
  const s = frame.firstElementChild,
    w = frame.clientWidth,
    h = frame.clientHeight;
  if (!s || !w) return;
  const [x, y, wide] = document.fullscreenElement === frame ? ALL : JSON.parse(frame.dataset.area),
    k = w / wide;
  // Quadro mais baixo que 16:9 (janela estreita): corta em cima na barra e embaixo no resto.
  s.style.transform = `translate(${-x * k}px,${y > 300 ? h - 1080 * k : -y * k}px) scale(${k})`;
}
export const kindOptions = now =>
  Object.entries(KINDS)
    .map(([k, v]) => `<option value="${k}"${k === now ? ' selected' : ''}>${v[0]}</option>`)
    .join('');
export const styleName = c => ICON_STYLES[c.i][1];
