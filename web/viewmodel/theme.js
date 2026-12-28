import * as model from '../model/theme.js';
import { ICON_STYLES, startIcon } from '../art/icons.js';
import { readLogo, canvasOf, appIcon, fileIcon } from '../art/logos.js';
import { lookOf, MARKS } from '../art/filetypes.js';
import { trayFile, wheelFile } from '../tray/native.js';
import { send } from '../model/bridge.js';
import { take, put } from '../model/shelf.js';
import { createDraft } from './draft.js';
import { keyOf } from '../model/wallpapers.js';
import { createWalls } from './walls.js';
import * as art from '../view/artwork.js';

const ICON_SIZES = [16, 20, 24, 32, 40, 48, 64, 128, 256],
  APP_SIZES = [16, 24, 32, 48, 64, 256];
const later = () => new Promise(r => setTimeout(r));

export function createTheme() {
  const vm = createDraft(model, 'theme'),
    walls = createWalls(() => vm.emit('wallpaper'));
  Object.assign(vm, {
    kinds: {},
    usedKinds: {},
    thumb: null,
    ready: false,
    desktop: { folders: [], files: [], pins: [] },
    apps: new Map(),
    types: new Map(),
    iconKeys: [],
  });
  const load = vm.load,
    discard = vm.discard,
    pending = vm.pending,
    confirm = vm.confirm;
  vm.confirm = sent => {
    vm.usedKinds = { ...sent.kinds };
    confirm(sent);
  };
  vm.load = (saved, applied) => {
    const s = load(saved, applied);
    vm.kinds = { ...s.kinds };
    vm.usedKinds = { ...s.kinds };
    vm.thumb = s.thumb;
  };
  vm.snapshot = () => ({ draft: vm.draft, kinds: vm.kinds });
  vm.kindOf = name => vm.kinds[name] || model.guessKind(name);
  vm.setKind = (folder, kind) => {
    vm.remember();
    vm.kinds = { ...vm.kinds, [folder]: kind };
    vm.emit('draft');
  };
  vm.discard = () => {
    discard();
    vm.kinds = { ...vm.usedKinds };
    vm.emit('draft');
  };
  vm.pending = () => {
    const list = pending(),
      moved = vm.desktop.folders.filter(f => vm.kindOf(f) !== (vm.usedKinds[f] || model.guessKind(f))).length;
    return moved && vm.used ? [...list, moved === 1 ? '1 pasta com outro símbolo' : `${moved} pastas com outro símbolo`] : list;
  };
  vm.setWallpaper = w => vm.change({ w, light: model.lightOf(w) === model.lightOf(vm.draft.w) ? vm.draft.light : model.lightOf(w) });

  vm.setTray = tray => vm.change(model.trayPreset(tray));
  /** Minhas cores parte das cores do vidro; quem já escolheu as suas as encontra de volta. */
  vm.setTrayColor = i => vm.change(i === model.OWN && !vm.draft.trayC1 ? model.trayOwn(vm.draft.tray) : { trayColor: i });
  vm.resetTrayColors = () => vm.change(model.trayOwn(vm.draft.tray));

  const store = (current, used, kinds) =>
    send({
      type: 'theme.save',
      config: JSON.stringify({ current, used, favorites: vm.favorites, kinds, thumb: vm.thumb, label: model.titleOf(current) }),
    });
  vm.save = () => store(vm.used || vm.draft, vm.used, vm.usedKinds);

  // ---- papéis de parede ----
  vm.urlOf = walls.urlOf;
  vm.bigOf = walls.bigOf;
  vm.isDrawn = walls.isDrawn;
  vm.drawAll = () => walls.show(vm.draft);

  /** O que o programa já tem gravado e não precisa receber de novo. */
  vm.setStock = info => {
    vm.iconKeys = info?.iconKeys || [];
  };
  vm.loadCatalog = async config => {
    const logos = {};
    await Promise.all(
      Object.entries(config.logos).map(async ([k, png]) => {
        logos[k] = await readLogo(png);
      }),
    );
    const list = await Promise.all(config.apps.filter(a => a.icon).map(async a => [a.id, { name: a.name, logo: await readLogo(a.icon) }]));
    vm.apps = new Map(list.filter(a => a[1].logo));
    vm.types = new Map(config.types.map(t => [t.key, { ...t, look: lookOf(t, logos[t.app]) }]));
    vm.desktop = config.desktop;
    vm.setStock(config);
    vm.ready = true;
    vm.emit('catalog');
  };

  // ---- pacote para o programa ----
  vm.apply = async progress => {
    const c = vm.draft,
      style = ICON_STYLES[c.i][0],
      programs = !!(c.apps && model.hasIcons(c)),
      folders = {},
      types = {};
    let icons = null,
      iconKey = null;
    if (model.hasIcons(c)) {
      progress('Desenhando os ícones', 0);
      const jobs = [
        ['lixeira-vazia', px => art.binIcon(false, px, c)],
        ['lixeira-cheia', px => art.binIcon(true, px, c)],
        ['iniciar', px => startIcon(style, px)],
        ['explorador', px => art.explorerIcon(px, c)],
        ...Object.keys(model.PLACES).map(k => ['lugar-' + k, px => art.placeIcon(k, px, c)]),
        ...Object.keys(model.KINDS).map(k => [k, px => art.folderIcon(k, px, c)]),
      ].map(j => [...j, ICON_SIZES]);
      for (const f of vm.desktop.folders) folders[f] = vm.kindOf(f);
      if (programs) {
        const seen = {};
        for (const [id, a] of vm.apps) jobs.push([id, px => appIcon(style, a.logo, px), APP_SIZES]);
        // Tipos com o mesmo desenho (mesmo programa e rótulo) dividem o arquivo.
        for (const [key, t] of [...vm.types, ['Unknown', { app: '', look: { mark: MARKS.text, color: '#8d84a3', label: '' } }]]) {
          const twin = t.app + '|' + t.look.label + '|' + (t.look.color || '');
          if (!seen[twin]) jobs.push([(seen[twin] = 'tipo-' + jobs.length), px => fileIcon(style, t.look, px), APP_SIZES]);
          types[key] = seen[twin];
        }
      }
      // Desenhos que o programa ainda tem de uma aplicação anterior: não precisa desenhar nem enviar.
      iconKey = await signature(jobs);
      const same = vm.iconKeys.includes(iconKey);
      if (!same) icons = {};
      for (let i = 0; i < jobs.length && !same; i += 24) {
        await Promise.all(
          jobs.slice(i, i + 24).map(async job => {
            icons[job[0]] = await iconOnce(style, job);
          }),
        );
        progress('Desenhando os ícones', Math.min(1, (i + 24) / jobs.length));
        await later(); // deixa a tela respirar
      }
    }
    progress('Trocando cores, ícones e barra no Windows');
    vm.thumbBefore = vm.thumb;
    vm.thumb = vm.urlOf(c) || vm.thumb;
    store(c, c, vm.kinds);
    send({
      type: 'theme.apply',
      wallpaper: keyOf(c),
      palette: palette(model.ACCENTS[c.a][1]),
      lightApps: c.light === 1,
      lightSystem: model.isLight(c),
      solidTaskbar: c.glass === 3,
      taskbarAlpha: model.GLASS[model.glassOf(c)][1],
      programs,
      startIcon: !!c.start,
      islands: !!c.islands,
      tray: model.hasTray(c) ? trayFile(model.trayOf(c)) : null,
      types,
      barLook: model.glassOf(c) === model.TRAY_GLASS ? trayFile(model.glassLook(c)) : null,
      notices: c.notices ? trayFile(model.glassLook(c)) : null,
      wheels: model.hasWheels(c) ? wheelFile(model.wheelLook(c), model.wheelSetup(c)) : null,
      colorTaskbar: !!c.bar && !model.isLight(c),
      colorTitles: !!c.title,
      taskbarLeft: !!c.left,
      terminal: !!c.term,
      icons,
      iconKey,
      folders,
    });
  };
  vm.restore = () => send({ type: 'theme.restore' });
  return vm;
}

