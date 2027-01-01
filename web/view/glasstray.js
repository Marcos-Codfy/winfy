// Bandeja de vidro na prévia: a mesma ilha e o mesmo painel do Windows, só para olhar.
import css from '../../ui/tray.css';
import * as M from '../tray/model.js';
import { tray, popup } from '../tray/tray.js';
import { fitGlass, glassLayers } from '../tray/glass.js';
import { icon, battery } from '../tray/icons.js';
import { TOOLS, FORMATS, placeOf } from '../wheel/model.js';
import { TOOL_ART } from '../wheel/icons.js';

// Os estilos da bandeja valem só dentro dela.
document.head.append(Object.assign(document.createElement('style'), { textContent: `@scope (.glasstray,.trayart){${css}}` }));
const PC = {
  wifi: true,
  bluetooth: true,
  plane: false,
  night: false,
  saver: false,
  light: 60,
  volume: 45,
  muted: false,
  battery: 82,
  playing: false,
  language: 'POR',
  project: 'Só este PC',
};

let wall = { url: null };
/** Cores do papel de parede atrás de um vidro, para a mesma conta de contraste do Windows. */
async function wallOf(url) {
  if (wall.url === url) return wall.canvas;
  const img = new Image(),
    c = document.createElement('canvas');
  img.src = url;
  await img.decode();
  c.width = 480;
  c.height = 270;
  c.getContext('2d', { willReadFrequently: true }).drawImage(img, 0, 0, 480, 270);
  wall = { url, canvas: c };
  return c;
}
function pixels(canvas, el) {
  let x = 0,
    y = 0;
  for (let e = el; e && !e.classList.contains('screen'); e = e.offsetParent) {
    x += e.offsetLeft;
    y += e.offsetTop;
  }
  const d = canvas
      .getContext('2d')
      .getImageData(
        Math.max(0, (x / 4) | 0),
        Math.max(0, (y / 4) | 0),
        Math.max(1, (el.offsetWidth / 4) | 0),
        Math.max(1, (el.offsetHeight / 4) | 0),
      ).data,
    seen = new Map();
  for (let i = 0; i < d.length; i += 4)
    seen.set(((d[i] >> 3) << 10) | ((d[i + 1] >> 3) << 5) | (d[i + 2] >> 3), [d[i], d[i + 1], d[i + 2]]);
  return [...seen.values()];
}

const rounds = new WeakMap();
/** Veste um quadro com o vidro escolhido e ajusta o contraste ao papel de parede que está atrás. */
async function dress(host, o, url, html) {
  const mine = {},
    { look, color } = M.resolve(o),
    lift = M.tileLift(look),
    set = (k, v) => host.style.setProperty(k, v);
  rounds.set(host, mine);
  host.dataset.rim = look.rim;
  set('--ink', look.ink);
  set('--lift', lift);
  set('--tint', `rgb(${look.tint.join(' ')})`);
  set('--on-ink', M.onColors(look, color, 0)[1]);
  M.palette(look, color).forEach((c, i) => {
    set('--c' + (i + 1), c);
    set('--on' + (i + 1), M.onColors(look, color, i)[0]);
  });
  // O desenho dos ícones fica em um elemento interno: dentro de @scope, o seletor não alcança atributos do próprio quadro.
  host.innerHTML = `<div class="style" data-icons="${o.icons}">${html}</div>`;
  host.querySelectorAll('.glass').forEach(el => fitGlass(el, look, look.alpha, 1));
  if (!url) return;
  const canvas = await wallOf(url);
  if (mine === rounds.get(host))
    host
      .querySelectorAll('.glass')
      .forEach(el => fitGlass(el, look, M.safeAlpha(pixels(canvas, el), look, look.alpha, color, el.closest('.popbox') ? lift : 0), 1));
}
/** @param {{look:string,icons:string,color:string,own?:object,layout:string}} o @param {boolean} open mostra também o painel */
export const paintTray = (host, o, url, open) =>
  dress(
    host,
    o,
    url,
    `<div class="tray">${tray(PC, o.layout, true)}</div>${open ? `<div class="popbox" inert>${popup('panel', PC)}</div>` : ''}`,
  );
/** Vidro atrás dos aplicativos da barra. */
export const paintApps = (host, o, url) => dress(host, o, url, `<div class="glass">${glassLayers}</div>`);
/** Aviso que aparece ao apertar volume ou brilho. */
export const paintNotice = (host, o, url) =>
  dress(
    host,
    o,
    url,
    `<div class="glass pill">${glassLayers}<div class="line">${icon('sound')}<i class="rail"><b></b></i><span>45</span></div></div>`,
  );

const drawn = id => icon(id, '', TOOL_ART[id]);
const wheel = (items, x, on, [title, note, tag]) =>
  `<div class="wheel" style="left:${x}px">${items
    .map((t, i) => {
      const [dx, dy] = placeOf(i, items.length);
      return `<div class="glass drop${i === on ? ' on' : ''}" style="left:${dx - 45}px;top:${dy - 45}px">${glassLayers}<span>${t[1] ? drawn(t[1]) + `<small>${t[0]}</small>` : `<b>${t[0]}</b>`}</span></div>`;
    })
    .join(
      '',
    )}<div class="glass hub">${glassLayers}<span><b>${title}</b><small>${note}</small><small><b>${tag}</b></small></span></div></div>`;
/** As roletas ligadas, com uma escolha de exemplo em cada. */
export const paintWheels = (host, o, url, convert, tools) =>
  dress(
    host,
    o,
    url,
    (convert ? wheel(FORMATS, tools ? 660 : 960, 1, ['WebM', 'Leve, para sites', 'Quase sem perda']) : '') +
      (tools ? wheel(TOOLS, convert ? 1260 : 960, 2, ['Capturar', 'Foto de uma área', '']) : ''),
  );

/** Amostra de um desenho de ícones: rede, som e bateria. */
export const iconArt = style =>
  `<span class="trayart" aria-hidden="true"><span class="style" data-icons="${style}">${icon('wifi')}${icon('sound')}${battery(60)}</span></span>`;
/** Amostra pequena de cada vidro, para os botões de escolha. */
export const trayArt = l => {
  const [a, b, c] = M.palette(l, l.color);
  return `<svg class="mini" viewBox="0 0 64 28" aria-hidden="true"><defs><linearGradient id="fundo-${l.id}"><stop stop-color="#7b2cbf"/><stop offset=".55" stop-color="#ff6b00"/><stop offset="1" stop-color="#00f5d4"/></linearGradient></defs><rect width="64" height="28" rx="6" fill="url(#fundo-${l.id})"/><rect x="5" y="6" width="54" height="16" rx="8" fill="rgb(${l.tint})" fill-opacity="${Math.max(l.alpha, 0.55)}" stroke="#fff" stroke-opacity=".7"/>${[a, b, c].map((t, i) => `<circle cx="${14 + i * 9}" cy="14" r="2.600" fill="${t}"/>`).join('')}<path d="M42 12h11M44 16h9" stroke="${l.ink}" stroke-width="2" stroke-linecap="round"/></svg>`;
};
