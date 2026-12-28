// Desenho dos cursores em SVG, numa grade de 32x32. Usado na prévia e nos arquivos finais.
export const Cursors = (() => {
  const JOIN = 'stroke-linejoin="round" stroke-linecap="round"';
  const INK = '#1A1210';
  const BLADE = 'M4 4 Q16 7.2 27.5 12.6 Q19.5 13.8 17 17 Q13.8 19.5 12.6 27.5 Q7.2 16 4 4 Z';
  const PEBBLE =
    'M5.6 4.3 L25.6 11.4 Q28 12.5 25.6 13.7 L18.4 16.6 Q17.1 17.1 16.6 18.4 L13.7 25.6 Q12.5 28 11.4 25.6 L4.3 5.6 Q3.8 3.8 5.6 4.3 Z';
  const WEDGE = 'M4 4 L27 12.5 L16.5 16.5 L12.5 27 Z';
  const HAND =
    'M12 4.5 Q14.3 4.5 14.3 7 V13.4 Q15 12.6 16.3 12.8 Q17.9 13 18.1 14.6 Q18.9 13.9 20.2 14.2 Q21.7 14.6 21.8 16 Q22.7 15.5 23.8 16 Q25 16.7 25 18.3 V21.5 Q25 28 18.8 28 H16.2 Q12.8 28 10.8 25 L6.6 18.8 Q5.6 17 7 16.1 Q8.3 15.4 9.7 16.9 V7 Q9.7 4.5 12 4.5 Z';
  const FINGERS = 'M14.3 13.6 V18 M18.1 14.8 V18.4 M21.8 16.2 V19';

  const facet = (d, color, opacity) => `<path d="${d}" fill="${color}" opacity="${opacity}"/>`;
  const fingers = color => `<path d="${FINGERS}" fill="none" stroke="${color}" stroke-width="1.1" ${JOIN}/>`;
  const doubleEdge = (d, fill) =>
    `<path d="${d}" fill="${INK}" stroke="${INK}" stroke-width="4.4" ${JOIN}/>` +
    `<path d="${d}" fill="#fff" stroke="#fff" stroke-width="2.6" ${JOIN}/><path d="${d}" fill="${fill}"/>`;

  // Cada estilo sabe pintar qualquer contorno; "detail" são as facetas só da seta.
  const STYLES = [
    {
      id: 'lamina',
      name: 'Lâmina',
      note: 'Afiada, com faceta de luz',
      path: BLADE,
      line: '#00000088',
      detail: facet('M4 4 Q16 7.2 27.5 12.6 Q19.5 13.8 17 17 Z', '#fff', 0.28),
      paint: (d, fill, extra, t) => `<g transform="${t}">${doubleEdge(d, fill)}${extra}</g>`,
    },
    {
      id: 'seixo',
      name: 'Seixo',
      note: 'Macia e amigável',
      path: PEBBLE,
      line: '#00000088',
      detail: '',
      paint: (d, fill, extra, t) => `<g transform="${t}">${doubleEdge(d, fill)}${extra}</g>`,
    },
    {
      id: 'neon',
      name: 'Neon',
      note: 'Escura, com traço de luz',
      path: PEBBLE,
      line: null,
      detail: '',
      paint: (d, fill, extra, t) =>
        `<g transform="${t}"><path d="${d}" fill="none" stroke="${fill}" stroke-width="5" opacity=".3" ${JOIN}/>` +
        `<path d="${d}" fill="#15110F" stroke="${fill}" stroke-width="2.2" ${JOIN}/>${extra}</g>`,
    },
    {
      id: 'dupla',
      name: 'Dupla',
      note: 'Sombra colorida deslocada',
      path: WEDGE,
      line: INK,
      detail: '',
      paint: (d, fill, extra, t) =>
        `<path d="${d}" transform="translate(2.6 2.6) ${t}" fill="${fill}" stroke="${fill}" stroke-width="1.6" ${JOIN}/>` +
        `<g transform="${t} translate(.25 .25) scale(.94)"><path d="${d}" fill="#fff" stroke="${INK}" stroke-width="1.8" ${JOIN}/>${extra}</g>`,
    },
    {
      id: 'cristal',
      name: 'Cristal',
      note: 'Facetas de luz e sombra',
      path: WEDGE,
      line: '#00000088',
      detail:
        facet('M4 4 L27 12.5 L15 11.5 Z', '#fff', 0.55) +
        facet('M4 4 L15 11.5 L27 12.5 L16.5 16.5 Z', '#fff', 0.2) +
        facet('M4 4 L11.5 15 L12.5 27 Z', '#000', 0.4) +
        facet('M4 4 L11.5 15 L12.5 27 L16.5 16.5 Z', '#000', 0.16),
      paint: (d, fill, extra, t) =>
        `<g transform="${t}"><path d="${d}" fill="${fill}" stroke="${INK}" stroke-width="2.4" ${JOIN}/><path d="${d}" fill="${fill}"/>${extra}</g>`,
    },
  ];
  const COLORS = [
    ['Terracota', '#D9653B'],
    ['Âmbar', '#F2A51F'],
    ['Rubi', '#DE2F4B'],
    ['Rosa', '#EE5FA0'],
    ['Violeta', '#7F5AF0'],
    ['Azul elétrico', '#2E7CF6'],
    ['Menta', '#19B98A'],
    ['Grafite', '#55585F'],
  ];
  const MODES = [
    ['fixa', 'Cor fixa'],
    ['ciclo', 'RGB ciclo'],
    ['onda', 'RGB onda'],
  ];
  const HOTSPOT = { Arrow: [3, 3], AppStarting: [3, 3], Hand: [12, 4], Wait: [16, 16] };

  const hue = h => `hsl(${Math.round(((h % 360) + 360) % 360)} 90% 56%)`;
  const styleOf = cfg => STYLES.find(s => s.id === cfg.style) || STYLES[0];

  function spinner(cx, cy, r, w, fill, turn) {
    const len = 2 * Math.PI * r;
    return (
      `<circle cx="${cx}" cy="${cy}" r="${r}" fill="none" stroke="${INK}" stroke-width="${w * 1.9}"/>` +
      `<circle cx="${cx}" cy="${cy}" r="${r}" fill="none" stroke="#ffffff" stroke-opacity=".28" stroke-width="${w}"/>` +
      `<circle cx="${cx}" cy="${cy}" r="${r}" fill="none" stroke="${fill}" stroke-width="${w}" stroke-linecap="round" ` +
      `stroke-dasharray="${len * 0.34} ${len}" transform="rotate(${turn} ${cx} ${cy})"/>`
    );
  }

  // phase: posição no ciclo de cor (0 a 1). turn: giro do "carregando", em graus.
  function svg(role, cfg, phase, turn, size, uid) {
    const style = styleOf(cfg);
    let fill = cfg.color,
      defs = '';
    if (cfg.mode === 'ciclo') fill = hue(phase * 360);
    if (cfg.mode === 'onda') {
      const stops = [0, 1, 2, 3, 4].map(i => `<stop offset="${i * 25}%" stop-color="${hue(phase * 360 - i * 55)}"/>`).join('');
      defs = `<defs><linearGradient id="${uid}" gradientUnits="userSpaceOnUse" x1="4" y1="4" x2="25" y2="25">${stops}</linearGradient></defs>`;
      fill = `url(#${uid})`;
    }
    const tilt = `rotate(${45 - cfg.angle} 4 4)`;
    const arrow = t => style.paint(style.path, fill, style.detail, t);
    const body = {
      Arrow: () => arrow(tilt),
      Hand: () => style.paint(HAND, fill, fingers(style.line || fill), ''),
      Wait: () => spinner(16, 16, 9, 4, fill, turn),
      AppStarting: () =>
        `<g transform="translate(4 4) scale(.8) translate(-4 -4)">${arrow(tilt)}</g>` + spinner(25, 25, 4, 2.2, fill, turn),
    }[role]();
    return `<svg xmlns="http://www.w3.org/2000/svg" width="${size}" height="${size}" viewBox="0 0 32 32">${defs}${body}</svg>`;
  }

  // Quadros de um ciclo completo. O Windows conta a duração em 1/60 s.
  function timeline(role, cfg) {
    const rgb = cfg.mode !== 'fixa';
    if (role === 'Wait' || role === 'AppStarting') return rgb ? { count: 40, jiffies: 3, turns: 2 } : { count: 20, jiffies: 3, turns: 1 };
    if (!rgb) return { count: 1, jiffies: 0, turns: 0 };
    const count = Math.min(60, 20 * cfg.speed);
    return { count, jiffies: Math.round((60 * cfg.speed) / count), turns: 0 };
  }

  return { STYLES, COLORS, MODES, HOTSPOT, svg, timeline };
})();
