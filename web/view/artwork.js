// Ícones do tema desenhados conforme a combinação "c".
import { BRAND } from '../model/wallpapers.js';
import { ICON_STYLES, icon, startIcon } from '../art/icons.js';
import { appIcon, fileIcon } from '../art/logos.js';
import { KINDS, PLACES, hasIcons, isLight } from '../model/theme.js';

const style = c => ICON_STYLES[c.i][0];
export const folderIcon = (kind, px, c) => icon(style(c), 'folder', KINDS[kind][1], KINDS[kind][2], px);
export const placeIcon = (key, px, c) => icon(style(c), 'tile', PLACES[key][1], PLACES[key][2], px);
// O Explorador é laranja para se destacar das pastas violetas e da barra escura.
export const explorerIcon = (px, c) => icon(style(c), 'folder', null, BRAND.tangerine, px);
export const binIcon = (full, px, c) =>
  icon(style(c), full ? 'binfull' : 'bin', 'recycle', full ? BRAND.yellow : isLight(c) ? BRAND.indigo : BRAND.paper, px);
export const startButton = (c, px) =>
  c.start && hasIcons(c)
    ? startIcon(style(c), px)
    : `<svg width="${px * 0.65}" height="${px * 0.65}" viewBox="0 0 26 26" aria-hidden="true"><path fill="#4cc2ff" d="M2 2h10.3v10.3H2zM13.7 2H24v10.3H13.7zM2 13.7h10.3V24H2zM13.700 13.700H24V24H13.700z"/></svg>`;
const picture = (src, px) => `<img alt="" width="${px}" height="${px}" src="${src}" style="object-fit:contain">`;
/** Ícone de um item da área de trabalho ou da barra. */
export function itemIcon(f, px, c, vm) {
  const app = f.app && vm.apps.get(f.app),
    type = f.type && vm.types.get(f.type),
    themed = c.apps && hasIcons(c);
  if (f.app === 'pasta') return folderIcon('pasta', px, c);
  if (f.app === 'explorador') return explorerIcon(px, c);
  if (app) return themed ? appIcon(style(c), app.logo, px) : picture(app.logo.src, px);
  if (type) return fileIcon(themed ? style(c) : 'solido', type.look, px);
  return f.icon ? picture(f.icon, px) : '';
}
