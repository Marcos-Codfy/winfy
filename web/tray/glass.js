// VIEW: vidro. Um mapa de deslocamento por tamanho entorta o fundo perto da borda, como uma lente.
const maps = new Map(),
  NS = 'http://www.w3.org/2000/svg';
const defs = document.body.appendChild(document.createElementNS(NS, 'svg'));
defs.setAttribute('width', 0);
defs.setAttribute('height', 0);
defs.style.position = 'absolute';
defs.setAttribute('aria-hidden', 'true');

// Cor do pixel = para onde olhar. Cinza médio não desloca; só a faixa perto da borda entorta.
function lensMap(w, h, r, depth) {
  const c = document.createElement('canvas');
  c.width = w;
  c.height = h;
  const g = c.getContext('2d'),
    img = g.createImageData(w, h),
    hx = w / 2,
    hy = h / 2;
  for (let y = 0; y < h; y++)
    for (let x = 0; x < w; x++) {
      const px = x + 0.5 - hx,
        py = y + 0.5 - hy,
        qx = Math.abs(px) - hx + r,
        qy = Math.abs(py) - hy + r;
      const mx = Math.max(qx, 0),
        my = Math.max(qy, 0),
        len = Math.hypot(mx, my),
        inside = r - len - Math.min(Math.max(qx, qy), 0) * (len ? 0 : 1);
      const t = Math.max(0, 1 - Math.max(inside, 0) / depth),
        bend = t * t * (3 - 2 * t);
      let nx = 0,
        ny = 0;
      if (len) {
        nx = (mx / len) * Math.sign(px);
        ny = (my / len) * Math.sign(py);
      } else if (qx > qy) nx = Math.sign(px);
      else ny = Math.sign(py);
      const i = (y * w + x) * 4;
      img.data[i] = 128 - nx * bend * 127;
      img.data[i + 1] = 128 - ny * bend * 127;
      img.data[i + 2] = 128;
      img.data[i + 3] = 255;
    }
  g.putImageData(img, 0, 0);
  return c.toDataURL();
}
function filterFor(w, h, r, look, k) {
  const key = [w, h, r, look.lens, look.split, k].join('-');
  if (maps.has(key)) return maps.get(key);
  const id = 'lente' + maps.size,
    f = document.createElementNS(NS, 'filter'),
    s = look.lens * k,
    d = look.split * k;
  for (const [n, v] of Object.entries({
    id,
    x: 0,
    y: 0,
    width: w,
    height: h,
    filterUnits: 'userSpaceOnUse',
    'color-interpolation-filters': 'sRGB',
  }))
    f.setAttribute(n, v);
  const map = `<feImage href="${lensMap(w, h, r, Math.min(h * 0.42, 20 * k))}" x="0" y="0" width="${w}" height="${h}" result="m" preserveAspectRatio="none"/>`;
  const bend = (scale, out) =>
    `<feDisplacementMap in="SourceGraphic" in2="m" scale="${scale}" xChannelSelector="R" yChannelSelector="G"${out ? ` result="${out}"` : ''}/>`;
  const only = (from, n, out) =>
    `<feColorMatrix in="${from}" values="${[0, 1, 2].map(i => [0, 1, 2].map(j => (i === j && i === n ? 1 : 0)).join(' ') + ' 0 0').join(' ')} 0 0 0 1 0" result="${out}"/>`;
  // Prisma: vermelho, verde e azul entortam um pouco diferente.
  f.innerHTML =
    map +
    (d
      ? bend(s + d, 'r0') +
        only('r0', 0, 'r') +
        bend(s, 'g0') +
        only('g0', 1, 'g') +
        bend(s - d, 'b0') +
        only('b0', 2, 'b') +
        '<feBlend in="r" in2="g" mode="screen" result="rg"/><feBlend in="rg" in2="b" mode="screen"/>'
      : bend(s));
  defs.append(f);
  maps.set(key, id);
  return id;
}
export const glassLayers = '<i class="lens"></i><i class="film"></i><i class="glow"></i><i class="rim"></i>';
/** Ajusta a lente ao tamanho atual do elemento. */
export function fitGlass(el, look, alpha, k) {
  const w = el.offsetWidth,
    h = el.offsetHeight;
  if (!w || !h) return;
  const r = Math.min(parseFloat(getComputedStyle(el).borderTopLeftRadius) || 0, h / 2),
    id = filterFor(w, h, Math.round(r), look, k);
  el.querySelector(':scope>.lens').style.backdropFilter = `url(#${id}) blur(${look.blur * k}px) saturate(1.12)`;
  el.querySelector(':scope>.film').style.background = `rgb(${look.tint.join(' ')} / ${alpha})`;
  el.dataset.rim = look.rim;
}
/** O brilho acompanha o ponteiro só enquanto ele está sobre o vidro. */
export function followLight(root) {
  root.addEventListener('pointermove', e => {
    const el = e.target.closest?.('.glass');
    if (!el) return;
    const b = el.getBoundingClientRect(),
      x = (e.clientX - b.left) / b.width,
      y = (e.clientY - b.top) / b.height;
    el.style.setProperty('--mx', x * 100 + '%');
    el.style.setProperty('--my', y * 100 + '%');
    el.style.setProperty('--turn', Math.atan2(y - 0.5, x - 0.5) * 57.3 + 90 + 'deg');
  });
}
