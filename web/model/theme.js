// Opções do tema do Windows e regras que não dependem da tela.
import { WALLPAPERS, BRAND } from './wallpapers.js';
import { ICON_STYLES } from '../art/icons.js';
import { LOOKS, ICONS, COLORS, LAYOUTS, rgb, palette as trayPalette } from '../tray/model.js';

const { violet: V, tangerine: T, cyan: C, yellow: Y } = BRAND;
export const ACCENTS = [
  ['Violeta', '#7B2CBF'],
  ['Tangerina', '#D95400'],
  ['Ciano', '#008F7D'],
  ['Grafite', '#3A3644'],
];
export const GLASS = [
  ['Vidro fosco', 255, 'Desfoca o que está atrás'],
  ['Translúcida', 190, 'Vidro fumê, fundo suavizado'],
  ['Transparente', 110, 'Quase só a borda do vidro'],
  ['Sólida', 255, 'Cor cheia, mais fácil de ler'],
  ['Vidro da bandeja', 150, 'O mesmo vidro da bandeja, com ícones vivos'],
]; // nome, opacidade
export const MODES = [
  ['Escuro', 'Barra e janelas escuras'],
  ['Claro', 'Barra e janelas claras'],
  ['Claro suave', 'Barra clara, janelas escuras'],
];
// Tipos de pasta: arquivo de ícone -> [rótulo, símbolo, cor].
export const KINDS = {
  pasta: ['Simples', null, V],
  codigo: ['Código', 'code', V],
  jogo: ['Jogo', 'game', T],
  video: ['Vídeo', 'video', T],
  imagem: ['Imagem', 'image', T],
  dados: ['Dados', 'data', C],
};
const GUESS = [
  ['jogo', /jogo|game/i],
  ['video', /v[ií]deo|\btv\b/i],
  ['imagem', /insta|foto|imag|jardim/i],
  ['dados', /backup|relat|docs|sistema|migra|analise|drop|copias/i],
  ['codigo', /app|lp_|projeto|claude|config|launcher|roleta|gemini|manejo|dev/i],
];
export const guessKind = name => (GUESS.find(g => g[1].test(name)) || ['pasta'])[0];
// Lugares fixos do Explorador: ícone -> [rótulo, símbolo, cor].
export const PLACES = {
  inicio: ['Início', 'home', T],
  galeria: ['Galeria', 'photo', C],
  desktop: ['Área de Trabalho', 'desk', V],
  downloads: ['Downloads', 'down', C],
  documentos: ['Documentos', 'lines', V],
  imagens: ['Imagens', 'photo', T],
  musicas: ['Músicas', 'music', C],
  videos: ['Vídeos', 'play', T],
  computador: ['Este Computador', 'pc', V],
  disco: ['Disco Local (C:)', 'disk', V],
  rede: ['Rede', 'globe', C],
  linux: ['Linux', 'prompt', Y],
  usuario: ['Usuário', 'user', T],
  painel: ['Painel de Controle', 'sliders', V],
  contatos: ['Contatos', 'user', C],
  favoritos: ['Favoritos', 'star', Y],
  links: ['Links', 'link', V],
  jogos: ['Jogos Salvos', 'pad', T],
  buscas: ['Pesquisas', 'search', C],
};

// light: 0 escuro, 1 claro, 2 barra clara com janelas escuras. svg: acabamento vetorial. apps: ícones de programas e arquivos.
const EXTRA = {
  right: 0,
  svg: 0,
  glass: 0,
  apps: 1,
  start: 1,
  islands: 0,
  tray: 0,
  trayIcons: 2,
  trayColor: 1,
  trayDrops: 0,
  trayC1: '',
  trayC2: '',
  trayC3: '',
  trayC4: '',
  trayTint: '',
  trayInk: '',
  notices: 0,
  wheelConvert: 0,
  wheelTools: 0,
  wheelGlass: LOOKS.findIndex(l => l.id === 'basico') + 1,
  wheelColor: 0,
  wheelKey: 0,
  wheelShortcut: 0,
  wheelEditors: 1,
};
export const TRAY_GLASS = 4,
  BASIC = LOOKS.findIndex(l => l.id === 'basico') + 1;
/** A última opção de cor da bandeja: quem escolhe é a pessoa. */
export const TRAY_COLORS = [...COLORS, ['minhas', 'Minhas cores']],
  OWN = TRAY_COLORS.length - 1;
const OWN_KEYS = ['trayC1', 'trayC2', 'trayC3', 'trayC4', 'trayTint', 'trayInk'];
/** Vidros da barra em ilhas, desenhados pelo Winfy: [película, desfoque, lente]. */
const SMOKE = [88, 80, 108],
  CLEAR = { 1: [0.6, 7, 12], 2: [0.05, 0, 20] };
