// Conteúdo de cada item do menu. Cada opção fica em um só lugar, com uma frase dizendo o que ela muda.
import { WALLPAPERS } from '../model/wallpapers.js';
import { ICON_STYLES } from '../art/icons.js';
import { LOOKS, ICONS, COLORS, LAYOUTS, resolve } from '../tray/model.js';
import { icon } from '../tray/icons.js';
import { trayArt, iconArt } from './glasstray.js';
import {
  ACCENTS,
  GLASS,
  MODES,
  TRAY_COLORS,
  OWN,
  trayOf,
  glassOf,
  TRAY_GLASS,
  hasIcons,
  isLight,
  hasWheels,
  WHEEL_KEYS,
  WHEEL_SHORTCUTS,
} from '../model/theme.js';
import { MODES as COLOR_MODES } from '../model/pointer.js';
import { Cursors } from '../model/cursors.js';
import { glyph, monitor } from './glyphs.js';
import { folderIcon, binIcon, explorerIcon } from './artwork.js';
import { VIEWS, esc, kindOptions } from './preview.js';

export const MENU = [
  ['inicio', 'Início'],
  ['fundo', 'Papel de parede', 'Windows'],
  ['icones', 'Ícones'],
  ['barra', 'Barra de tarefas'],
  ['bandeja', 'Bandeja'],
  ['avisos', 'Avisos'],
  ['roletas', 'Roletas'],
  ['cores', 'Cores e janelas'],
  ['pastas', 'Pastas'],
  ['ponteiro', 'Ponteiro', 'Mouse'],
];
export const targetOf = page => (page === 'inicio' ? null : page === 'ponteiro' ? 'pointer' : 'theme');

// Grupo de escolha única com radio nativo: setas do teclado e leitor de tela funcionam sozinhos.
const choice = (key, title, help, items, now, off) =>
  `<fieldset class="group"${off ? ' disabled' : ''}><legend>${title}</legend><p class="help">${off || help}</p><div class="opts">${items
    .map(
      ([label, value, note, extra = '', no]) =>
        `<label class="opt"><input type="radio" name="${key}" value="${value}"${now === value ? ' checked' : ''}${no ? ' disabled' : ''}><span class="face">${extra}<span><b>${label}</b>${note ? `<small>${note}</small>` : ''}</span></span></label>`,
    )
    .join('')}</div></fieldset>`;
const indexed = (list, extra) => list.map((x, i) => [x[0], i, x[1], extra && extra(i)]);
const barArt = (islands, left) =>
  `<svg class="mini" viewBox="0 0 64 28" aria-hidden="true"><rect x="1" y="1" width="62" height="26" rx="5" class="m0"/>${islands ? `<rect x="${left ? 4 : 20}" y="17" width="24" height="7" rx="3.500" class="m1"/><rect x="49" y="17" width="11" height="7" rx="3.500" class="m1"/>` : `<path d="M1 17h62v5a5 5 0 0 1-5 5H6a5 5 0 0 1-5-5z" class="m1"/><rect x="${left ? 5 : 24}" y="20" width="16" height="4" rx="2" class="m2"/>`}</svg>`;

// O Básico vem primeiro; a posição salva de cada vidro não muda.
const GLASSES = LOOKS.map((l, i) => [l.name, i + 1, l.note, trayArt(l)]).sort((a, b) => (b[0] === 'Básico') - (a[0] === 'Básico'));
const OWN_PARTS = [
  ['trayC1', 'Rede e câmera', 'wifi'],
  ['trayC2', 'Som e tela', 'sound'],
  ['trayC3', 'Bateria e energia', 'leaf'],
  ['trayC4', 'Atalhos', 'cog'],
  ['trayTint', 'Vidro'],
  ['trayInk', 'Texto'],
];
const hexOf = c => '#' + c.map(v => v.toString(16).padStart(2, '0')).join('');
/** Seis seletores de cor. Vidro e texto começam no automático. */
function ownColors(c) {
  const { look, color, changed } = resolve(trayOf(c)),
    shown = [...color, hexOf(look.tint), look.ink],
    fixed = OWN_PARTS.filter((_, i) => changed[i]).map(p => p[1].toLowerCase());
  return `<fieldset class="group"><legend>Minhas cores</legend><p class="help">Escolha à vontade. Se uma cor ficar difícil de ler, o Winfy ajusta só o necessário.</p><div class="swatches">${OWN_PARTS.map(
    ([k, name, ic], i) =>
      `<label class="own">${ic ? `<span class="trayic" style="color:${shown[i]};background:${hexOf(look.tint)}">${icon(ic)}</span>` : ''}${name} <input type="color" data-live="${k}" value="${c[k] || shown[i]}"></label>`,
  ).join('')}</div>
    ${fixed.length ? `<p class="help" role="status">Ajustado para continuar legível: ${fixed.join(', ')}.</p>` : ''}<button class="quiet" data-tray-reset>${glyph('original', 20)} Voltar às cores do vidro</button></fieldset>`;
}

