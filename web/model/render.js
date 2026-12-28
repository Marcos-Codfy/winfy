import { Cursors } from './cursors.js';
// Transforma o SVG em pixels e monta o pacote enviado ao programa.
export const Render = (() => {
  const SIZES = [32, 48, 64];

  async function pixels(svg, size) {
    const img = new Image();
    img.src = 'data:image/svg+xml,' + encodeURIComponent(svg);
    await img.decode();
    const canvas = new OffscreenCanvas(size, size);
    const ctx = canvas.getContext('2d', { willReadFrequently: true });
    ctx.drawImage(img, 0, 0, size, size);
    const bytes = ctx.getImageData(0, 0, size, size).data;
    let text = '';
    for (let i = 0; i < bytes.length; i += 8192) text += String.fromCharCode(...bytes.subarray(i, i + 8192));
    return { size, data: btoa(text) };
  }

  async function cursor(role, cfg) {
    const { count, jiffies, turns } = Cursors.timeline(role, cfg);
    const [hotX, hotY] = Cursors.HOTSPOT[role];
    const frames = await Promise.all(
      Array.from({ length: count }, (_, i) =>
        Promise.all(SIZES.map(s => pixels(Cursors.svg(role, cfg, i / count, (i / count) * 360 * turns, s, 'g'), s))),
      ),
    );
    return { role, hotX, hotY, jiffies, frames };
  }

  return { all: cfg => Promise.all(Object.keys(Cursors.HOTSPOT).map(role => cursor(role, cfg))) };
})();
