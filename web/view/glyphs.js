// Ícones de linha da interface: grade 24x24, traço 2, pontas arredondadas.
const D = {
  inicio: 'M4 11l8-7 8 7M6 9.500V20h12V9.500M10 20v-6h4v6',
  fundo: 'M3 5h18v14H3zM3 16l5-5 4 4 3-3 6 5M15.500 9h.01',
  icones: 'M4 4h6v6H4zM14 4h6v6h-6zM4 14h6v6H4zM14 14h6v6h-6z',
  barra: 'M3 4h18v16H3zM3 15h18M7 17.500h.01M11 17.500h6',
  cores:
    'M12 3a9 9 0 1 0 0 18c1.500 0 2-1 2-2 0-1.500-1-1.500-1-2.500s1-1.500 2-1.500h2a4 4 0 0 0 4-4c0-4.500-4-8-9-8zM7.500 11h.01M11 7.500h.01M15.500 8.500h.01',
  roletas:
    'M12 3a2 2 0 1 0 0 4 2 2 0 0 0 0-4zM12 17a2 2 0 1 0 0 4 2 2 0 0 0 0-4zM5 10a2 2 0 1 0 0 4 2 2 0 0 0 0-4zM19 10a2 2 0 1 0 0 4 2 2 0 0 0 0-4zM12 12h.01',
  avisos: 'M6 8h12a4 4 0 0 1 0 8H6a4 4 0 0 1 0-8zM7 12h.01M11 12h6M12 5V3M7 5L6 4M17 5l1-1',
  bandeja: 'M8 7h8a5 5 0 0 1 0 10H8A5 5 0 0 1 8 7zM8 12h.01M12 12h4',
  pastas: 'M3 6h6l2 3h10v10H3z',
  ponteiro: 'M5 3l14 8-6 2-2 6z',
  desfazer: 'M9 14L4 9l5-5M4 9h10a6 6 0 0 1 0 12h-3',
  salvar: 'M6 3h12v18l-6-4-6 4z',
  aplicar: 'M4 12l5 5L20 6',
  editar: 'M4 20h4L19 9l-4-4L4 16zM13 7l4 4',
  apagar: 'M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13M10 11v5M14 11v5',
  original: 'M4 4v6h6M4 10a8.500 8.500 0 1 1-1 5',
  tema: 'M12 4V2M12 22v-2M4 12H2M22 12h-2M6 6L5 5M19 19l-1-1M6 18l-1 1M19 5l-1 1M12 7a5 5 0 1 0 0 10 5 5 0 0 0 0-10',
  lua: 'M20 14A8.500 8.500 0 0 1 10 4a8.500 8.500 0 1 0 10 10z',
  ver: 'M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12zM12 9a3 3 0 1 0 0 6 3 3 0 0 0 0-6',
  ampliar: 'M9 4H4v5M15 4h5v5M9 20H4v-5M15 20h5v-5',
  descartar: 'M6 6l12 12M18 6L6 18',
  aviso: 'M12 4L2.500 20h19zM12 10v4M12 17h.01',
};
export const glyph = (name, px = 24) =>
  `<svg class="glyph" width="${px}" height="${px}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="${D[name]}"/></svg>`;
// Objeto do painel: um monitor com o cubo na tela.
export const monitor =
  () => `<svg id="monitor" viewBox="0 0 96 80" aria-hidden="true"><ellipse cx="48" cy="75" rx="26" ry="4" fill="#120924" opacity=".35"/><path d="M40 58h16l3 14H37z" fill="#d5d1dc"/><rect x="6" y="4" width="84" height="56" rx="8" fill="#f4f3ef"/><rect class="tela" x="12" y="10" width="72" height="44" rx="4" fill="#120924"/>
  <g class="cubo"><path d="M48 15l14 8-14 8-14-8z" fill="#ccff00"/><path d="M34 23l14 8v16l-14-8z" fill="#ff6b00"/><path d="M62 23l-14 8v16l14-8z" fill="#00f5d4"/></g><path class="certo" d="M34 32l10 10 18-20" fill="none" stroke="#ccff00" stroke-width="6" stroke-linecap="round" stroke-linejoin="round"/></svg>`;