const PAGES = {
  fundo: (c, vm) => [
    'Papel de parede',
    'O desenho que fica atrás de tudo.',
    `<fieldset class="group"><legend>Desenho</legend><div class="walls">${WALLPAPERS.map((w, i) => `<label class="wallopt"><input type="radio" name="w" value="${i}"${c.w === i ? ' checked' : ''}><span class="face">${vm.urlOf({ ...c, w: i }) ? `<img alt="" src="${vm.urlOf({ ...c, w: i })}">` : '<i class="blank"></i>'}<b>${w.name}</b><small>${w.note}</small></span></label>`).join('')}</div></fieldset>` +
      choice(
        'svg',
        'Acabamento',
        'Muda como o desenho é pintado.',
        [
          ['3D', 0, 'Luz e sombra'],
          ['Vetor', 1, 'Traço limpo, estilo SVG'],
        ],
        c.svg,
      ) +
      choice(
        'right',
        'Posição da arte',
        'À direita, os ícones da área de trabalho podem cobrir parte dela.',
        [
          ['Centro', 0],
          ['Direita', 1],
        ],
        c.right ? 1 : 0,
      ),
  ],
  icones: c => [
    'Ícones',
    'Pastas, Lixeira, programas e arquivos.',
    choice(
      'i',
      'Estilo',
      'Vale para as pastas do Windows inteiro e para a Lixeira.',
      indexed(
        ICON_STYLES.map(x => [x[1]]),
        i => folderIcon('codigo', 32, { ...c, i }),
      ),
      c.i,
    ) +
      choice(
        'apps',
        'Programas e arquivos',
        'Cada um mantém o próprio logo, redesenhado no estilo escolhido.',
        [
          ['Do tema', 1],
          ['Originais', 0],
        ],
        c.apps,
        !hasIcons(c) && 'Com o estilo Originais, os programas também ficam originais.',
      ),
  ],
  barra: c => [
    'Barra de tarefas',
    'Formato, material e o botão Iniciar.',
    choice(
      'islands',
      'Formato',
      'Ilhas separam os aplicativos do relógio, Wi-Fi e som.',
      [
        ['Inteira', 0, '', barArt(0, c.left)],
        ['Ilhas separadas', 1, '', barArt(1, c.left)],
      ],
      c.islands,
    ) +
      choice(
        'glass',
        'Material',
        'Quanto do papel de parede aparece através da barra.',
        indexed(GLASS.map(g => [g[0], g[2]])).map(o =>
          o[1] === TRAY_GLASS && !c.islands ? [o[0], o[1], 'Precisa da barra em ilhas', '', true] : o,
        ),
        glassOf(c),
      ) +
      choice(
        'left',
        'Posição dos aplicativos',
        'Onde ficam o botão Iniciar e os programas.',
        [
          ['Centro', 0],
          ['Esquerda', 1],
        ],
        c.left,
      ) +
      choice(
        'bar',
        'Cor',
        'Neutra acompanha o modo claro ou escuro.',
        [
          ['Neutra', 0],
          ['Cor de destaque', 1],
        ],
        isLight(c) ? 0 : c.bar,
        isLight(c) && 'O Windows só colore a barra no modo escuro.',
      ) +
      choice(
        'start',
        'Botão Iniciar',
        'O clique continua abrindo o menu normalmente.',
        [
          ['Do tema', 1],
          ['Original', 0],
        ],
        c.start,
        !hasIcons(c) && 'Escolha um estilo em Ícones para usar o botão do tema.',
      ),
  ],
  bandeja: c => {
    const off = !c.islands && 'Precisa da barra em ilhas. Escolha Ilhas separadas em <a href="#barra">Barra de tarefas</a>.',
      plain = off || (!c.tray && 'Escolha um vidro para ajustar.');
    return [
      'Bandeja',
      'Wi-Fi, som, bateria e relógio, com um painel rápido ao clicar.',
      choice(
        'tray',
        'Vidro',
        'O vidro escurece ou clareia sozinho para o texto continuar legível.',
        [['Original', 0, 'A do Windows'], ...GLASSES],
        c.tray,
        off,
      ) +
        choice(
          'trayColor',
          'Cor dos ícones',
          'Todas passam no contraste mínimo de leitura.',
          indexed(TRAY_COLORS.map(x => [x[1]])),
          c.trayColor,
          plain,
        ) +
        (!plain && c.trayColor === OWN ? ownColors(c) : '') +
        choice(
          'trayIcons',
          'Desenho dos ícones',
          'Vale para a bandeja, o painel rápido e os avisos.',
          ICONS.map((x, i) => [x[1], i, x[2], iconArt(x[0])]),
          c.trayIcons,
          plain,
        ) +
        choice('trayDrops', 'Formato', 'Uma peça só ou cada grupo em seu vidro.', indexed(LAYOUTS.map(x => [x[1]])), c.trayDrops, plain),
    ];
  },
  avisos: c => [
    'Avisos',
    'O que aparece ao apertar as teclas de volume e de brilho.',
    choice(
      'notices',
      'Volume e brilho',
      'O de vidro usa a aparência escolhida em Bandeja e aceita arrastar para ajustar.',
      [
        ['Do Windows', 0],
        ['De vidro', 1],
      ],
      c.notices,
    ),
  ],
  roletas: c => {
    const none = !hasWheels(c) && 'Ligue uma das roletas para ajustar.',
      off = [
        ['Desligada', 0],
        ['Ligada', 1],
      ];
    return [
      'Roletas',
      'Converter arquivos e abrir ferramentas sem sair de onde você está.',
      choice(
        'wheelConvert',
        'Converter arquivos',
        'Segure um arquivo com o mouse, aperte a tecla e solte no formato. O novo nasce na mesma pasta e o original não muda.',
        off,
        c.wheelConvert,
      ) +
        choice(
          'wheelKey',
          'Tecla da conversão',
          'Só faz algo com um arquivo na mão. No resto do tempo, ela digita normalmente.',
          indexed(WHEEL_KEYS.map(x => [x[1]])),
          c.wheelKey,
          !c.wheelConvert && 'Ligue a conversão para escolher.',
        ) +
        choice(
          'wheelTools',
          'Ferramentas',
          'Copiar texto da tela, conta-gotas, captura, gravação, copiados, fixar janela, não dormir e foco.',
          off,
          c.wheelTools,
        ) +
        choice(
          'wheelShortcut',
          'Atalho das ferramentas',
          'Enquanto estiver ligado, os outros programas não recebem este atalho.',
          indexed(WHEEL_SHORTCUTS.map(x => [x[1]])),
          c.wheelShortcut,
          !c.wheelTools && 'Ligue as ferramentas para escolher.',
        ) +
        choice(
          'wheelEditors',
          'Nos editores de código',
          'VS Code, Cursor, Antigravity e outros usam Ctrl + Espaço para sugestões.',
          [
            ['Abre as ferramentas', 1],
            ['Fica com o editor', 0],
          ],
          c.wheelEditors,
          !c.wheelTools && 'Ligue as ferramentas para escolher.',
        ) +
        choice('wheelGlass', 'Vidro', 'Escurece ou clareia sozinho para o texto continuar legível.', GLASSES, c.wheelGlass, none) +
        choice('wheelColor', 'Cor', 'Vale para os ícones e para a gota escolhida.', indexed(COLORS.map(x => [x[1]])), c.wheelColor, none),
    ];
  },
  cores: c => [
    'Cores e janelas',
    'Modo claro ou escuro, cor de destaque e Terminal.',
    choice('light', 'Modo', 'Vale para o Windows e para os programas que acompanham o sistema.', indexed(MODES), c.light) +
      choice(
        'a',
        'Cor de destaque',
        'Aparece em seleções, botões e detalhes do Windows.',
        ACCENTS.map((x, i) => [x[0], i, '', `<em class="dot" style="background:${x[1]}"></em>`]),
        c.a,
      ) +
      choice(
        'title',
        'Borda das janelas',
        'O contorno fino em volta de cada janela. O fundo dela não muda.',
        [
          ['Neutra', 0],
          ['Cor de destaque', 1],
        ],
        c.title,
      ) +
      choice(
        'term',
        'Terminal',
        'Cores do texto e do fundo no Terminal, no PowerShell e no CMD. Vale para janelas novas.',
        [
          ['Codfy', 1],
          ['Originais', 0],
        ],
        c.term,
      ),
  ],
  pastas: (c, vm) => [
    'Pastas',
    'O símbolo de cada pasta da área de trabalho.',
    !hasIcons(c)
      ? `<p class="empty">${glyph('aviso')} Os ícones estão em Originais. Escolha um estilo em <a href="#icones">Ícones</a> para dar símbolos às pastas.</p>`
      : !vm.ready
        ? '<p class="empty">Lendo as pastas da área de trabalho.</p>'
        : !vm.desktop.folders.length
          ? '<p class="empty">Não há pastas na área de trabalho.</p>'
          : `<label class="search"><span>Procurar pasta</span><input id="find" type="search" autocomplete="off"></label><div class="folders">${vm.desktop.folders.map((f, i) => `<label data-name="${esc(f.toLowerCase())}">${folderIcon(vm.kindOf(f), 32, c)}<span title="${esc(f)}">${esc(f)}</span><select data-folder="${i}" aria-label="Símbolo de ${esc(f)}">${kindOptions(vm.kindOf(f))}</select></label>`).join('')}</div>`,
  ],
  ponteiro: c => [
    'Ponteiro do mouse',
    'Seta, mãozinha de link e carregando no mesmo estilo.',
    choice(
      'style',
      'Forma',
      'O desenho da seta.',
      Cursors.STYLES.map(s => [s.name, s.id, s.note, `<i class="pv" data-style="${s.id}"></i>`]),
      c.style,
    ) +
      choice(
        'mode',
        'Modo de cor',
        'Os modos RGB são animados pelo próprio Windows.',
        Object.entries(COLOR_MODES).map(([k, v]) => [v[0], k, v[1]]),
        c.mode,
      ) +
      `<fieldset class="group"${c.mode === 'fixa' ? '' : ' disabled'}><legend>Cor</legend><p class="help">${c.mode === 'fixa' ? 'Escolha uma pronta ou crie a sua.' : 'Só vale no modo Cor fixa.'}</p><div class="swatches">${Cursors.COLORS.map(x => `<label title="${x[0]}"><input type="radio" name="color" value="${x[1]}" aria-label="${x[0]}"${c.color.toLowerCase() === x[1].toLowerCase() ? ' checked' : ''}><i style="background:${x[1]}"></i></label>`).join('')}<label class="own">Outra <input type="color" data-live="color" value="${c.color}"></label></div></fieldset>` +
      `<fieldset class="group"><legend>Ajustes</legend>${slider('angle', 'Inclinação', 22, 45, 1, c, '°')}${slider('size', 'Tamanho', 32, 64, 16, c, ' px')}${slider('speed', 'Volta do RGB', 1, 8, 1, c, ' s', c.mode === 'fixa')}</fieldset>`,
  ],
};
const slider = (k, name, min, max, step, c, unit, off) =>
  `<label class="slider"><span>${name}</span><input type="range" data-live="${k}" data-unit="${unit}" min="${min}" max="${max}" step="${step}" value="${c[k]}"${off ? ' disabled' : ''}><output>${c[k]}${unit}</output></label>`;

