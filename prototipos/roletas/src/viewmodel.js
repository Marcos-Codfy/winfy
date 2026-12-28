// VIEWMODEL: o que está aberto, o que está escolhido e as conversões em andamento. Não toca na página.
import { FILES, TOOLS, formatsFor, newName, sliceAt, kindOf } from './model.js';

export function createViewModel(saved = {}) {
  const heard = new Set();
  let serial = 0;
  const vm = {
    shape: ['anel', 'leque', 'gotas'].includes(saved.shape) ? saved.shape : 'anel',
    look: saved.look || 'onix',
    color: saved.color || 'branco',
    back: saved.back || 'pixel',
    files: FILES.map(f => ({ ...f, id: ++serial })),
    active: new Set(),
    held: null,
    wheel: null,
    message: null,
    listen(f) {
      heard.add(f);
    },
    set(key, value) {
      vm[key] = value;
      vm.wheel = null;
      tell('choice');
    },

    hold(id) {
      vm.held = vm.files.find(f => f.id === id && f.progress === undefined && f.kind !== 'text') || null;
      tell('held');
    },
    /** Roleta de conversão do arquivo. "drag": escolhe ao soltar; senão, com um clique. */
    openConvert(id, drag) {
      const file = vm.files.find(f => f.id === id);
      if (!file || file.kind === 'text' || file.progress !== undefined) return false;
      vm.wheel = { type: 'convert', file, items: formatsFor(file), index: -1, drag };
      tell('open');
      return true;
    },
    openTools() {
      if (vm.wheel?.type === 'tools') return vm.close();
      vm.held = null;
      vm.wheel = { type: 'tools', items: TOOLS, index: -1, drag: false };
      tell('open');
    },
    point(dx, dy) {
      if (vm.wheel) vm.select(sliceAt(dx, dy, vm.wheel.items.length, vm.shape));
    },
    select(i) {
      if (vm.wheel && vm.wheel.index !== i) {
        vm.wheel.index = i;
        tell('select');
      }
    },
    step(by) {
      const w = vm.wheel;
      if (w) vm.select(w.index < 0 ? (by > 0 ? 0 : w.items.length - 1) : (w.index + by + w.items.length) % w.items.length);
    },
    /** Solta o arquivo ou clica: executa a fatia escolhida, ou cancela no meio. */
    choose() {
      const w = vm.wheel;
      if (!w) {
        vm.held = null;
        tell('held');
        return;
      }
      const item = w.items[w.index];
      vm.wheel = null;
      vm.held = null;
      tell('close', item ? w : null);
      if (!item) return;
      if (w.type === 'tools') useTool(item);
      else convert(w.file, item);
    },
    close() {
      if (!vm.wheel && !vm.held) return;
      vm.wheel = null;
      vm.held = null;
      tell('close', null);
    },
    progress(id, value) {
      const f = vm.files.find(x => x.id === id);
      if (!f || f.progress === undefined) return false;
      if (value < 1) {
        f.progress = value;
        tell('progress', f);
        return true;
      }
      delete f.progress;
      tell('done', f);
      say(`${f.name} pronto, na mesma pasta`, () => vm.remove(id));
      return false;
    },
    remove(id) {
      const f = vm.files.find(x => x.id === id);
      vm.files = vm.files.filter(x => x.id !== id);
      tell('files');
      if (f) say(f.progress === undefined ? `${f.name} removido` : 'Conversão cancelada');
    },
  };
  const tell = (what, data) => heard.forEach(f => f(what, data));
  const say = (text, undo) => {
    vm.message = { text, undo };
    tell('message');
  };
  function convert(file, format) {
    const made = {
      id: ++serial,
      name: newName(
        file.name,
        format.id,
        vm.files.map(f => f.name),
      ),
      kind: kindOf(format.id),
      progress: 0,
    };
    vm.files.splice(vm.files.indexOf(file) + 1, 0, made);
    tell('files', made);
  }
  function useTool(t) {
    if (!t.on) return say(t.done);
    const on = !vm.active.has(t.id);
    vm.active[on ? 'add' : 'delete'](t.id);
    say(on ? t.on : t.off);
  }
  return vm;
}
