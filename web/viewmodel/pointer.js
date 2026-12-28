import * as model from '../model/pointer.js';
import { Render } from '../model/render.js';
import { send } from '../model/bridge.js';
import { createDraft } from './draft.js';

export function createPointer() {
  const vm = createDraft(model, 'pointer');
  const store = (current, used) => send({ type: 'save', config: JSON.stringify({ current, used, favorites: vm.favorites }) });
  vm.save = () => store(vm.used || vm.draft, vm.used);
  vm.apply = async progress => {
    progress('Desenhando os quadros do ponteiro');
    const cursors = await Render.all(vm.draft);
    store(vm.draft, vm.draft);
    send({ type: 'apply', size: vm.draft.size, cursors });
  };
  vm.restore = () => send({ type: 'restore' });
  return vm;
}