// tray: 0 é a bandeja original; de 1 em diante, a posição em LOOKS.
export const lightOf = w => (WALLPAPERS[w].light ? 2 : 0);
const preset = (w, i, a, more) => ({ w, i, a, bar: 0, title: 0, left: 0, term: 1, ...EXTRA, light: lightOf(w), ...more });
export const defaults = () => ({
  current: preset(0, 0, 1),
  favorites: [preset(0, 0, 1), preset(1, 1, 0), preset(3, 0, 0), preset(5, 2, 0), preset(0, 0, 0, { svg: 1, glass: 2 })],
  kinds: {},
});
/** Completa combinações salvas por versões antigas. */
export const complete = c => {
  c.light ??= lightOf(c.w);
  for (const k in EXTRA) c[k] ??= EXTRA[k];
  return c;
};

/** A bandeja de vidro só existe com a barra em ilhas. */
export const hasTray = c => !!c.islands && c.tray > 0;
/** O vidro da bandeja atrás dos aplicativos também só existe em ilhas; na barra inteira ele vira Transparente. */
export const glassOf = c => (c.glass === TRAY_GLASS && !c.islands ? 2 : c.glass);
/** Aparência do vidro fora da bandeja: a mesma dela ou, com a original, o Básico. */
export const glassLook = c => trayOf(hasTray(c) ? c : { ...c, ...trayPreset(BASIC), trayDrops: 0 });
/** Vidro que o Winfy desenha atrás dos aplicativos, ou nulo quando fica o material do Windows. */
export const barLook = c => {
  const kind = glassOf(c);
  if (!c.islands) return null;
  if (kind === TRAY_GLASS) return glassLook(c);
  if (!CLEAR[kind]) return null;
  const [alpha, blur, lens] = CLEAR[kind],
    light = isLight(c),
    accent = c.bar && !light,
    tint = light ? [250, 248, 253] : accent ? rgb(ACCENTS[c.a][1]).map(v => Math.round(v * 0.72)) : kind === 1 ? SMOKE : [18, 9, 36];
  const look = { id: 'barra' + kind, tint, alpha, blur, lens, split: 0, rim: 'branco', ink: light ? '#120924' : '#ffffff' };
  return { look, icons: 'cheio', color: 'branco', layout: 'ilha' };
};
/** Opacidade da barra do Windows. A mais transparente só vale quando o papel de parede dá leitura ao relógio. */
export const barAlpha = c => {
  const alpha = GLASS[glassOf(c)][1],
    reads = isLight(c) === !!WALLPAPERS[c.w].light;
  return reads ? alpha : Math.max(alpha, 185);
};
/** Tecla que abre a conversão com um arquivo na mão, e atalho das ferramentas: [valor, nome]. */
export const WHEEL_KEYS = [
    ["'", 'Apóstrofo'],
    ['c', 'C'],
    ['q', 'Q'],
  ],
  WHEEL_SHORTCUTS = [
    ['ctrl', 'Ctrl + Espaço'],
    ['ctrlshift', 'Ctrl + Shift + Espaço'],
    ['ctrlalt', 'Ctrl + Alt + Espaço'],
  ];
export const hasWheels = c => !!(c.wheelConvert || c.wheelTools);
export const wheelLook = c => {
  const l = LOOKS[c.wheelGlass - 1];
  return { look: l.id, icons: l.icons, color: COLORS[c.wheelColor][0], layout: 'gotas' };
};
export const wheelSetup = c => ({
  convert: !!c.wheelConvert,
  tools: !!c.wheelTools,
  key: WHEEL_KEYS[c.wheelKey][0],
  shortcut: WHEEL_SHORTCUTS[c.wheelShortcut][0],
  editors: !!c.wheelEditors,
});
/** Cores iniciais de Minhas cores: as que o vidro já usa. */
export const trayOwn = tray => {
  const l = LOOKS[tray - 1],
    p = trayPalette(l, l.color === 'branco' ? 'codfy' : l.color);
  return { trayColor: OWN, trayC1: p[0], trayC2: p[1], trayC3: p[2], trayC4: p[3], trayTint: '', trayInk: '' };
};
const ownOf = c =>
  c.trayColor === OWN && c.trayC1 ? { tones: [c.trayC1, c.trayC2, c.trayC3, c.trayC4], tint: c.trayTint, ink: c.trayInk } : undefined;
