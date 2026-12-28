// VIEW: o papel de parede da prévia e a leitura das cores que ficam atrás do vidro.
import { BACKS, CORNERS } from '../../../../web/tray/model.js';
import assinatura from '../fundos/assinatura.jpg';
import neon from '../fundos/neon.jpg';
import pixel from '../fundos/pixel.jpg';
import claro from '../fundos/claro.jpg';
const URLS = { assinatura, neon, pixel, claro },
  images = {},
  W = 960,
  H = 540;
export const loadBacks = () =>
  Promise.all(
    BACKS.map(async ([id]) => {
      const c = document.createElement('canvas');
      c.width = W;
      c.height = H;
      const g = c.getContext('2d', { willReadFrequently: true });
      g.fillStyle = '#fff';
      g.fillRect(0, 0, W, H);
      if (URLS[id]) {
        const m = new Image();
        m.src = URLS[id];
        await m.decode();
        g.drawImage(m, 0, 0, W, H);
      }
      images[id] = g;
    }),
  );
/** Mostra a tela de 1920x1080 presa ao canto inferior direito, na escala pedida. */
export function paint(el, id, k, place) {
  const [cx, cy] = CORNERS[place];
  el.style.backgroundImage = URLS[id] ? `url(${URLS[id]})` : 'none';
  el.style.backgroundColor = '#fff';
  el.style.backgroundSize = `${1920 * k}px ${1080 * k}px`;
  el.style.backgroundPosition = `right ${-(1 - cx) * 1920 * k}px bottom ${-(1 - cy) * 1080 * k}px`;
}
export function pixelsBehind(el, stage, id, k, place) {
  const [cx, cy] = CORNERS[place];
  const a = el.getBoundingClientRect(),
    s = stage.getBoundingClientRect(),
    f = W / (1920 * k);
  const w = Math.max(1, Math.round(el.offsetWidth * f)),
    h = Math.max(1, Math.round(el.offsetHeight * f));
  const x = Math.max(0, Math.round(W * cx - (s.right - a.left) * f)),
    y = Math.max(0, Math.round(H * cy - (s.bottom - a.top) * f));
  const d = images[id].getImageData(Math.min(x, W - 1), Math.min(y, H - 1), w, h).data,
    seen = new Map();
  // Cores quase iguais contam uma vez só: a conta de contraste fica leve.
  for (let i = 0; i < d.length; i += 4)
    if (d[i + 3]) seen.set(((d[i] >> 2) << 12) | ((d[i + 1] >> 2) << 6) | (d[i + 2] >> 2), [d[i], d[i + 1], d[i + 2]]);
  return [...seen.values()];
}
