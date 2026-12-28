// Leva o logo original de cada programa para o estilo do tema: recorta, descobre a cor e monta o ícone.
import { BRAND } from '../model/wallpapers.js';
import { TILE, DOC } from './icons.js';

const S = 128;
export const canvasOf = (w, h) => Object.assign(document.createElement('canvas'), { width: w, height: h });
const hex = (r, g, b) =>
  '#' +
  [r, g, b]
    .map(v =>
      Math.round(Math.max(0, Math.min(255, v)))
        .toString(16)
        .padStart(2, '0'),
    )
    .join('');
const rgb = c => [1, 3, 5].map(i => parseInt(c.slice(i, i + 2), 16));
export const mix = (a, b, k) => {
  const x = rgb(a),
    y = rgb(b);
  return hex(...x.map((v, i) => v + (y[i] - v) * k));
};
export const lum = c => {
  const [r, g, b] = rgb(c);
  return (r * 0.299 + g * 0.587 + b * 0.114) / 255;
};

/** Analisa um PNG em base64: { src, w, h, plate, color, tone }. */
export async function readLogo(base64) {
  const img = new Image();
  img.src = 'data:image/png;base64,' + base64;
  await img.decode();
  const c = canvasOf(S, S),
    ctx = c.getContext('2d', { willReadFrequently: true });
  ctx.drawImage(img, 0, 0, S, S);
  const image = ctx.getImageData(0, 0, S, S),
    d = image.data,
    a = (x, y) => d[(y * S + x) * 4 + 3];
  // Ícone antigo e pequeno vem no meio de uma moldura fina: a moldura sai.
  let ring = 0;
  for (let i = 5; i < S - 5; i++) ring += a(i, 6) + a(i, S - 7) + a(6, i) + a(S - 7, i);
  if (!ring) {
    ctx.clearRect(0, 0, S, 5);
    ctx.clearRect(0, S - 5, S, 5);
    ctx.clearRect(0, 0, 5, S);
    ctx.clearRect(S - 5, 0, 5, S);
  }
  const p = ctx.getImageData(0, 0, S, S).data;
  let x0 = S,
    y0 = S,
    x1 = 0,
    y1 = 0;
  for (let y = 0; y < S; y++)
    for (let x = 0; x < S; x++)
      if (p[(y * S + x) * 4 + 3] > 40) {
        x0 = Math.min(x0, x);
        x1 = Math.max(x1, x);
        y0 = Math.min(y0, y);
        y1 = Math.max(y1, y);
      }
  if (x1 <= x0) return null;
  const w = x1 - x0 + 1,
    h = y1 - y0 + 1;
  // Cor do logo: média das cores vivas, agrupadas por matiz; e o quanto ele preenche o quadrado.
  let solid = 0,
    light = 0,
    edge = [0, 0, 0, 0];
  const hues = {};
  for (let y = y0; y <= y1; y++)
    for (let x = x0; x <= x1; x++) {
      const i = (y * S + x) * 4,
        [r, g, b, al] = [p[i], p[i + 1], p[i + 2], p[i + 3]];
      if (al < 128) continue;
      solid++;
      light += (r * 0.299 + g * 0.587 + b * 0.114) / 255;
      if (x - x0 < 5 || x1 - x < 5 || y - y0 < 5 || y1 - y < 5) {
        edge[0] += r;
        edge[1] += g;
        edge[2] += b;
        edge[3]++;
      }
      const max = Math.max(r, g, b),
        min = Math.min(r, g, b),
        sat = max - min;
      if (sat < 45) continue;
      const hue = max === r ? ((g - b) / sat + 6) % 6 : max === g ? (b - r) / sat + 2 : (r - g) / sat + 4;
      const k = Math.floor(hue * 2),
        t = (hues[k] ??= [0, 0, 0, 0]);
      t[0] += r * sat;
      t[1] += g * sat;
      t[2] += b * sat;
      t[3] += sat;
    }
  const best = Object.values(hues).sort((m, n) => n[3] - m[3])[0],
    fill = solid / (w * h);
  const vivid = best && best[3] > solid * 6 ? hex(best[0] / best[3], best[1] / best[3], best[2] / best[3]) : null;
  const out = canvasOf(w, h);
  out.getContext('2d').drawImage(c, -x0, -y0);
  return {
    src: out.toDataURL(),
    w,
    h,
    plate: fill > 0.9 && Math.abs(w - h) < 12,
    tone: light / solid,
    color: vivid,
    edge: hex(edge[0] / edge[3], edge[1] / edge[3], edge[2] / edge[3]),
  };
}

let n = 0;
const place = (logo, cx, cy, size) => {
  const k = size / Math.max(logo.w, logo.h),
    w = logo.w * k,
    h = logo.h * k;
  return `x="${cx - w / 2}" y="${cy - h / 2}" width="${w}" height="${h}" href="${logo.src}" preserveAspectRatio="none"`;
};
const wrap = (px, body) => `<svg width="${px}" height="${px}" viewBox="0 0 48 48" aria-hidden="true">${body}</svg>`;
const ramp = (id, a, b) =>
  `<linearGradient id="${id}" x1="0" y1="0" x2="48" y2="48" gradientUnits="userSpaceOnUse"><stop stop-color="${a}"/><stop offset="1" stop-color="${b}"/></linearGradient>`;
