import { ART } from '../../../../web/tray/icons.js';
// VIEW: ícones de linha, 24x24, traço 2. Os que a bandeja já tem são os mesmos dela.
const OWN = {
  ocr: 'M4 8V5a1 1 0 0 1 1-1h3M16 4h3a1 1 0 0 1 1 1v3M20 16v3a1 1 0 0 1-1 1h-3M8 20H5a1 1 0 0 1-1-1v-3M8.500 9h7M12 9v6.500',
  dropper: 'M13 7l4 4M11.500 8.500L5 15v4h4l6.500-6.500M14.500 5.500l1.300-1.300a2.400 2.400 0 0 1 3.500 0 2.400 2.400 0 0 1 0 3.500L18 9z',
  record: 'M12 3.500a8.500 8.500 0 1 0 0 17 8.500 8.500 0 0 0 0-17zM12 9a3 3 0 1 0 0 6 3 3 0 0 0 0-6z',
  clipboard: 'M8.500 5H6v15.500h12V5h-2.500M8.500 3.500h7v3.500h-7zM9 12h6M9 16h4',
  pin: 'M9 3.500h6l-.7 6 3.200 4h-11l3.200-4zM12 13.500V20.500',
  awake: 'M5 9h12v6a4.500 4.500 0 0 1-4.500 4.500h-3A4.500 4.500 0 0 1 5 15zM17 10.500h1.500a2.500 2.500 0 0 1 0 5H17M9 3v2.500M13 3v2.500',
};
const wrap = d => `<svg class="gi" viewBox="0 0 24 24" aria-hidden="true">${d}</svg>`;
export const glyph = name => wrap(OWN[name] ? `<path d="${OWN[name]}"/>` : ART[name].map(p => `<path d="${p[2]}"/>`).join(''));

const PLATE = {
  video: ['#7b2cbf', '#3d1466'],
  audio: ['#ff8a3d', '#d94f00'],
  image: ['#00c9ae', '#00796c'],
  pdf: ['#e5484d', '#9b1c22'],
  word: ['#3f7be0', '#1d469b'],
  text: ['#8b80a3', '#544a6b'],
};
const DRAW = {
  video: '<path class="w" d="M26 25l14 9-14 9z"/>',
  audio: '<path class="s" d="M18 30v8M25 24v20M32 28v12M39 21v26M46 30v8"/>',
  image: '<circle class="w" cx="24" cy="26" r="4"/><path class="w" d="M12 48l12-13 8 8 8-10 12 15z"/>',
  pdf: '<path class="s" d="M20 26h24M20 34h24M20 42h14"/>',
  word: '<path class="s" d="M18 25l5 18 9-15 9 15 5-18"/>',
  text: '<path class="s" d="M20 26h24M20 34h18M20 42h22"/>',
};
/** Miniatura do arquivo: cor por tipo e um desenho que conta o que é. */
export const plate = kind =>
  `<svg class="plate" viewBox="0 0 64 68" aria-hidden="true"><defs><linearGradient id="p-${kind}" x1="0" y1="0" x2="1" y2="1"><stop stop-color="${PLATE[kind][0]}"/><stop offset="1" stop-color="${PLATE[kind][1]}"/></linearGradient></defs><rect x="4" y="6" width="56" height="56" rx="14" fill="url(#p-${kind})"/>${DRAW[kind]}</svg>`;
