// Papéis de parede da Codfy, renderizados em 3D e devolvidos como canvas de 1920x1080.
import * as THREE from 'three';
import { RoundedBoxGeometry } from 'three/examples/jsm/geometries/RoundedBoxGeometry.js';
import { sceneSvg } from './vector.js';
import { BRAND, WALLPAPERS } from '../model/wallpapers.js';
import { RoomEnvironment } from 'three/examples/jsm/environments/RoomEnvironment.js';

const W = 1920,
  H = 1080;
const FACES = [
  [[1, 0, 0], BRAND.tangerine],
  [[-1, 0, 0], BRAND.yellow],
  [[0, 1, 0], BRAND.cyan],
  [[0, -1, 0], BRAND.indigo],
  [[0, 0, 1], BRAND.violet],
  [[0, 0, -1], BRAND.paper],
];
const rng = seed => () => ((seed = (seed * 16807) % 2147483647) - 1) / 2147483646;

const renderers = {};
function gl(pixel) {
  return (renderers[+pixel] ??= (p => {
    const r = new THREE.WebGLRenderer({ antialias: !p, alpha: true, preserveDrawingBuffer: true });
    r.shadowMap.enabled = true;
    r.shadowMap.type = THREE.PCFSoftShadowMap;
    if (!p) {
      r.toneMapping = THREE.NeutralToneMapping;
      r.env = new THREE.PMREMGenerator(r).fromScene(new RoomEnvironment(), 0.04).texture;
    }
    return r;
  })(pixel));
}
/** Devolve a memória de vídeo. O próximo desenho liga o motor de novo. */
export function rest() {
  for (const k in renderers) {
    const r = renderers[k];
    r.env?.dispose();
    r.dispose();
    r.forceContextLoss();
    r.domElement.width = r.domElement.height = 0;
    delete renderers[k];
  }
}

const MOVES = [
  ['x', 1, 1],
  ['y', 1, 1],
  ['z', 1, -1],
  ['x', -1, 1],
  ['y', -1, -1],
  ['z', -1, 1],
  ['y', 1, 1],
];
const unit = { x: new THREE.Vector3(1, 0, 0), y: new THREE.Vector3(0, 1, 0), z: new THREE.Vector3(0, 0, 1) };

function turn(cubies, axis, layer, angle, snap = true) {
  const q = new THREE.Quaternion().setFromAxisAngle(unit[axis], angle);
  for (const c of cubies)
    if (Math.round(c.userData.home[axis]) === layer) {
      c.position.applyQuaternion(q);
      c.quaternion.premultiply(q);
      if (snap) {
        c.position.round();
        c.userData.home.copy(c.position);
      }
    }
}

// O cubo mágico: 27 peças, embaralhado, com uma camada no meio do giro.
function cube({ body, sticker, moves = MOVES, twist = 0.5 }) {
  const cubies = [];
  const bodyGeo = new RoundedBoxGeometry(0.98, 0.98, 0.98, 5, 0.1);
  for (let x = -1; x < 2; x++)
    for (let y = -1; y < 2; y++)
      for (let z = -1; z < 2; z++) {
        const g = new THREE.Group();
        g.add(new THREE.Mesh(bodyGeo, body));
        for (const [n, color] of FACES)
          if (n[0] * x + n[1] * y + n[2] * z === 1) {
            const s = sticker(color, [x, y, z]);
            const v = new THREE.Vector3(...n);
            s.position.copy(v).multiplyScalar(0.487);
            s.quaternion.setFromUnitVectors(unit.z, v);
            g.add(s);
          }
        g.position.set(x, y, z);
        g.userData.home = g.position.clone();
        cubies.push(g);
      }
  for (const [a, l, d] of moves) turn(cubies, a, l, (d * Math.PI) / 2);
  if (twist) turn(cubies, 'y', 1, twist, false);
  const group = new THREE.Group();
  group.add(...cubies);
  group.traverse(o => {
    o.castShadow = o.receiveShadow = true;
  });
  return group;
}

const stickerGeo = new RoundedBoxGeometry(0.82, 0.82, 0.05, 4, 0.024);
const glossy = (color, extra = {}) =>
  new THREE.MeshPhysicalMaterial({ color, roughness: 0.42, clearcoat: 0.35, clearcoatRoughness: 0.2, ...extra });
const glossySticker = color => new THREE.Mesh(stickerGeo, glossy(color));
const darkBody = () => new THREE.MeshPhysicalMaterial({ color: '#0b0714', roughness: 0.35, clearcoat: 0.6 });

