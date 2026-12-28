// Ícones do tema em três estilos, desenhados numa grade de 48x48.
import { BRAND } from '../model/wallpapers.js';
const BACK = 'M5 14 q0-3.5 3.5-3.5 h9 q1.6 0 2.6 1.2 l2.6 3 h17.3 q3 0 3 3 v18.8 q0 3.5-3.5 3.5 H8.5 q-3.5 0-3.5-3.5Z';
const FRONT = 'M5 20.5 h38 v16 q0 3.5-3.5 3.5 H8.5 q-3.5 0-3.5-3.5Z';
export const DOC = 'M13 5 h15 l9 9 v25.5 q0 3.5-3.5 3.5 H13 q-3 0-3-3.5 V8.5 q0-3.5 3-3.5Z';
export const TILE = 'M13 5 h22 q8 0 8 8 v22 q0 8-8 8 H13 q-8 0-8-8 V13 q0-8 8-8Z';
const BIN = 'M9 13 h30 l-3 27 q-.4 3-3.4 3 H15.4 q-3 0-3.4-3Z';
const G = {
  code: ['M20 25 l-5 5 5 5 M28 25 l5 5 -5 5', 0],
  image: ['M14 35 l7-8 5 5 3-3 5 6', 0],
  video: ['M20.5 25 l8.5 5 -8.5 5Z', 1],
  game: ['M16 30 h7 M19.5 26.5 v7 M29 28 h.1 M32.5 32 h.1', 0],
  data: ['M16 26 h16 M16 30.5 h16 M16 35 h10', 0],
  text: ['M16 21 h15 M16 27 h15 M16 33 h10', 0],
  gem: ['M24 12 l9 9 -4 14 -9 1 -5-9 3-10Z M24 12 l1 12 4 11 M25 24 l-10 3', 0],
  tileCode: ['M19 16 l-8 8 8 8 M29 16 l8 8 -8 8', 0],
  box: ['M12 27 h24 q-1 9-11 9 -11 0-13-9Z M16 22 h4 M22 22 h4 M22 17 h4 M28 22 h4', 0],
  arrow: ['M15 13 l18 7 -8 3.4 -3.4 8Z', 1],
  recycle: ['M19 21 l1.4 15 M24 21 v15 M29 21 l-1.4 15 M7 13 h34 M19 9 h10', 0],
  home: ['M11 24 L24 12 L37 24 M15.5 21 v15 h17 v-15', 0],
  photo: ['M11 14 h26 v20 H11Z M12 32 l8-8 5 5 4-4 7 7', 0],
  pc: ['M10 12 h28 v18 H10Z M17 37 h14 M24 30 v7', 0],
  desk: ['M10 12 h28 v23 H10Z M10 29 h28', 0],
  user: ['M24 11 a6 6 0 1 0 .01 0 M12 37 q1-11 12-11 11 0 12 11', 0],
  sliders: ['M11 16 h26 M11 24 h26 M11 32 h26 M31 13 v6 M17 21 v6 M27 29 v6', 0],
  disk: ['M9 17 h30 v14 H9Z M15 24 h9 M33 24 h.1', 0],
  down: ['M24 10 v18 M15 20 l9 9 9-9 M13 37 h22', 0],
  lines: ['M14 14 h20 M14 21 h20 M14 28 h20 M14 35 h12', 0],
  music: ['M20 33 V15 l15-3 v17 M20 33 a4 3.5 0 1 1-.01-1 M35 29 a4 3.5 0 1 1-.01-1', 0],
  star: ['M24 10 l4.3 9 9.700 1.200 -7 6.800 1.800 9.700 -8.800-4.800 -8.800 4.800 1.800-9.700 -7-6.800 9.700-1.200Z', 1],
  link: ['M21 27 q-4-4 0-8 l5-5 q4-3.5 8 0 3.5 4 0 8 l-3 3 M27 21 q4 4 0 8 l-5 5 q-4 3.5-8 0 -3.5-4 0-8 l3-3', 0],
  pad: ['M12 24 h11 M17.5 18.5 v11 M30 21 h.1 M35 27 h.1', 0],
  search: ['M21 12 a9.5 9.5 0 1 0 .01 0 M28 29 l8 8', 0],
  play: ['M19 15 l15 9 -15 9Z', 1],
  check: ['M14 25 l7 7 13-15', 0],
  globe: ['M24 11 a13 13 0 1 0 .01 0 M11 24 h26 M24 11 q-9 13 0 26 M24 11 q9 13 0 26', 0],
  prompt: ['M13 17 l7 7 -7 7 M24 32 h11', 0],
};
const SHAPE = { folder: [BACK, FRONT], doc: [DOC], tile: [TILE], bin: [BIN], binfull: [BIN + ' M14 13 l3-8 8 3 6-3 3 8Z'] };
export const ICON_STYLES = [
  ['cubo', 'Blocos 3D'],
  ['neon', 'Neon'],
  ['solido', 'Sólido'],
  ['original', 'Originais'],
];

