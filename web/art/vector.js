// Desenha uma cena 3D como SVG: cada face visível vira um polígono de cantos arredondados, com sombra e luz chapadas.
import * as THREE from 'three';

const FACES = [
  [1, 0, 0],
  [-1, 0, 0],
  [0, 1, 0],
  [0, -1, 0],
  [0, 0, 1],
  [0, 0, -1],
];
const v = (x, y, z) => new THREE.Vector3(x, y, z);
const css = c => '#' + c.getHexString();

function corners(box, [nx, ny, nz]) {
  const { min: a, max: b } = box,
    ring = [
      [a, a],
      [b, a],
      [b, b],
      [a, b],
    ];
  if (nx) return ring.map(([p, q]) => v(nx > 0 ? b.x : a.x, p.y, q.z));
  if (ny) return ring.map(([p, q]) => v(p.x, ny > 0 ? b.y : a.y, q.z));
  return ring.map(([p, q]) => v(p.x, q.y, nz > 0 ? b.z : a.z));
}
const f1 = n => n.toFixed(1);
function rounded(pts, k) {
  return (
    pts
      .map((p, i) => {
        const a = pts[(i + 3) % 4],
          b = pts[(i + 1) % 4],
          to = (q, s = k) => [f1(p.x + (q.x - p.x) * s), f1(p.y + (q.y - p.y) * s)];
        return `${i ? 'L' : 'M'}${to(a)} Q${f1(p.x)},${f1(p.y)} ${to(b)}`;
      })
      .join(' ') + 'Z'
  );
}
function hull(points) {
  const s = [...points].sort((a, b) => a.x - b.x || a.y - b.y),
    cross = (o, a, b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
  const half = list => {
    const h = [];
    for (const p of list) {
      while (h.length > 1 && cross(h.at(-2), h.at(-1), p) <= 0) h.pop();
      h.push(p);
    }
    h.pop();
    return h;
  };
  return [...half(s), ...half(s.reverse())];
}

/** Devolve uma imagem pronta para o canvas, com fundo transparente. */
export async function sceneSvg(scene, cam, W, H) {
  scene.updateMatrixWorld(true);
  cam.updateMatrixWorld(true);
  cam.updateProjectionMatrix();
  const eye = cam.getWorldPosition(v()),
    look = cam.getWorldDirection(v()),
    ortho = cam.isOrthographicCamera;
  const screen = p => {
    const q = p.clone().project(cam);
    return { x: ((q.x + 1) / 2) * W, y: ((1 - q.y) / 2) * H };
  };
  const units = new Map();
  let sun = v(3, 9, 6),
    ground = null,
    shade = 0.3;
  scene.traverse(o => {
    if (o.isDirectionalLight && o.castShadow) sun = o.position.clone();
    if (!o.isMesh) return;
    if (o.material.isShadowMaterial) {
      ground = o.position.y;
      shade = o.material.opacity;
      return;
    }
    const unit = o.parent.userData.home ? o.parent : o;
    units.set(unit, [...(units.get(unit) || []), o]);
  });
  sun.normalize();
  const depth = u => {
    const p = u.getWorldPosition(v()).sub(eye);
    return ortho ? p.dot(look) : p.length();
  };
  const sorted = [...units].sort((a, b) => depth(b[0]) - depth(a[0]));
  let body = '',
    defs = '',
    shadow = '',
    n = 0;

  for (const [, meshes] of sorted)
    for (const m of meshes) {
      m.geometry.computeBoundingBox();
      const box = m.geometry.boundingBox,
        size = box.getSize(v()),
        flat = size.z < 0.1,
        ring = m.material.isMeshBasicMaterial;
      const turn = new THREE.Matrix3().getNormalMatrix(m.matrixWorld);
      if (ground !== null && !flat) {
        const pts = FACES.slice(0, 2)
          .flatMap(f => corners(box, f))
          .map(p => {
            p.applyMatrix4(m.matrixWorld);
            return screen(p.addScaledVector(sun, -(p.y - ground) / sun.y));
          });
        shadow += `M${hull(pts)
          .map(p => f1(p.x) + ',' + f1(p.y))
          .join('L')}Z`;
      }
      for (const face of flat ? [FACES[4]] : FACES) {
        const pts = corners(box, face).map(p => p.applyMatrix4(m.matrixWorld)),
          normal = v(...face)
            .applyMatrix3(turn)
            .normalize();
        const center = pts.reduce((a, p) => a.add(p), v()).multiplyScalar(0.25);
        if (normal.dot(ortho ? look : center.clone().sub(eye)) >= 0) continue;
        const path = rounded(pts.map(screen), ring ? 0.16 : flat ? 0.13 : 0.05),
          color = m.material.color;
        if (ring) {
          body += `<path d="${path}" fill="${css(color)}" fill-opacity=".09" stroke="${css(color)}" stroke-width="5"/>`;
          continue;
        }
        // Luz em tons chapados, com um degradê leve para dar volume.
        const k = 0.74 + 0.3 * Math.max(0, normal.dot(sun)),
          tone = t =>
            css(t > 1 ? color.clone().lerp(new THREE.Color('#fff'), t - 1) : color.clone().lerp(new THREE.Color('#1a0c36'), 1 - t));
        const id = 'g' + n++;
        defs += `<linearGradient id="${id}" x1="0" y1="0" x2="1" y2="1"><stop stop-color="${tone(k + 0.1)}"/><stop offset="1" stop-color="${tone(k - 0.06)}"/></linearGradient>`;
        body += `<path d="${path}" fill="url(#${id})"${flat ? '' : ` stroke="${tone(k - 0.1)}" stroke-width="1"`}/>`;
      }
    }
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="${W}" height="${H}" viewBox="0 0 ${W} ${H}"><defs>${defs}</defs>${shadow && `<path d="${shadow}" fill="#0a0418" opacity="${shade * 0.75}"/>`}<g stroke-linejoin="round">${body}</g></svg>`;
  const img = new Image();
  img.src = 'data:image/svg+xml,' + encodeURIComponent(svg);
  await img.decode();
  return img;
}