function light(scene, color, power, pos, shadow) {
  const l = new THREE.DirectionalLight(color, power);
  l.position.set(...pos);
  if (shadow) {
    l.castShadow = true;
    l.shadow.mapSize.set(2048, 2048);
    l.shadow.radius = 5;
    l.shadow.bias = -0.0004;
    Object.assign(l.shadow.camera, { left: -9, right: 9, top: 9, bottom: -9, far: 40 });
  }
  scene.add(l);
}

function floor(scene, y, opacity) {
  const m = new THREE.Mesh(new THREE.PlaneGeometry(80, 80), new THREE.ShadowMaterial({ opacity }));
  m.rotation.x = -Math.PI / 2;
  m.position.y = y;
  m.receiveShadow = true;
  scene.add(m);
}

function studio(env = 0.5) {
  const scene = new THREE.Scene();
  if (!vector) scene.environment = gl(false).env; // o acabamento vetorial não usa o motor 3D
  scene.environmentIntensity = env;
  const cam = new THREE.PerspectiveCamera(26, W / H, 0.1, 200);
  return { scene, cam };
}

// O deslocamento do quadro leva o objeto para a direita sem distorcer a perspectiva.
let vector = false; // acabamento: 3D ou desenho vetorial
function shoot(scene, cam, exposure = 1, shift = 415) {
  cam.setViewOffset(W, H, -shift, 0, W, H);
  if (vector) return sceneSvg(scene, cam, W, H);
  const r = gl(false);
  r.toneMappingExposure = exposure;
  r.setSize(W * 2, H * 2, false); // dobro do tamanho final: bordas limpas na redução
  r.render(scene, cam);
  return r.domElement;
}

// As cenas são compostas com a arte à direita; "offset" leva tudo para o centro.
let offset = 0;
function page(paint) {
  const c = document.createElement('canvas');
  c.width = W;
  c.height = H;
  const ctx = c.getContext('2d');
  ctx.translate(-offset, 0);
  ctx.imageSmoothingQuality = 'high';
  paint(ctx);
  return c;
}
function glow(ctx, x, y, r, color, alpha) {
  const g = ctx.createRadialGradient(x, y, 0, x, y, r);
  const hex = a =>
    color +
    Math.round(a * 255)
      .toString(16)
      .padStart(2, '0');
  g.addColorStop(0, hex(alpha));
  g.addColorStop(0.5, hex(alpha * 0.35));
  g.addColorStop(1, hex(0));
  ctx.fillStyle = g;
  ctx.fillRect(0, 0, W * 2, H);
}
// Ruído leve: evita faixas visíveis nos degradês escuros.
function grain(ctx, amount) {
  if (vector) return;
  const img = ctx.getImageData(0, 0, W, H),
    d = img.data,
    rand = rng(7);
  for (let i = 0; i < d.length; i += 4) {
    const n = (rand() - 0.5) * amount;
    d[i] += n;
    d[i + 1] += n;
    d[i + 2] += n;
  }
  ctx.putImageData(img, 0, 0);
}
function wordmark(ctx, x, y, size, dark) {
  ctx.font = `600 ${size}px Sora`;
  ctx.letterSpacing = `${size * 0.06}px`;
  ctx.textBaseline = 'alphabetic';
  const parts = [
    ['cod', dark ? BRAND.paper : '#2A1250'],
    ['f', BRAND.tangerine],
    ['y', dark ? BRAND.cyan : BRAND.violet],
  ];
  let cx = x - ctx.measureText('codfy').width / 2;
  for (const [t, color] of parts) {
    ctx.fillStyle = color;
    ctx.fillText(t, cx, y);
    cx += ctx.measureText(t).width;
  }
}

async function signature() {
  const { scene, cam } = studio(0.32);
  const c = cube({ body: darkBody(), sticker: glossySticker });
  c.position.set(0, 0.25, 0);
  c.rotation.set(0.04, -0.62, 0);
  scene.add(c);
  floor(scene, -1.32, 0.55);
  light(scene, '#ffffff', 2.1, [3, 9, 6], true);
  light(scene, BRAND.violet, 5, [-8, 3, 2]);
  light(scene, BRAND.tangerine, 2.5, [9, 1, -5]);
  cam.position.set(0, 5.6, 14.5);
  cam.lookAt(0, 0.1, 0);
  const shot = await shoot(scene, cam, 1.05);
  return page(ctx => {
    ctx.fillStyle = '#0c0618';
    ctx.fillRect(0, 0, W * 2, H);
    glow(ctx, 1380, 430, 1000, BRAND.violet, 0.55);
    glow(ctx, 1850, 900, 700, BRAND.tangerine, 0.16);
    glow(ctx, 0, 1080, 800, '#2b1261', 0.6);
    grain(ctx, 3);
    ctx.drawImage(shot, 0, 0, W, H);
    wordmark(ctx, 1375, 950, 34, true);
  });
}