// Botão Iniciar: as quatro janelas do Windows nas cores do cubo.
export function startIcon(style, px = 48) {
  const id = 's' + n++,
    neon = style === 'neon',
    colors = [BRAND.tangerine, BRAND.cyan, BRAND.yellow, '#9D4EDD'];
  const panes = [
    [12, 12],
    [25, 12],
    [12, 25],
    [25, 25],
  ]
    .map(
      ([x, y], i) =>
        `<rect x="${x}" y="${y}" width="11" height="11" rx="2" fill="${neon ? 'none' : colors[i]}" stroke="${colors[i]}" stroke-width="${neon ? 1.8 : 0}"/>`,
    )
    .join('');
  const depth =
    style === 'cubo' ? [4, 3, 2, 1].map(i => `<path d="${TILE}" transform="translate(${i} ${i * 0.75})" fill="#4a1a75"/>`).join('') : '';
  return `<svg width="${px}" height="${px}" viewBox="0 0 48 48" aria-hidden="true"><defs><linearGradient id="${id}" x1="0" y1="0" x2="48" y2="48" gradientUnits="userSpaceOnUse"><stop stop-color="${BRAND.violet}"/><stop offset="1" stop-color="${BRAND.cyan}"/></linearGradient></defs>${depth}<path d="${TILE}" fill="${neon ? '#0d0a14' : BRAND.space}"/>${panes}<path d="${TILE}" fill="none" stroke="${neon ? `url(#${id})` : '#fff'}" stroke-width="${neon ? 2.2 : 1.3}" ${neon ? '' : 'opacity=".28"'}/></svg>`;
}

let n = 0;
export function icon(style, shape, glyph, color, px = 48) {
  // Na prévia dos ícones originais, a pasta amarela do Windows.
  if (style === 'original')
    [style, glyph, color] = ['solido', shape === 'folder' ? null : glyph, shape === 'folder' ? '#FFC83D' : '#C9D3DC'];
  const id = 'i' + n++,
    [d, solid] = glyph ? G[glyph] : ['', 0],
    parts = SHAPE[shape],
    main = parts.at(-1);
  const mark = (c, w) =>
    `<path d="${d}" fill="${solid ? c : 'none'}" stroke="${c}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round"/>`;
  const light = [BRAND.cyan, BRAND.yellow, BRAND.paper].includes(color),
    ink = light ? BRAND.space : '#fff';
  let body;
  if (style === 'neon') {
    body =
      `<defs><linearGradient id="${id}" x1="0" y1="0" x2="48" y2="48" gradientUnits="userSpaceOnUse"><stop stop-color="${color}"/><stop offset="1" stop-color="${color === BRAND.cyan ? BRAND.violet : BRAND.cyan}"/></linearGradient></defs>` +
      `<path d="${parts[0]}" fill="none" stroke="url(#${id})" stroke-width="5.5" opacity=".28"/>` +
      parts.map(p => `<path d="${p}" fill="#0d0a14" stroke="url(#${id})" stroke-width="2.2" stroke-linejoin="round"/>`).join('') +
      mark(`url(#${id})`, 2.4);
  } else if (style === 'cubo') {
    // Extrusão isométrica: camadas escuras atrás e a face na frente.
    const depth = [6, 5, 4, 3, 2, 1]
      .map(
        i =>
          `<path d="${parts[0]}" transform="translate(${i} ${i * 0.75})" fill="${color}"/><path d="${parts[0]}" transform="translate(${i} ${i * 0.75})" fill="#120924" opacity=".58"/>`,
      )
      .join('');
    body = `<g transform="translate(1.5 1) scale(.87)">${depth}<path d="${parts[0]}" fill="${color}"/>${parts[1] ? `<path d="${parts[0]}" fill="#000" opacity=".28"/><path d="${parts[1]}" fill="${color}"/><path d="M5 20.5 h38 v2.6 H5Z" fill="#fff" opacity=".4"/>` : `<path d="${parts[0]}" fill="none" stroke="#fff" stroke-width="1.6" opacity=".35"/>`}${mark(ink, 3)}</g>`;
  } else {
    body =
      `<path d="${parts[0]}" fill="${color}"/>${parts[1] ? `<path d="${parts[0]}" fill="#000" opacity=".3"/><path d="${main}" fill="${color}"/>` : ''}<path d="${main}" fill="url(#${id})"/>` +
      `<defs><linearGradient id="${id}" x1="0" y1="0" x2="0" y2="1"><stop stop-color="#fff" stop-opacity=".28"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient></defs>${mark(ink, 2.6)}`;
  }
  return `<svg width="${px}" height="${px}" viewBox="0 0 48 48" aria-hidden="true">${body}</svg>`;
}
