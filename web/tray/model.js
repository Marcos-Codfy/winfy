// MODEL: materiais, opções e a conta de contraste. Não conhece a tela.
export const LOOKS = [
  {
    id: 'cristal',
    name: 'Cristal',
    note: 'Transparente, texto branco',
    tint: [18, 9, 36],
    alpha: 0.34,
    blur: 1.5,
    lens: 26,
    split: 0,
    rim: 'branco',
    ink: '#ffffff',
    icons: 'duplo',
    color: 'codfy',
  },
  {
    id: 'fosco',
    name: 'Fosco',
    note: 'Glassmorfismo, bem suave',
    tint: [46, 30, 78],
    alpha: 0.46,
    blur: 16,
    lens: 10,
    split: 0,
    rim: 'branco',
    ink: '#ffffff',
    icons: 'cheio',
    color: 'codfy',
  },
  {
    id: 'eclipse',
    name: 'Eclipse',
    note: 'Escuro, com a borda acesa em laranja',
    tint: [14, 6, 12],
    alpha: 0.6,
    blur: 5,
    lens: 24,
    split: 0,
    rim: 'eclipse',
    ink: '#fff1de',
    icons: 'duplo',
    color: 'branco',
    lit: ['#ff9a52', '#1a0a06'],
  },
  {
    id: 'prisma',
    name: 'Prisma',
    note: 'Borda que separa as cores',
    tint: [18, 9, 36],
    alpha: 0.38,
    blur: 2,
    lens: 24,
    split: 2,
    rim: 'prisma',
    ink: '#ffffff',
    icons: 'duplo',
    color: 'degrade',
  },
  {
    id: 'onix',
    name: 'Ônix',
    note: 'Escuro, o mais fácil de ler',
    tint: [13, 10, 20],
    alpha: 0.78,
    blur: 10,
    lens: 16,
    split: 0,
    rim: 'branco',
    ink: '#f4f3ef',
    icons: 'duplo',
    color: 'ciano',
  },
  {
    id: 'leite',
    name: 'Leite',
    note: 'Claro, texto escuro',
    tint: [250, 248, 253],
    alpha: 0.62,
    blur: 12,
    lens: 16,
    split: 0,
    rim: 'branco',
    ink: '#120924',
    icons: 'duplo',
    color: 'codfy',
  },
  {
    id: 'basico',
    name: 'Básico',
    note: 'Transparente, tudo em branco',
    tint: [18, 9, 36],
    alpha: 0.2,
    blur: 1,
    lens: 26,
    split: 0,
    rim: 'branco',
    ink: '#ffffff',
    icons: 'cheio',
    color: 'branco',
  },
];
export const ICONS = [
  ['linha', 'Linha', 'Traço fino'],
  ['cheio', 'Cheio', 'Formas sólidas'],
  ['duplo', 'Dois tons', 'Miolo mais claro'],
];
export const COLORS = [
  ['branco', 'Neutro'],
  ['codfy', 'Codfy'],
  ['ciano', 'Ciano'],
  ['degrade', 'Degradê'],
];
export const LAYOUTS = [
  ['ilha', 'Ilha única'],
  ['gotas', 'Gotas separadas'],
];
export const BACKS = [
  ['assinatura', 'Assinatura'],
  ['neon', 'Neon'],
  ['pixel', 'Pixel'],
  ['claro', 'Claro'],
  ['branco', 'Branco puro'],
];
/** Parte do fundo que fica no canto da prévia: [x, y] da tela, de 0 a 1. */
export const CORNERS = { cubo: [0.68, 0.75], real: [1, 1] };
export const PLACES = [
  ['cubo', 'Cubo atrás do vidro'],
  ['real', 'Canto real da tela'],
];
export const SIZES = [
  [1, 'Real'],
  [1.6, 'Ampliado'],
];
export const lookOf = id => LOOKS.find(l => l.id === id);

// ---- contraste (WCAG) ----
const line = v => ((v /= 255) <= 0.04045 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4);
export const luminance = ([r, g, b]) => 0.2126 * line(r) + 0.7152 * line(g) + 0.0722 * line(b);
export const rgb = hex => [1, 3, 5].map(i => parseInt(hex.slice(i, i + 2), 16));
export const over = (top, alpha, under) => under.map((v, i) => top[i] * alpha + v * (1 - alpha));
export const ratio = (a, b) => {
  const [x, y] = [luminance(a), luminance(b)].sort((m, n) => n - m);
  return (x + 0.05) / (y + 0.05);
};
/** Quatro tons por paleta: [ciano, laranja, limão, violeta], para vidro escuro e para vidro claro. */
const PALETTES = {
  branco: { dark: null, light: null },
  codfy: { dark: ['#00f5d4', '#ff9838', '#ccff00', '#cf9bff'], light: ['#006b5e', '#a33a00', '#4c6000', '#6a1fb0'] },
  ciano: { dark: ['#00f5d4', '#00f5d4', '#00f5d4', '#00f5d4'], light: ['#006b5e', '#006b5e', '#006b5e', '#006b5e'] },
  degrade: { dark: ['#cf9bff', '#ff9838', '#ff9838', '#cf9bff'], light: ['#6a1fb0', '#a33a00', '#a33a00', '#6a1fb0'] },
};
/** Tom de cada ícone. O mesmo ícone tem sempre a mesma cor. */
export const TONES = {
  wifi: 0,
  bluetooth: 0,
  camera: 0,
  music: 0,
  sound: 1,
  loud: 1,
  plane: 1,
  sun: 1,
  timer: 1,
  play: 1,
  pause: 1,
  battery: 2,
  night: 2,
  leaf: 2,
  bell: 2,
  chevron: 3,
  project: 3,
  tasks: 3,
  cog: 3,
  prev: 3,
  next: 3,
  headset: 0,
  mouse: 0,
  keyboard: 0,
  phone: 0,
  speaker: 1,
  tune: 1,
  lock: 3,
  check: 2,
  eye: 3,
  eyeoff: 3,
  plus: 0,
  back: 3,
  forward: 3,
};
export const toneOf = name => TONES[name] ?? 3;
/** Botão ligado: a cor do ícone vira o fundo e o desenho escurece ou clareia. */
export const onColors = (look, color, tone) =>
  color === 'branco'
    ? (look.lit ?? (isLight(look) ? ['#5f1f96', '#ffffff'] : ['#ffffff', '#5f1f96']))
    : [palette(look, color)[tone], isLight(look) ? '#ffffff' : '#120924'];