async function neon() {
  const { scene, cam } = studio(0.14);
  const ring = new THREE.Shape(),
    hole = new THREE.Path();
  const rr = (p, s, r) => {
    p.moveTo(-s + r, -s);
    p.lineTo(s - r, -s);
    p.quadraticCurveTo(s, -s, s, -s + r);
    p.lineTo(s, s - r);
    p.quadraticCurveTo(s, s, s - r, s);
    p.lineTo(-s + r, s);
    p.quadraticCurveTo(-s, s, -s, s - r);
    p.lineTo(-s, -s + r);
    p.quadraticCurveTo(-s, -s, -s + r, -s);
  };
  rr(ring, 0.4, 0.13);
  rr(hole, 0.355, 0.1);
  ring.holes.push(hole);
  const geo = new THREE.ShapeGeometry(ring, 10);
  const c = cube({
    body: new THREE.MeshPhysicalMaterial({ color: '#08060c', roughness: 0.22, clearcoat: 1 }),
    twist: 0.55,
    sticker: () => {
      const m = new THREE.Mesh(geo, new THREE.MeshBasicMaterial({ toneMapped: false }));
      m.name = 'ring';
      return m;
    },
  });
  c.position.set(0, 0.25, 0);
  c.rotation.set(0.04, -0.62, 0);
  scene.add(c);
  c.updateMatrixWorld(true);
  const p = new THREE.Vector3();
  c.traverse(o => {
    if (o.name !== 'ring') return;
    o.translateZ(0.012);
    o.getWorldPosition(p);
    // Onda RGB na diagonal, igual à do ponteiro.
    o.material.color.setHSL((((p.x * 0.13 - (p.y - 0.25) * 0.17 + 0.62) % 1) + 1) % 1, 0.78, 0.57);
  });
  light(scene, '#8fa0ff', 0.8, [-5, 8, 6]);
  cam.position.set(0, 5.6, 14.5);
  cam.lookAt(0, 0.1, 0);
  const shot = await shoot(scene, cam);
  return page(ctx => {
    ctx.fillStyle = '#0b0912';
    ctx.fillRect(0, 0, W * 2, H);
    glow(ctx, 1400, 480, 900, '#2b1a55', 0.38);
    grain(ctx, 3);
    ctx.drawImage(shot, 0, 0, W, H);
    ctx.globalCompositeOperation = 'lighter';
    for (const [b, a] of vector
      ? []
      : [
          [5, 0.16],
          [22, 0.12],
        ]) {
      ctx.filter = `blur(${b}px)`;
      ctx.globalAlpha = a;
      ctx.drawImage(shot, 0, 0, W, H);
    }
    ctx.filter = 'none';
    ctx.globalAlpha = 1;
    ctx.globalCompositeOperation = 'source-over';
    wordmark(ctx, 1375, 950, 34, true);
  });
}

async function exploded() {
  const { scene, cam } = studio(0.32),
    rand = rng(42);
  const c = cube({ body: darkBody(), sticker: glossySticker, twist: 0 });
  for (const k of c.children) {
    const far = Math.max(0, k.position.x + k.position.y + 1) * 0.32;
    k.position.multiplyScalar(1.22 + far);
    k.rotateX((rand() - 0.5) * far * 1.5);
    k.rotateY((rand() - 0.5) * far * 1.5);
  }
  c.position.set(0, -0.1, 0);
  c.rotation.set(0.35, -0.6, 0.08);
  c.scale.setScalar(0.8);
  scene.add(c);
  light(scene, '#ffffff', 2.1, [2, 9, 8], true);
  light(scene, BRAND.violet, 6, [-8, 2, 2]);
  light(scene, BRAND.cyan, 1.6, [8, -4, 3]);
  cam.position.set(0, 1.2, 15.5);
  cam.lookAt(0, 0, 0);
  const shot = await shoot(scene, cam, 1.05);
  return page(ctx => {
    const g = ctx.createLinearGradient(0, 0, W, H);
    g.addColorStop(0, '#0d0719');
    g.addColorStop(0.55, '#26104f');
    g.addColorStop(1, '#5a2196');
    ctx.fillStyle = g;
    ctx.fillRect(0, 0, W * 2, H);
    glow(ctx, 1500, 420, 700, BRAND.tangerine, 0.18);
    grain(ctx, 3);
    ctx.drawImage(shot, 0, 0, W, H);
    wordmark(ctx, 1340, 975, 32, true);
  });
}