const block = (path, side) =>
  [6, 5, 4, 3, 2, 1].map(i => `<path d="${path}" transform="translate(${i} ${i * 0.75})" fill="${side}"/>`).join('');

/** Ícone de programa: um bloco com o logo na face. */
export function appIcon(style, logo, px = 48) {
  const id = 'l' + n++,
    color = logo.color || (logo.tone > 0.6 ? BRAND.violet : '#8d84a3');
  // O fundo contrasta com o logo e puxa para a cor dele.
  const face = logo.plate ? logo.edge : logo.tone < 0.3 ? BRAND.paper : mix(BRAND.space, color, 0.2);
  const inner = logo.plate
    ? `<clipPath id="${id}c"><path d="${TILE}"/></clipPath><g clip-path="url(#${id}c)"><path d="${TILE}" fill="${face}"/><image ${place(logo, 24, 24, 40)}/></g>`
    : `<path d="${TILE}" fill="${face}"/><image ${place(logo, 24, 24, 30)}/>`;
  if (style === 'neon') {
    const flat = logo.plate
      ? inner
      : `<path d="${TILE}" fill="${logo.tone < 0.3 ? BRAND.paper : '#0d0a14'}"/><image ${place(logo, 24, 24, 28)}/>`;
    return wrap(
      px,
      `<defs>${ramp(id, color, mix(color, BRAND.cyan, 0.75))}</defs>${flat}<path d="${TILE}" fill="none" stroke="url(#${id})" stroke-width="2.4"/>`,
    );
  }
  if (style === 'solido')
    return wrap(
      px,
      `<defs><linearGradient id="${id}" x1="0" y1="0" x2="0" y2="1"><stop stop-color="#fff" stop-opacity=".2"/><stop offset=".6" stop-color="#fff" stop-opacity="0"/></linearGradient></defs>${inner}<path d="${TILE}" fill="url(#${id})"/>`,
    );
  const side = logo.plate && lum(face) < 0.8 && lum(face) > 0.2 ? mix(face, BRAND.space, 0.5) : mix(color, BRAND.space, 0.38);
  return wrap(
    px,
    `<g transform="translate(1.5 1) scale(.87)">${block(TILE, side)}${inner}<path d="${TILE}" fill="none" stroke="#fff" stroke-width="1.4" opacity=".3"/></g>`,
  );
}

/** Ícone de arquivo: folha com o logo do programa que abre (ou um símbolo) e a faixa com a extensão. */
export function fileIcon(style, { logo, mark, color, label }, px = 48) {
  const dark = style === 'neon',
    id = 'f' + n++,
    small = px < 32,
    base = color || logo?.color || BRAND.violet;
  const tint = dark && lum(base) < 0.42 ? mix(base, '#ffffff', 0.35) : base; // no Neon, cor escura some no fundo
  const sheet = dark ? '#0d0a14' : '#F7F5F1',
    ink = dark ? tint : mix(tint, BRAND.space, 0.25);
  const text = label.toUpperCase().slice(0, label.length > 5 ? 4 : 5),
    size = [0, 11, 11, 10, 8.4, 7][text.length];
  const cy = small ? 25 : 20,
    art = logo
      ? `<image ${place(logo, 24, cy, small ? 23 : 18)}/>`
      : `<g transform="translate(24 ${cy}) scale(${small ? 0.8 : 0.56}) translate(-24 -24)"><path d="${mark[0]}" fill="${mark[1] ? ink : 'none'}" stroke="${ink}" stroke-width="4.4" stroke-linecap="round" stroke-linejoin="round"/></g>`;
  const band = small
    ? `<path d="M10 36 h27 v3 q0 4-3.5 4 H13 q-3 0-3-3.5Z" fill="${tint}"/>`
    : `<path d="M10 30.5 h27 v8.500 q0 4-3.5 4 H13 q-3 0-3-3.5Z" fill="${tint}"/><text x="23.5" y="${36.9 + size * 0.35}" text-anchor="middle" font-family="Segoe UI" font-weight="800" font-size="${size}" fill="${lum(tint) > 0.6 ? BRAND.space : '#fff'}">${text}</text>`;
  const fold = `<path d="M28 5 v6 q0 3 3 3 h6Z" fill="${dark ? tint : mix(sheet, tint, 0.35)}"/>`;
  const body = `<path d="${DOC}" fill="${sheet}"/>${band}${fold}${art}`;
  if (dark)
    return wrap(
      px,
      `<defs>${ramp(id, tint, mix(tint, BRAND.cyan, 0.75))}</defs>${body}<path d="${DOC}" fill="none" stroke="url(#${id})" stroke-width="2"/>`,
    );
  if (style === 'solido') return wrap(px, body);
  return wrap(px, `<g transform="translate(.5 1) scale(.87)">${block(DOC, mix(tint, BRAND.space, 0.5))}${body}</g>`);
}
