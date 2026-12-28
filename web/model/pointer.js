// Opções do ponteiro e regras que não dependem da tela.
import { Cursors } from './cursors.js';

const preset = (style, mode, color = '#D9653B', speed = 3) => ({ style, mode, color, angle: 30, speed, size: 32 });
export const defaults = () => ({
  current: preset('neon', 'onda'),
  favorites: [
    preset('neon', 'onda'),
    preset('lamina', 'fixa'),
    preset('seixo', 'fixa'),
    preset('dupla', 'fixa'),
    preset('lamina', 'ciclo', '#D9653B', 8),
  ],
});
export const MODES = {
  fixa: ['Cor fixa', 'Uma cor só, parada'],
  ciclo: ['RGB ciclo', 'A cor inteira vai mudando'],
  onda: ['RGB onda', 'As cores correm pelo ponteiro'],
};
const colorName = c => (Cursors.COLORS.find(x => x[1].toLowerCase() === c.color.toLowerCase()) || [c.color])[0];
const FIELDS = {
  style: ['Forma', c => Cursors.STYLES.find(s => s.id === c.style).name],
  mode: ['Modo de cor', c => MODES[c.mode][0]],
  color: ['Cor', colorName],
  speed: ['Volta do RGB', c => c.speed + ' s'],
  angle: ['Inclinação', c => c.angle + '°'],
  size: ['Tamanho', c => c.size + ' px'],
};
// Cor só conta no modo fixo, e velocidade só no RGB.
const matters = (k, c) => (k === 'color' ? c.mode === 'fixa' : k === 'speed' ? c.mode !== 'fixa' : true);
export const differences = (from, to) =>
  Object.entries(FIELDS)
    .filter(([k]) => from[k] !== to[k] && matters(k, to))
    .map(([, [name, value]]) => `${name}: ${value(to)}`);
export const same = (a, b) => !!a && !!b && !differences(a, b).length;
export const titleOf = c => c.name || `${FIELDS.style[1](c)} ${c.mode === 'fixa' ? colorName(c).toLowerCase() : MODES[c.mode][0]}`;
export const detailOf = c => `${c.size} px, ${c.angle}°${c.mode === 'fixa' ? '' : `, volta em ${c.speed} s`}`;