export const trayOf = c => ({
  look: LOOKS[c.tray - 1].id,
  icons: ICONS[c.trayIcons][0],
  color: c.trayColor === OWN ? LOOKS[c.tray - 1].color : COLORS[c.trayColor][0],
  own: ownOf(c),
  layout: LAYOUTS[c.trayDrops][0],
});
/** Cada vidro já vem com os ícones e as cores que combinam com ele. */
export const trayPreset = tray => {
  const l = LOOKS[tray - 1];
  return l ? { tray, trayIcons: ICONS.findIndex(x => x[0] === l.icons), trayColor: COLORS.findIndex(x => x[0] === l.color) } : { tray };
};

export const isLight = c => c.light > 0;
export const hasIcons = c => ICON_STYLES[c.i][0] !== 'original';
const yes = v => (v ? 'do tema' : 'original');
// Nome e valor legível de cada opção, para dizer o que mudou.
const FIELDS = {
  w: ['Papel de parede', c => WALLPAPERS[c.w].name],
  svg: ['Acabamento', c => (c.svg ? 'vetor' : '3D')],
  right: ['Posição da arte', c => (c.right ? 'direita' : 'centro')],
  i: ['Estilo dos ícones', c => ICON_STYLES[c.i][1]],
  apps: ['Ícones de programas', c => yes(c.apps)],
  start: ['Botão Iniciar', c => yes(c.start)],
  islands: ['Formato da barra', c => (c.islands ? 'ilhas' : 'inteira')],
  glass: ['Material da barra', c => GLASS[glassOf(c)][0].toLowerCase()],
  bar: ['Cor da barra', c => (c.bar ? 'destaque' : 'neutra')],
  left: ['Posição da barra', c => (c.left ? 'esquerda' : 'centro')],
  tray: ['Bandeja', c => (c.tray ? LOOKS[c.tray - 1].name : 'original')],
  trayIcons: ['Ícones da bandeja', c => ICONS[c.trayIcons][1].toLowerCase()],
  trayColor: ['Cor da bandeja', c => TRAY_COLORS[c.trayColor][1].toLowerCase()],
  trayOwn: ['Cores escolhidas', () => 'novas'],
  trayDrops: ['Formato da bandeja', c => LAYOUTS[c.trayDrops][1].toLowerCase()],
  notices: ['Avisos de volume e brilho', c => (c.notices ? 'de vidro' : 'do Windows')],
  wheelConvert: ['Roleta de conversão', c => (c.wheelConvert ? 'ligada' : 'desligada')],
  wheelTools: ['Roleta de ferramentas', c => (c.wheelTools ? 'ligada' : 'desligada')],
  wheelGlass: ['Vidro das roletas', c => LOOKS[c.wheelGlass - 1].name],
  wheelColor: ['Cor das roletas', c => COLORS[c.wheelColor][1].toLowerCase()],
  wheelKey: ['Tecla da conversão', c => WHEEL_KEYS[c.wheelKey][1].toLowerCase()],
  wheelShortcut: ['Atalho das ferramentas', c => WHEEL_SHORTCUTS[c.wheelShortcut][1]],
  wheelEditors: ['Ferramentas nos editores de código', c => (c.wheelEditors ? 'ligadas' : 'desligadas')],
  light: ['Modo', c => MODES[c.light][0].toLowerCase()],
  a: ['Cor de destaque', c => ACCENTS[c.a][0]],
  title: ['Borda das janelas', c => (c.title ? 'cor de destaque' : 'neutra')],
  term: ['Cores do Terminal', c => (c.term ? 'Codfy' : 'originais')],
};
/** Valor de uma opção para comparar. As cores próprias só contam quando estão em uso. */
export const valueOf = (c, k) =>
  k !== 'trayOwn' ? c[k] : c.tray && c.trayColor === OWN ? OWN_KEYS.map(x => c[x].toLowerCase()).join() : '';
export const same = (a, b) => !!a && !!b && Object.keys(FIELDS).every(k => valueOf(a, k) === valueOf(b, k));
export const differences = (from, to) =>
  Object.entries(FIELDS)
    .filter(([k]) => valueOf(from, k) !== valueOf(to, k) && !(k === 'trayOwn' && from.trayColor !== to.trayColor))
    .map(([, [name, value]]) => `${name}: ${value(to)}`);
export const titleOf = c => c.name || `${WALLPAPERS[c.w].name} ${ACCENTS[c.a][0].toLowerCase()}`;
export const detailOf = c =>
  [
    ICON_STYLES[c.i][1],
    GLASS[glassOf(c)][0],
    c.islands ? 'Ilhas' : 'Barra inteira',
    hasTray(c) && `Bandeja ${LOOKS[c.tray - 1].name}`,
    c.notices && 'Avisos de vidro',
    hasWheels(c) && 'Roletas',
  ]
    .filter(Boolean)
    .join(', ');
