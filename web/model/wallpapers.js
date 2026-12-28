// Lista dos papéis de parede e nomes das imagens. O motor que desenha fica à parte (drawing.js) e não vai no aplicativo.
export const BRAND = {
  violet: '#7B2CBF',
  tangerine: '#FF6B00',
  cyan: '#00F5D4',
  yellow: '#CCFF00',
  space: '#120924',
  paper: '#F4F3EF',
  indigo: '#4B2A9B',
};

/** Aumente quando o desenho de algum fundo mudar e rode ferramentas/previas.mjs. */
export const DRAWING = 1;

export const WALLPAPERS = [
  { name: 'Assinatura', note: 'Cubo nas cores da Codfy', center: 415 },
  { name: 'Neon RGB', note: 'Combina com o seu ponteiro', center: 415 },
  { name: 'Explodido', note: 'Peças se soltando no ar', center: 380 },
  { name: 'Pixel 3D', note: 'Ilha em blocos, estilo jogo', center: 368 },
  { name: 'Codfy em blocos', note: 'O nome em 3D com um cubo pequeno', center: 380 },
  { name: 'Claro', note: 'Lavanda suave, sem ofuscar', center: 415, light: true },
];

/** Assinatura da imagem: desenho, posição (d: direita, c: centro) e acabamento (v: vetor, s: 3D). */
export const keyOf = c => `v${DRAWING}-${c.w}${c.right ? 'd' : 'c'}${c.svg ? 'v' : 's'}`;
/** Todas as variações que existem. */
export const VARIANTS = WALLPAPERS.flatMap((_, w) => [0, 1].flatMap(right => [0, 1].map(svg => ({ w, right, svg }))));