/** Assinatura dos desenhos. O número que cada um recebe ao ser criado não conta. */
async function signature(jobs) {
  return hash(jobs.map(textOf).join('\n'));
}
const textOf = ([id, svg, sizes]) => (id + sizes + svg(24) + svg(256)).replace(/((?:id="|url\(#)[a-z]*)\d+/g, '$1');
async function hash(text) {
  return [...new Uint8Array(await crypto.subtle.digest('SHA-256', new TextEncoder().encode(text)))]
    .map(b => b.toString(16).padStart(2, '0'))
    .join('');
}
/** Cada ícone é desenhado uma vez por estilo e guardado; só volta a ser desenhado se o desenho mudar. */
async function iconOnce(style, job) {
  const slot = `icone ${style} ${job[0]}`,
    [mark, known] = await Promise.all([hash(textOf(job)), take(slot)]);
  if (known?.mark === mark) return known.pngs;
  const pngs = await iconPngs(job[1], job[2]);
  put(slot, { mark, pngs });
  return pngs;
}
const pngOf = canvas => canvas.toDataURL('image/png').slice(22);
async function svgImage(svg) {
  const img = new Image();
  img.src = 'data:image/svg+xml,' + encodeURIComponent(svg.replace('<svg ', '<svg xmlns="http://www.w3.org/2000/svg" '));
  await img.decode();
  return img;
}
// Dois desenhos por ícone, um para tamanhos pequenos e outro para grandes; o vetor é redimensionado para cada medida.
async function iconPngs(svgFor, sizes) {
  const [small, big] = await Promise.all([svgImage(svgFor(24)), svgImage(svgFor(256))]);
  return sizes.map(size => {
    const canvas = canvasOf(size, size);
    canvas.getContext('2d', { willReadFrequently: true }).drawImage(size < 32 ? small : big, 0, 0, size, size);
    return { size, data: pngOf(canvas) };
  });
}
// Sete tons, do mais claro ao mais escuro; o quarto é a cor escolhida.
function palette(hex) {
  const rgb = [1, 3, 5].map(i => parseInt(hex.slice(i, i + 2), 16));
  const mix = (to, k) =>
    '#' +
    rgb
      .map(v =>
        Math.round(v + (to - v) * k)
          .toString(16)
          .padStart(2, '0'),
      )
      .join('');
  return [mix(255, 0.62), mix(255, 0.42), mix(255, 0.2), hex, mix(0, 0.2), mix(0, 0.4), mix(0, 0.6)];
}
