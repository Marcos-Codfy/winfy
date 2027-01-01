import { toneOf } from './model.js';
// VIEW: ícones em grade 24x24. "a" são formas que podem ser preenchidas; "l", só traço; "i", detalhe interno, vazado no estilo Cheio;
// "f", sombra que só aparece em Dois tons; "r", recipiente, como o corpo da bateria. O segundo valor é o papel da parte na animação.
// Grossura e preenchimento de cada desenho ficam em tray.css e em IconStyle.cs.
const a = (d, c = '') => [['a', c, d]],
  l = (d, c = '') => [['l', c, d]],
  i = (d, c = '') => [['i', c, d]],
  f = (d, c = '') => [['f', c, d]],
  r = (d, c = '') => [['r', c, d]],
  join = (...x) => x.flat();
export const ART = {
  chevron: join(l('M6 14.500l6-6 6 6', 'move')),
  wifi: join(
    f('M12 19.500L2.600 8.200a13.300 13.300 0 0 1 18.800 0z', 'fan'),
    a('M12 17.600a1.200 1.200 0 1 0 0 2.400 1.200 1.200 0 0 0 0-2.400z', 'dot'),
    l('M8.600 14.800a4.800 4.800 0 0 1 6.800 0', 'w1'),
    l('M5.600 11.500a9 9 0 0 1 12.800 0', 'w2'),
    l('M2.600 8.200a13.300 13.300 0 0 1 18.800 0', 'w3'),
  ),
  bluetooth: join(l('M7 7.500l10 9-5 4.500V3l5 4.500-10 9')),
  sound: join(
    a('M3.500 9.500h3.500l5-4.500v14l-5-4.500H3.500z', 'horn'),
    l('M15.500 9.300a4 4 0 0 1 0 5.400', 'w1'),
    l('M18.300 6.500a8 8 0 0 1 0 11', 'w2'),
    l('M16 9.500l5 5M21 9.500l-5 5', 'mute'),
  ),
  sun: join(
    a('M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8z'),
    l(
      'M12 2.500v2M12 19.500v2M2.500 12h2M19.500 12h2M5.300 5.300l1.400 1.400M17.300 17.300l1.400 1.400M5.300 18.700l1.400-1.400M17.300 6.700l1.400-1.400',
      'move',
    ),
  ),
  moon: join(a('M20 14.500A8.500 8.500 0 0 1 9.500 4a8.500 8.500 0 1 0 10.500 10.500z', 'move')),
  plane: join(a('M21 3L3 10.500l6.500 3L12.500 20z', 'move'), i('M21 3L9.500 13.500', 'move')),
  night: join(a('M12 4a8 8 0 1 0 0 16z', 'move'), l('M12 4a8 8 0 0 1 0 16')),
  leaf: join(a('M5 19C3 10 10 4 20 4c0 10-6 17-13.500 14', 'move'), i('M5 20c2-5 5-8 9-10', 'move')),
  camera: join(a('M4 8h3.500L9 5.500h6L16.500 8H20v11H4z'), i('M12 10.500a3 3 0 1 0 0 6 3 3 0 0 0 0-6z', 'move')),
  tasks: join(a('M3 4h18v16H3z'), i('M6.500 12.500h2.500l2-4.500 3 8 1.700-3.500h1.800', 'move')),
  timer: join(a('M12 6a7.500 7.500 0 1 0 0 15 7.500 7.500 0 0 0 0-15z'), l('M9.500 2.500h5'), i('M12 9.500v4', 'move')),
  cog: join(
    a(
      'M10.16 5.35L10.45 2.73L13.55 2.73L13.84 5.35L15.40 5.99L17.46 4.35L19.65 6.54L18.01 8.60L18.65 10.16L21.27 10.45L21.27 13.55L18.65 13.84L18.01 15.40L19.65 17.46L17.46 19.65L15.40 18.01L13.84 18.65L13.55 21.27L10.45 21.27L10.16 18.65L8.60 18.01L6.54 19.65L4.35 17.46L5.99 15.40L5.35 13.84L2.73 13.55L2.73 10.45L5.35 10.16L5.99 8.60L4.35 6.54L6.54 4.35L8.60 5.99z',
      'move',
    ),
    i('M12 9a3 3 0 1 0 0 6 3 3 0 0 0 0-6z', 'move'),
  ),
  play: join(a('M8 5.500l11 6.500-11 6.500z')),
  pause: join(a('M7 5h3.500v14H7z'), a('M13.500 5H17v14h-3.500z')),
  next: join(a('M5 6l9 6-9 6z'), l('M18 6v12')),
  prev: join(a('M19 6l-9 6 9 6z'), l('M6 6v12')),
  cloud: join(a('M7 18a4.500 4.500 0 0 1 0-9 6 6 0 0 1 11.500 1.500A3.800 3.800 0 0 1 18 18z')),
  box: join(a('M12 3l8 4.500v9L12 21l-8-4.500v-9z'), i('M4 7.500l8 4.500 8-4.500M12 12v9')),
  shield: join(a('M12 3l8 3v6c0 5-4 8-8 9-4-1-8-4-8-9V6z'), i('M9 12l2 2 4-4')),
  mic: join(a('M12 3a3 3 0 0 1 3 3v5a3 3 0 0 1-6 0V6a3 3 0 0 1 3-3z'), l('M6 11a6 6 0 0 0 12 0M12 17v4')),
  bell: join(a('M6 16v-5a6 6 0 0 1 12 0v5l2 2H4z'), l('M10.500 21h3')),
  sync: join(l('M20 11a8 8 0 0 0-14.500-3.500M4 4v4h4M4 13a8 8 0 0 0 14.500 3.500M20 20v-4h-4', 'move')),
  project: join(a('M3 4.500h13V14H3z'), l('M9.500 14v4.500M6 18.500h5'), a('M14 9.500h7v10h-7z', 'move')),
  loud: join(a('M3.500 9.500h3.500l5-4.500v14l-5-4.500H3.500z', 'horn'), l('M15.500 9.300a4 4 0 0 1 0 5.400M18.300 6.500a8 8 0 0 1 0 11')),
  screen: join(a('M3 5h18v11H3z', 'move'), l('M12 16v4M8.500 20h7')),
  clone: join(a('M3 4h12v9H3z'), a('M9 11h12v9H9z', 'move')),
  second: join(l('M3 5h7v6H3z'), a('M9 9.500h12v8H9z', 'move'), l('M15 17.500v3M12 20.500h6')),
  music: join(
    a('M8 15.500a2.500 2.500 0 1 0 0 5 2.500 2.500 0 0 0 0-5z', 'move'),
    l('M10.500 18V5l8-1.500v11.500'),
    a('M16 12.500a2.500 2.500 0 1 0 0 5 2.500 2.500 0 0 0 0-5z', 'move'),
  ),
  back: l('M14.500 5.500L8 12l6.500 6.500', 'move'),
  forward: l('M9.500 5.500L16 12l-6.500 6.500', 'move'),
  lock: join(a('M6 11h12v9H6z'), l('M8.500 11V8a3.500 3.500 0 0 1 7 0v3')),
  check: l('M5 12.500l4.500 4.500L19 7.500'),
  plus: l('M12 5v14M5 12h14', 'move'),
  eye: join(
    l(
      'M2.500 12C5 7.500 8.300 5.500 12 5.500C15.700 5.500 19 7.500 21.500 12C19 16.500 15.700 18.500 12 18.500C8.300 18.500 5 16.500 2.500 12z',
    ),
    a('M12 9a3 3 0 1 0 0 6 3 3 0 0 0 0-6z'),
  ),
  eyeoff: l(
    'M2.500 12C5 7.500 8.300 5.500 12 5.500C15.700 5.500 19 7.500 21.500 12C19 16.500 15.700 18.500 12 18.500C8.300 18.500 5 16.500 2.500 12zM4 20L20 4',
  ),
  headset: join(l('M4.500 15v-3a7.500 7.500 0 0 1 15 0v3'), a('M3 14h4v6H5a2 2 0 0 1-2-2z'), a('M17 14h4v4a2 2 0 0 1-2 2h-2z')),
  mouse: join(a('M12 3a6 6 0 0 1 6 6v6a6 6 0 0 1-12 0V9a6 6 0 0 1 6-6z'), i('M12 7v3', 'move')),
  keyboard: join(a('M2.500 6.500h19v11h-19z'), i('M6.500 10.500h.01M10 10.500h.01M14 10.500h.01M17.500 10.500h.01M8 14h8')),
  phone: join(a('M7 2.500h10v19H7z'), i('M11 18.500h2')),
  speaker: join(a('M6 2.500h12v19H6z'), i('M12 11a3.500 3.500 0 1 0 0 7 3.500 3.500 0 0 0 0-7zM12 6.500h.01')),
  tune: join(
    l('M4 8h8M20 8h.01M4 16h.01M12 16h8'),
    a('M16 5.800a2.200 2.200 0 1 0 0 4.400 2.200 2.200 0 0 0 0-4.400z', 'a'),
    a('M8 13.800a2.200 2.200 0 1 0 0 4.400 2.200 2.200 0 0 0 0-4.400z', 'b'),
  ),
  battery: join(
    r(
      'M4.500 6.500h18a2.500 2.500 0 0 1 2.500 2.500v6a2.500 2.500 0 0 1-2.500 2.500h-18A2.500 2.500 0 0 1 2 15V9a2.500 2.500 0 0 1 2.500-2.500z',
    ),
    l('M28 10.500v3'),
  ),
};
const paths = parts => parts.map(([k, role, d]) => `<path class="${k} ${role}" d="${d}"/>`).join('');
export const icon = (name, extra = '', parts = ART[name]) =>
  `<svg class="ic ic-${name} t${toneOf(name)} ${extra}" viewBox="0 0 24 24" aria-hidden="true">${paths(parts)}</svg>`;
export const battery = pct =>
  `<svg class="ic ic-battery t2" viewBox="0 0 30 24" aria-hidden="true">${paths(ART.battery)}<rect class="juice" style="--p:${pct / 100}"/></svg>`;