async function pixel() {
  const PW = 480,
    PH = 270,
    scene = new THREE.Scene(),
    rand = rng(11);
  const flat = color => new THREE.MeshLambertMaterial({ color });
  const box = (s, color, x, y, z, h = s) => {
    const m = new THREE.Mesh(new THREE.BoxGeometry(s, h, s), flat(color));
    m.position.set(x, y, z);
    m.castShadow = m.receiveShadow = true;
    scene.add(m);
    return m;
  };
  const c = cube({ body: flat('#160c2a'), twist: 0, sticker: color => new THREE.Mesh(new THREE.BoxGeometry(0.8, 0.8, 0.06), flat(color)) });
  c.traverse(o => {
    if (o.isMesh && o.material.color.getHexString() === '160c2a') o.geometry = new THREE.BoxGeometry(1, 1, 1);
  });
  c.position.y = 1.5;
  scene.add(c);
  // Ilha de blocos sob o cubo.
  for (let x = -4; x <= 4; x++)
    for (let z = -4; z <= 4; z++) {
      const d = Math.abs(x) + Math.abs(z) + rand() * 1.6;
      if (d > 6.6) continue;
      const h = Math.max(0.6, 3.4 - d * 0.5 + rand() * 0.8);
      box(1, ['#5a22a0', '#6a2ab4', '#4d1c8c'][Math.floor(rand() * 3)], x, -h / 2, z, h);
      if (d > 3.4 && rand() < 0.15) box(0.5, [BRAND.cyan, BRAND.tangerine, BRAND.yellow][Math.floor(rand() * 3)], x, 0.25, z);
    }
  for (const [x, y, z, s, k] of [
    [-4.6, 3.6, 1, 0.7, 'cyan'],
    [4.2, 4.6, -2, 0.9, 'tangerine'],
    [3.8, 0.9, 4.4, 0.5, 'yellow'],
    [-2.5, 5, -3, 0.5, 'violet'],
    [5.6, 2.2, 0.6, 0.5, 'paper'],
  ])
    box(s, BRAND[k], x, y, z);
  scene.add(new THREE.AmbientLight('#b9a6ff', 1.3));
  light(scene, '#fff4e6', 3.2, [3, 10, 6], true);
  scene.children.at(-1).shadow.radius = 1;
  const view = 6.3,
    cam = new THREE.OrthographicCamera((-view * PW) / PH, (view * PW) / PH, view, -view, 0.1, 100);
  cam.position.set(10, 8.16, 10);
  cam.lookAt(0, 1.1, 0);
  cam.setViewOffset(PW, PH, -92, 2, PW, PH);
  let shot;
  if (vector) {
    cam.setViewOffset(PW, PH, -92, 2, PW, PH);
    shot = await sceneSvg(scene, cam, W, H);
  } else {
    const r = gl(true);
    r.setSize(PW, PH, false);
    r.render(scene, cam);
    shot = r.domElement;
  }
  return page(ctx => {
    ctx.imageSmoothingEnabled = false;
    const bands = ['#0e0720', '#120926', '#170b30', '#1d0e3c', '#241149', '#2c1457'];
    bands.forEach((b, i) => {
      ctx.fillStyle = b;
      ctx.fillRect(0, i * 180, W * 2, 180);
    });
    for (let i = 0; i < 150; i++) {
      ctx.fillStyle = ['#ffffff66', '#00F5D488', '#a77be8aa'][i % 3];
      const s = rand() < 0.15 ? 8 : 4;
      ctx.fillRect(Math.floor(rand() * 600) * 4, Math.floor(rand() * 200) * 4, s, s);
    }
    ctx.drawImage(shot, 0, 0, W, H);
    pixelWord(ctx, 1290, 948, 5);
  });
}