export const isLight = look => look.light ?? luminance(rgb(look.ink)) < 0.2;
/** "color" é o nome de uma paleta ou os quatro tons escolhidos pela pessoa. */
export const palette = (look, color) =>
  Array.isArray(color) ? color : PALETTES[color][isLight(look) ? 'light' : 'dark'] || Array(4).fill(look.ink);
/** Película dos botões do painel, que fica entre o vidro e o texto. */
export const tileLift = look => (isLight(look) ? 0.4 : 0.1);
const surface = (p, look, alpha, lift) => over([255, 255, 255], lift, over(look.tint, alpha, p));
/** Pior contraste de uma cor sobre os pontos do fundo, já com o vidro por cima. */
export const worst = (pixels, look, alpha, hex = look.ink, lift = 0) =>
  Math.min(21, ...pixels.map(p => ratio(rgb(hex), surface(p, look, alpha, lift))));
/** Menor película que mantém texto (4,5:1) e ícones (3:1) legíveis; nunca abaixo da escolhida. */
export function safeAlpha(pixels, look, alpha, color, lift = 0) {
  const ok = a => worst(pixels, look, a, look.ink, lift) >= 5.1 && palette(look, color).every(c => worst(pixels, look, a, c, lift) >= 3.4);
  for (let a = alpha; a < 0.96; a += 0.02) if (ok(a)) return a;
  return 0.96;
}

// ---- cores da pessoa ----
const toHex = c =>
  '#' +
  c
    .map(v =>
      Math.max(0, Math.min(255, Math.round(v)))
        .toString(16)
        .padStart(2, '0'),
    )
    .join('');
const WHITE = [255, 255, 255],
  DARK = [18, 9, 36];
/** Superfícies possíveis com a película no máximo: sobre fundo preto e branco, com e sem a camada dos botões. */
const surfaces = (tint, light) =>
  [[0, 0, 0], WHITE].flatMap(p => [0, light ? 0.4 : 0.1].map(lift => over(WHITE, lift, over(tint, 0.96, p))));
const weakest = (color, list) => Math.min(...list.map(s => ratio(color, s)));
/** Aproxima a cor de "to" só o necessário para "ok" valer. */
const nudge = (color, to, ok) => {
  for (let k = 0; k <= 1; k += 0.04) {
    const c = over(to, k, color);
    if (ok(c)) return c;
  }
  return to;
};

/**
 * Junta o vidro com as cores escolhidas. Uma cor que ficaria ilegível é clareada ou escurecida até o mínimo de leitura.
 * @param {{look:string|object,color:string,own?:{tones:string[],tint:string,ink:string}}} o
 * @returns {{look:object,color:string|string[],changed:boolean[]}} changed: quais das seis cores mudaram (quatro tons, vidro, texto)
 */
export function resolve({ look: id, color, own }) {
  const base = typeof id === 'string' ? lookOf(id) : id;
  if (!own) return { look: base, color, changed: [] };
  const wanted = own.tint ? rgb(own.tint) : base.tint,
    light = ratio(DARK, wanted) > ratio(WHITE, wanted),
    pole = light ? DARK : WHITE,
    away = light ? WHITE : [0, 0, 0];
  const tint = nudge(wanted, away, c => weakest(pole, surfaces(c, light)) >= 5.4),
    back = surfaces(tint, light),
    onInk = light ? WHITE : DARK;
  const ink = own.ink ? nudge(rgb(own.ink), pole, c => weakest(c, back) >= 5.2) : pole;
  const tones = own.tones.map(t => nudge(rgb(t), pole, c => weakest(c, back) >= 3.5 && ratio(c, onInk) >= 4.6));
  const look = { ...base, tint: tint.map(Math.round), ink: toHex(ink), light },
    all = [...tones, tint, ink].map(toHex);
  return { look, color: tones.map(toHex), changed: [...own.tones, own.tint, own.ink].map((c, i) => !!c && c.toLowerCase() !== all[i]) };
}
