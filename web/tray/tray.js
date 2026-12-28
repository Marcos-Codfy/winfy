// VIEW: a ilha da bandeja e os painéis que saem dela.
import { icon, battery } from './icons.js';
import { glassLayers } from './glass.js';
import { toneOf } from './model.js';

const time = () => new Date().toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' });
const day = () => new Date().toLocaleDateString('pt-BR');
const soundIcon = pc => icon('sound', pc.muted ? 'mudo' : pc.volume < 45 ? 'baixo' : '');
const stateOf = (pc, name) => ({ wifi: pc.wifi ? '' : 'desligado' })[name] || '';

/** Conteúdo da ilha. Em "gotas", cada grupo vira um vidro próprio. */
export function tray(pc, layout, still) {
  const hit = (act, label, html) =>
    still
      ? `<span class="hit">${html}</span>`
      : `<button class="hit" data-act="${act}" aria-label="${label}" data-tip="${label}">${html}</button>`;
  const groups = [
    hit('hidden', 'Ícones ocultos', icon('chevron')),
    hit('language', 'Idioma do teclado', `<span class="two"><b class="lang">${pc.language}</b><b>PTB2</b></span>`),
    hit(
      'panel',
      `Wi-Fi, som e bateria: ${pc.battery}%`,
      `<span class="trio">${icon('wifi', stateOf(pc, 'wifi'))}${soundIcon(pc)}<span class="bat">${battery(pc.battery)}<b>${pc.battery}%</b></span></span>`,
    ),
    hit('calendar', 'Data e hora', `<span class="two end"><b class="clock">${time()}</b><b>${day()}</b></span>`),
  ];
  return layout === 'gotas'
    ? groups.map(g => `<div class="glass drop-glass">${glassLayers}<div class="in">${g}</div></div>`).join('')
    : `<div class="glass island-glass">${glassLayers}<div class="in">${groups.join('')}</div></div>`;
}

const round =
  (key, name, act = 'toggle') =>
  pc =>
    `<button class="round tile t${toneOf({ night: 'night', saver: 'leaf' }[key] || key)}" data-in data-act="${act}" data-key="${key}" ${act === 'toggle' ? `aria-pressed="${!!pc[key]}"` : ''} aria-label="${name}" data-tip="${name}">${icon({ bluetooth: 'bluetooth', plane: 'plane', night: 'night', saver: 'leaf' }[key] || key)}</button>`;
const wide = (key, ic, name, on, off) => pc =>
  `<button class="wide tile t${toneOf(ic)}" data-in data-act="toggle" data-key="${key}" aria-pressed="${!!pc[key]}"><span class="orb">${icon(ic, stateOf(pc, key))}</span><span><b>${name}</b><small>${pc[key] ? on : off}</small></span></button>`;
const project = pc =>
  `<button class="wide tile" data-in data-act="project"><span class="orb">${icon('project')}</span><span><b>Projetar</b><small>${pc.project}</small></span></button>`;
const slider = (key, name, first, last) => pc =>
  `<label class="slide tile" data-in><b>${name}</b><span class="track t${toneOf(key === 'light' ? 'sun' : 'sound')}" style="--v:${key === 'volume' && pc.muted ? 0 : pc[key]}%">${first(pc)}<span class="rail"><i class="fill"></i><i class="knob"></i><input type="range" min="0" max="100" value="${pc[key]}" data-level="${key}" aria-label="${name}"></span>${last(pc)}</span></label>`;
const mute = pc => `<button class="mini" data-act="mute" aria-label="Silenciar" aria-pressed="${pc.muted}">${soundIcon(pc)}</button>`;

const panel = pc => `<div class="grid">${wide('wifi', 'wifi', 'Wi-Fi', 'Ligado', 'Desligado')(pc)}
  <div class="media tile" data-in><div class="cover${pc.playing ? ' on' : ''}"><i></i><i></i><i></i></div><b>Sua música</b><small>Artista</small><div class="keys"><button class="mini" data-act="prev" aria-label="Anterior">${icon('prev')}</button><button class="mini big" data-act="play" aria-label="${pc.playing ? 'Pausar' : 'Tocar'}">${icon(pc.playing ? 'pause' : 'play')}</button><button class="mini" data-act="next" aria-label="Próxima">${icon('next')}</button></div></div>
  ${round('bluetooth', 'Bluetooth')(pc)}${round('plane', 'Modo avião')(pc)}${project(pc)}${round('night', 'Luz noturna')(pc)}${round('saver', 'Economia de bateria')(pc)}
  ${slider(
    'light',
    'Tela',
    () => icon('sun', 'small'),
    () => icon('sun'),
  )(pc)}${slider('volume', 'Som', mute, () => icon('sound'))(pc)}
  ${round('camera', 'Capturar tela', 'photo')(pc)}${round('tasks', 'Gerenciador de Tarefas', 'nudge')(pc)}${round('timer', 'Cronômetro', 'nudge')(pc)}${round('cog', 'Configurações', 'nudge')(pc)}</div>`;
const hidden = () =>
  `<div class="apps">${[
    ['cloud', 'Nuvem'],
    ['box', 'Contêineres'],
    ['shield', 'Segurança'],
    ['sync', 'Sincronização'],
    ['mic', 'Microfone'],
    ['bell', 'Avisos'],
  ]
    .map(([i, n]) => `<button class="round tile" data-in data-act="nudge" aria-label="${n}" data-tip="${n}">${icon(i)}</button>`)
    .join('')}</div>`;
const calendar = () => {
  const now = new Date(),
    first = new Date(now.getFullYear(), now.getMonth(), 1).getDay(),
    days = new Date(now.getFullYear(), now.getMonth() + 1, 0).getDate();
  return `<div class="cal"><b data-in>${now.toLocaleDateString('pt-BR', { month: 'long', year: 'numeric' })}</b><div class="days">${[...'DSTQQSS'].map(d => `<small>${d}</small>`).join('')}${'<span></span>'.repeat(first)}${Array.from({ length: days }, (_, i) => `<span${i + 1 === now.getDate() ? ' class="today"' : ''}>${i + 1}</span>`).join('')}</div></div>`;
};
export const popup = (name, pc) =>
  `<div class="glass pop pop-${name}" role="dialog" aria-label="${{ panel: 'Painel rápido', hidden: 'Ícones ocultos', calendar: 'Calendário' }[name]}">${glassLayers}<div class="in">${{ panel, hidden, calendar }[name](pc)}</div></div>`;
export { time };
