// Base das duas personalizações: o que está em uso, a prévia, o histórico para desfazer e as combinações salvas.
export function createDraft(model, target) {
  const listeners = new Set(),
    history = [];
  let lastGroup = null;
  const vm = {
    target,
    used: null,
    favorites: [],
    draft: model.defaults().current,
    subscribe: fn => listeners.add(fn),
    emit: what => listeners.forEach(fn => fn(what)),
    load(saved, applied) {
      const s = { ...model.defaults(), ...saved };
      if (model.complete) [s.current, s.used, ...s.favorites].filter(Boolean).forEach(model.complete);
      vm.favorites = s.favorites;
      vm.used = applied ? { ...(s.used || s.current) } : null;
      vm.draft = { ...s.current };
      return s;
    },
    remember() {
      history.push(vm.snapshot());
      if (history.length > 60) history.shift();
    },
    snapshot: () => ({ draft: vm.draft }),
    /** Arrastar um controle deslizante gera muitas mudanças; com a mesma "group", contam como um passo só no desfazer. */
    change(part, group) {
      if (!group || group !== lastGroup) vm.remember();
      lastGroup = group;
      vm.draft = { ...vm.draft, ...part };
      vm.emit(group ? 'live' : 'draft');
    },
    endGroup() {
      lastGroup = null;
    },
    canUndo: () => history.length > 0,
    undo() {
      if (!history.length) return;
      lastGroup = null;
      Object.assign(vm, history.pop());
      vm.emit('draft');
    },
    discard() {
      if (!vm.used) return;
      vm.remember();
      vm.draft = { ...vm.used };
      vm.emit('draft');
    },
    /** O que falta aplicar, em texto. */
    pending: () => (vm.used ? model.differences(vm.used, vm.draft) : ['tudo']),
    isUsed: c => model.same(vm.used, c),
    preview(c) {
      const { name, ...rest } = c;
      vm.change(rest);
    },
    rename(i, name) {
      vm.favorites[i] = { ...vm.favorites[i], name: name || undefined };
      vm.save();
      vm.emit('favorites');
    },
    /** O Windows confirmou: a combinação enviada passa a ser a que está em uso. */
    confirm(sent) {
      vm.used = { ...sent.draft };
      vm.emit('used');
    },
    restored() {
      vm.used = null;
      vm.save();
      vm.emit('used');
    },
    titleOf: model.titleOf,
    detailOf: model.detailOf,
    findSaved: c => vm.favorites.find(f => model.same(f, c)),
    keep(name) {
      vm.favorites.push({ ...vm.draft, name: name || undefined });
      vm.save();
      vm.emit('favorites');
    },
    /** Remove e devolve a função que desfaz. */
    remove(i) {
      const [gone] = vm.favorites.splice(i, 1);
      vm.save();
      vm.emit('favorites');
      return () => {
        vm.favorites.splice(i, 0, gone);
        vm.save();
        vm.emit('favorites');
      };
    },
  };
  return vm;
}
