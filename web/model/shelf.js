// Prateleira do app: guarda no computador o que é demorado de desenhar. Se o navegador recusar, tudo segue sem guardar.
const base = new Promise(done => {
  try {
    const r = indexedDB.open('winfy', 1);
    r.onupgradeneeded = () => r.result.createObjectStore('itens');
    r.onsuccess = () => done(r.result);
    r.onerror = r.onblocked = () => done(null);
  } catch {
    done(null);
  }
});
const ask = async (mode, act) => {
  const db = await base;
  if (!db) return;
  return new Promise(done => {
    try {
      const r = act(db.transaction('itens', mode).objectStore('itens'));
      r.onsuccess = () => done(r.result);
      r.onerror = () => done();
    } catch {
      done();
    }
  });
};
export const take = key => ask('readonly', s => s.get(key));
export const put = (key, value) => ask('readwrite', s => s.put(value, key));
