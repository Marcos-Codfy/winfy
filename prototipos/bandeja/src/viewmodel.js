// VIEWMODEL: o que está escolhido e as ações. Avisa quem estiver ouvindo; não toca na tela.
import { lookOf, LAYOUTS, ICONS, COLORS, BACKS } from '../../../web/tray/model.js';

export function createViewModel(saved = {}) {
  const listeners = new Set(),
    emit = what => listeners.forEach(f => f(what, vm));
  const vm = {
    look: 'cristal',
    icons: 'duplo',
    color: 'codfy',
    layout: 'ilha',
    back: 'assinatura',
    place: 'cubo',
    size: 1.6,
    alpha: 0.34,
    protect: true,
    ...saved,
    // estado de mentira do computador, só para a prévia
    pc: {
      wifi: true,
      bluetooth: true,
      plane: false,
      project: 'Estender',
      night: false,
      saver: false,
      volume: 62,
      muted: false,
      light: 78,
      battery: 71,
      playing: false,
      language: 'POR',
    },
    open: null, // painel | escondidos | calendario
    subscribe: f => listeners.add(f),
    pick(id) {
      const l = lookOf(id);
      Object.assign(vm, { look: id, icons: l.icons, color: l.color, alpha: l.alpha });
      emit('look');
    },
    set(part) {
      Object.assign(vm, part);
      emit('look');
    },
    toggle(key) {
      const pc = vm.pc;
      pc[key] = !pc[key];
      if (key === 'plane' && pc.plane) pc.wifi = pc.bluetooth = false;
      if ((key === 'wifi' || key === 'bluetooth') && pc[key]) pc.plane = false;
      emit('pc');
    },
    level(key, value) {
      vm.pc[key] = value;
      if (key === 'volume') vm.pc.muted = value === 0;
      emit('level');
    },
    language() {
      vm.pc.language = vm.pc.language === 'POR' ? 'ENG' : 'POR';
      emit('pc');
    },
    project() {
      const l = ['Só este PC', 'Duplicar', 'Estender', 'Só a outra tela'];
      vm.pc.project = l[(l.indexOf(vm.pc.project) + 1) % 4];
      emit('pc');
    },
    show(name) {
      vm.open = vm.open === name ? null : name;
      emit('open');
    },
    close() {
      if (vm.open) {
        vm.open = null;
        emit('open');
      }
    },
    keep: () => ({
      look: vm.look,
      icons: vm.icons,
      color: vm.color,
      layout: vm.layout,
      back: vm.back,
      place: vm.place,
      size: vm.size,
      alpha: vm.alpha,
      protect: vm.protect,
    }),
    summary() {
      const name = (list, id) => list.find(x => x[0] === id)[1];
      return `Quero a bandeja assim: vidro ${lookOf(vm.look).name}, ícones ${name(ICONS, vm.icons).toLowerCase()}, cor ${name(COLORS, vm.color).toLowerCase()}, ${name(LAYOUTS, vm.layout).toLowerCase()}, película ${Math.round(vm.alpha * 100)}%, proteção de leitura ${vm.protect ? 'ligada' : 'desligada'} (testado no fundo ${name(BACKS, vm.back)}).`;
    },
  };
  return vm;
}