const GLYPHS = {
  c: ['....', '....', '.###', '#...', '#...', '#...', '.###'],
  o: ['....', '....', '.##.', '#..#', '#..#', '#..#', '.##.'],
  d: ['...#', '...#', '.###', '#..#', '#..#', '#..#', '.###'],
  f: ['.##', '#..', '###', '#..', '#..', '#..', '#..'],
  y: ['....', '....', '#..#', '#..#', '#..#', '.###', '...#', '.##.'],
};
const LETTERS = [
  ['c', BRAND.paper],
  ['o', BRAND.paper],
  ['d', BRAND.paper],
  ['f', BRAND.tangerine],
  ['y', BRAND.cyan],
];
function eachPixel(visit) {
  let x0 = 0;
  for (const [ch, color] of LETTERS) {
    GLYPHS[ch].forEach((row, y) => [...row].forEach((v, x) => v === '#' && visit(x0 + x, y, color, ch)));
    x0 += GLYPHS[ch][0].length + 1;
  }
}
function pixelWord(ctx, x, y, s) {
  eachPixel((px, py, color) => {
    ctx.fillStyle = color;
    ctx.fillRect(x + px * s, y + py * s, s, s);
  });
}

async function voxelWord() {
  const { scene, cam } = studio(0.35),
    geo = new RoundedBoxGeometry(0.94, 0.94, 0.94, 4, 0.12),
    g = new THREE.Group();
  const tint = { c: BRAND.violet, o: BRAND.violet, d: BRAND.violet, f: BRAND.tangerine, y: BRAND.cyan };
  const mats = Object.fromEntries(Object.entries(tint).map(([k, v]) => [k, glossy(v)])),
    back = glossy('#1b0d36');
  eachPixel((x, y, _, ch) => {
    for (const z of [0, 1]) {
      const m = new THREE.Mesh(geo, z ? mats[ch] : back);
      m.position.set(x - 11.5, 7 - y, z);
      m.castShadow = m.receiveShadow = true;
      g.add(m);
    }
  });
  g.scale.setScalar(0.22);
  g.position.set(-0.3, -0.6, 0);
  g.rotation.y = -0.32;
  scene.add(g);
  const c = cube({ body: darkBody(), sticker: glossySticker, twist: 0.4 });
  c.scale.setScalar(0.27);
  c.position.set(2.45, -0.75, 1.6);
  c.rotation.y = 0.5;
  scene.add(c);
  floor(scene, -1.16, 0.5);
  light(scene, '#ffffff', 2.1, [-3, 8, 7], true);
  light(scene, BRAND.violet, 5, [-8, 2, 1]);
  light(scene, BRAND.tangerine, 3, [9, 2, -3]);
  cam.position.set(0, 3.4, 14.5);
  cam.lookAt(0, 0.1, 0);
  const shot = await shoot(scene, cam, 1.1, 340);
  return page(ctx => {
    ctx.fillStyle = BRAND.space;
    ctx.fillRect(0, 0, W * 2, H);
    glow(ctx, 1300, 380, 1000, BRAND.violet, 0.5);
    glow(ctx, 1500, 1080, 700, '#2b1261', 0.8);
    grain(ctx, 3);
    ctx.drawImage(shot, 0, 0, W, H);
  });
}

async function paper() {
  const { scene, cam } = studio(0.5);
  const c = cube({ body: new THREE.MeshPhysicalMaterial({ color: '#cfc8da', roughness: 0.55, clearcoat: 0.25 }), sticker: glossySticker });
  c.position.set(0, 0.25, 0);
  c.rotation.set(0.04, -0.62, 0);
  scene.add(c);
  floor(scene, -1.32, 0.3);
  light(scene, '#fff6ec', 1.35, [-3, 9, 6], true);
  light(scene, '#c9b8ee', 1, [8, 3, 3]);
  cam.position.set(0, 5.6, 14.5);
  cam.lookAt(0, 0.1, 0);
  const shot = await shoot(scene, cam, 0.82);
  return page(ctx => {
    ctx.fillStyle = '#8f85a6';
    ctx.fillRect(0, 0, W * 2, H);
    glow(ctx, 1380, 430, 950, '#cdc4db', 0.85);
    glow(ctx, 300, 700, 900, '#5d4a86', 0.55);
    grain(ctx, 3);
    ctx.drawImage(shot, 0, 0, W, H);
    wordmark(ctx, 1375, 950, 34, false);
  });
}

const MAKERS = [signature, neon, exploded, pixel, voxelWord, paper]; // na ordem de WALLPAPERS

/** Desenha um papel de parede. right: arte à direita; svg: acabamento vetorial. */
export async function draw(index, { right, svg }) {
  offset = right ? 0 : WALLPAPERS[index].center;
  vector = svg;
  return MAKERS[index]();
}
