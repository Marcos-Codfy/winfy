// VIEW: a área de trabalho de mentira, com a pasta e o papel de parede. Também diz que cores ficam atrás da roleta.
import { plate } from './icons.js';
import { move } from '../../../../web/tray/motion.js';
import pixel from '../../../../ui/fundos/v1-3cv.jpg';
import signature from '../../../../ui/fundos/v1-0cs.jpg';
import neon from '../../../../ui/fundos/v1-1cv.jpg';

export const BACKS = { pixel: ['Pixel 3D', pixel], assinatura: ['Assinatura', signature], neon: ['Neon', neon] };
const images = {};
export const loadBacks = () =>
  Promise.all(
    Object.entries(BACKS).map(
      ([k, [, src]]) =>
        new Promise(r => {
          const i = (images[k] = new Image());
          i.onload = i.onerror = r;
          i.src = src;
        }),
    ),
  );

export function fileTile(f) {
  const busy = f.progress !== undefined;
  return `<div class="file" data-id="${f.id}" ${busy ? 'data-busy' : ''}><button type="button" class="grab" ${busy ? 'disabled' : ''} ${f.kind === 'text' ? '' : 'aria-haspopup="menu"'}>${plate(f.kind)}<span>${f.name}</span></button>${busy ? `<button type="button" class="stop" aria-label="Cancelar ${f.name}"><svg viewBox="0 0 48 48" aria-hidden="true"><circle cx="24" cy="24" r="20"/><circle class="arc" cx="24" cy="24" r="20" pathLength="1"/><path d="M18 18l12 12M30 18L18 30"/></svg></button>` : ''}</div>`;
}
/** Redesenha a pasta; quem ficou desliza para o lugar novo e quem chegou nasce. */
export function drawFiles(box, files, born) {
  const old = new Map([...box.children].map(e => [e.dataset.id, e.getBoundingClientRect()]));
  box.innerHTML = files.map(fileTile).join('');
  for (const e of box.children) {
    const a = old.get(e.dataset.id),
      b = e.getBoundingClientRect();
    if (a && (a.x !== b.x || a.y !== b.y))
      move(e, [{ transform: `translate(${a.x - b.x}px,${a.y - b.y}px)` }, { transform: 'none' }], { duration: 320 });
    else if (born && +e.dataset.id === born.id)
      move(
        e,
        [
          { transform: 'scale(.2)', opacity: 0 },
          { transform: 'none', opacity: 1 },
        ],
        { duration: 380, easing: 'cubic-bezier(.3,1.5,.5,1)' },
      );
  }
}
/** Pontos do que fica atrás da roleta: papel de parede e, por cima, a pasta. */
export function pixelsBehind(stage, folder, back, at, r) {
  const s = stage.getBoundingClientRect(),
    f = folder.getBoundingClientRect(),
    N = 24,
    c = document.createElement('canvas');
  c.width = c.height = N;
  const g = c.getContext('2d', { willReadFrequently: true }),
    k = N / (2 * r),
    img = images[back],
    z = Math.max(s.width / img.width, s.height / img.height);
  g.setTransform(k, 0, 0, k, -(at.x - r) * k, -(at.y - r) * k);
  g.drawImage(img, (s.width - img.width * z) / 2, (s.height - img.height * z) / 2, img.width * z, img.height * z);
  g.fillStyle = 'rgb(28 18 48 / .86)';
  g.fillRect(f.left - s.left, f.top - s.top, f.width, f.height);
  const d = g.getImageData(0, 0, N, N).data,
    out = [];
  for (let i = 0; i < d.length; i += 4) out.push([d[i], d[i + 1], d[i + 2]]);
  return out;
}