export function page(name, vm) {
  const [title, lead, options] = PAGES[name](vm.draft, vm);
  return { title, lead, options };
}
export const viewTabs = view =>
  `<div class="tabs" role="group" aria-label="O que mostrar na prévia">${VIEWS.map((v, i) => `<button data-view="${i}" aria-pressed="${view === i}">${v}</button>`).join('')}</div>`;
export const stage = `<div class="stage" id="stage"><div class="light">Fundo claro <span class="link" data-role="Hand">Link</span> <span data-role="Wait">Carregando</span></div><div class="dark">Fundo escuro <span class="link" data-role="Hand">Link</span> <span data-role="AppStarting">Em segundo plano</span></div><div id="ghost"></div></div><p class="help">Passe o mouse para testar. Em Link e Carregando o ponteiro muda, como no Windows.</p>`;

// ---- início ----
const combo = (vm, c, i) => {
  const name = esc(vm.titleOf(c)),
    used = vm.isUsed(c),
    t = vm.target,
    url = t === 'theme' && vm.urlOf(c);
  return `<li class="combo${used ? ' used' : ''}" data-combo="${t}:${i}"><div class="thumb">${t === 'theme' ? `${url ? `<img alt="" src="${url}">` : ''}<span class="chips">${folderIcon('codigo', 34, c)}${explorerIcon(34, c)}${binIcon(false, 34, c)}</span>` : `<i class="fav" data-i="${i}"></i>`}</div>
  <div class="about"><b>${name}</b><small>${esc(vm.detailOf(c))}</small></div>
  <div class="acts">${used ? `<span class="badge">${glyph('aplicar', 18)} Em uso</span>` : `<button class="soft" data-use="${t}:${i}">Usar agora</button>`}<button class="ic" data-see="${t}:${i}" title="Ver e ajustar" aria-label="Ver e ajustar ${name}">${glyph('ver', 20)}</button><button class="ic" data-rename="${t}:${i}" title="Renomear" aria-label="Renomear ${name}">${glyph('editar', 20)}</button><button class="ic" data-remove="${t}:${i}" title="Remover" aria-label="Remover ${name}">${glyph('apagar', 20)}</button></div></li>`;
};
const summary = (vm, title, to) => {
  const n = vm.used ? vm.pending().length : 0;
  return `<article class="now"><div class="thumb">${vm.target === 'theme' ? ((vm.used && vm.urlOf(vm.used)) || vm.thumb ? `<img alt="" src="${(vm.used && vm.urlOf(vm.used)) || vm.thumb}">` : '') : '<i class="fav" data-i="used"></i>'}</div><div class="about"><h2>${title}</h2><p>${vm.used ? `Em uso: <b>${esc(vm.titleOf(vm.findSaved(vm.used) || vm.used))}</b>` : 'Aparência original do Windows'}</p>${n ? `<p class="pending">${n === 1 ? '1 alteração ainda não aplicada' : n + ' alterações ainda não aplicadas'}</p>` : ''}
  <div class="acts"><a class="btn soft" href="#${to}">Personalizar</a>${vm.used ? `<button class="quiet" data-restore="${vm.target}">${glyph('original', 20)} Voltar ao original</button>` : ''}</div></div></article>`;
};
const list = (vm, title) =>
  `<section><h2>${title}</h2>${vm.favorites.length ? `<ul class="combos">${vm.favorites.map((c, i) => combo(vm, c, i)).join('')}</ul>` : '<p class="empty">Nada salvo ainda. Monte uma combinação e use Salvar combinação.</p>'}</section>`;
export const home = (
  theme,
  pointer,
) => `<header class="head"><h1>Início</h1><p>O que está em uso agora e as combinações que você salvou.</p></header>
  <div class="nows">${summary(theme, 'Windows', 'fundo')}${summary(pointer, 'Ponteiro do mouse', 'ponteiro')}</div>${list(theme, 'Combinações do Windows')}${list(pointer, 'Combinações do ponteiro')}`;
export { monitor };
