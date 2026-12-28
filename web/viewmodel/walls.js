// Papéis de parede da prévia: imagens prontas da pasta "fundos".
import { keyOf } from '../model/wallpapers.js';

/** @param {() => void} changed avisa que a imagem grande chegou */
export function createWalls(changed) {
  let shown = '';
  return {
    /** Miniatura. */
    urlOf: c => `fundos/${keyOf(c)}-p.jpg`,
    /** Imagem da prévia: a miniatura vale até a grande carregar. */
    bigOf: c => `fundos/${keyOf(c)}${shown === keyOf(c) ? '' : '-p'}.jpg`,
    isDrawn: c => shown === keyOf(c),
    async show(c) {
      const key = keyOf(c),
        img = new Image();
      img.src = `fundos/${key}.jpg`;
      try {
        await img.decode();
      } catch {
        /* fica com a miniatura */
      }
      shown = key;
      changed();
    },
  };
}
