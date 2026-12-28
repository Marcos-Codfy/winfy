// Motor de desenho dos papéis de parede (three.js). Só ferramentas/previas.mjs usa: o aplicativo leva as imagens prontas.
import font from './sora.woff2';
import { draw, rest } from './wallpapers.js';
import { VARIANTS, keyOf } from '../model/wallpapers.js';

let fonts;
/** @returns {Promise<HTMLCanvasElement>} imagem Full HD */
async function paint(c) {
  await (fonts ??= new FontFace('Sora', `url(${font})`, { weight: '600' }).load().then(
    f => document.fonts.add(f),
    () => {},
  )); // sem a fonte, segue com a padrão
  return draw(c.w, c);
}
window.winfyDrawing = { paint, rest, VARIANTS, keyOf };
