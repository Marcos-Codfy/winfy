// Traduz a aparência escolhida para o arquivo que a bandeja do Windows lê: uma opção por linha, "nome=valor".
import { resolve, palette, onColors, tileLift, isLight, toneOf } from './model.js';
import { ART } from './icons.js';
import { TOOL_ART } from '../wheel/icons.js';

// Filete em volta do vidro, em AARRGGBB, na mesma ordem do degradê de tray.css.
const RIMS = {
  branco: ['d9ffffff', '26ffffff', '80ffffff', '26ffffff', 'd9ffffff'],
  eclipse: ['ffffe9c9', '66ff8a2a', 'ffff9a52', '66ff8a2a', 'ffffe9c9'],
  prisma: ['ffffffff', 'ff00f5d4', 'ff7b9bff', 'ffc79bf2', 'ffff9a52', 'ffccff00', 'ffffffff'],
};
/** Luz por dentro da borda: cor, largura e força. */
const GLOWS = { eclipse: 'ff8a2a|9|.5' };
const hex = c => c.replace('#', ''),
  ofRgb = c => c.map(v => v.toString(16).padStart(2, '0')).join('');

/** @param {{look: string, icons: string, color: string, layout: string, own?: object}} o */
export function trayFile(o) {
  const { icons, layout } = o,
    { look, color } = resolve(o),
    tones = palette(look, color),
    on = tones.map((_, i) => onColors(look, color, i));
  const lines = {
    tint: ofRgb(look.tint),
    ink: hex(look.ink),
    onink: hex(on[0][1]),
    alpha: look.alpha,
    blur: look.blur,
    lens: look.lens,
    split: look.split,
    lift: tileLift(look),
    tones: tones.map(hex),
    on: on.map(c => hex(c[0])),
    rim: RIMS[look.rim],
    rimwidth: look.rim === 'branco' ? 1 : 1.5,
    ...(GLOWS[look.rim] && { glow: GLOWS[look.rim] }),
    light: isLight(look) ? 1 : 0,
    layout,
    icons,
    protect: 1,
  };
  for (const name in ART)
    lines['icon.' + name] = [toneOf(name), name === 'battery' ? 30 : 24, ...ART[name].map(p => p.join(','))].join('|');
  return Object.entries(lines)
    .map(([k, v]) => `${k}=${v}`)
    .join('\n');
}

/** Arquivo das roletas: a mesma aparência, os ícones das ferramentas e o que está ligado.
 * @param {{convert: boolean, tools: boolean, key: string, shortcut: string, editors: boolean}} w */
export function wheelFile(o, w) {
  const art = Object.entries(TOOL_ART).map(([name, parts]) => `icon.${name}=${toneOf(name)}|24|${parts.map(p => p.join(',')).join('|')}`);
  return [
    trayFile(o),
    ...art,
    `wheel.convert=${+w.convert}`,
    `wheel.tools=${+w.tools}`,
    `wheel.key=${w.key}`,
    `wheel.shortcut=${w.shortcut}`,
    `wheel.editors=${+w.editors}`,
  ].join('\n');
}
