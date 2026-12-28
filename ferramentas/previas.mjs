// Gera os papéis de parede em ui/fundos: PNG para o Windows, JPG para a prévia e miniatura. Rode depois de mudar um desenho.
// Uso: node ferramentas/previas.mjs DESENHO.js   (pacote de web/art/drawing.js feito com o esbuild)
import { spawn, execFileSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

const edge = 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',
  port = 9388,
  out = resolve('ui/fundos'),
  profile = mkdtempSync(join(tmpdir(), 'winfy-'));
const child = spawn(
  edge,
  ['--headless=new', '--allow-file-access-from-files', `--remote-debugging-port=${port}`, '--user-data-dir=' + profile, 'about:blank'],
  { stdio: 'ignore' },
);
const wait = ms => new Promise(r => setTimeout(r, ms));
try {
  let tab;
  for (let i = 0; i < 60 && !tab; i++) {
    await wait(200);
    tab = await fetch(`http://127.0.0.1:${port}/json`)
      .then(r => r.json())
      .then(l => l.find(t => t.type === 'page'))
      .catch(() => null);
  }
  const ws = new WebSocket(tab.webSocketDebuggerUrl);
  await new Promise(r => (ws.onopen = r));
  let id = 0;
  const open = new Map();
  ws.onmessage = e => {
    const m = JSON.parse(e.data);
    open.get(m.id)?.(m);
    open.delete(m.id);
  };
  const cdp = (method, params = {}) =>
    new Promise(r => {
      open.set(++id, r);
      ws.send(JSON.stringify({ id, method, params }));
    });
  const js = async code => {
    const { result } = await cdp('Runtime.evaluate', { expression: `(async()=>{${code}})()`, awaitPromise: true, returnByValue: true });
    if (result.exceptionDetails) throw new Error(result.exceptionDetails.exception?.description);
    return result.result.value;
  };
  const page = join(profile, 'pagina.html');
  writeFileSync(page, `<!doctype html><script src="${pathToFileURL(resolve(process.argv[2]))}"></script>`);
  await cdp('Page.navigate', { url: pathToFileURL(page).href });
  for (let i = 0; i < 50 && !(await js('return !!window.winfyDrawing')); i++) await wait(100);
  const list = await js('return winfyDrawing.VARIANTS.map(c=>[winfyDrawing.keyOf(c),c])');
  mkdirSync(out, { recursive: true });
  for (const [key, c] of list) {
    const [full, big, small] = await js(
      `const c=await winfyDrawing.paint(${JSON.stringify(c)}),s=document.createElement('canvas');s.width=640;s.height=360;const g=s.getContext('2d');g.imageSmoothingQuality='high';g.drawImage(c,0,0,640,360);const r=[c.toDataURL('image/png').slice(22),c.toDataURL('image/jpeg',.9).slice(23),s.toDataURL('image/jpeg',.84).slice(23)];c.width=c.height=0;return r`,
    );
    writeFileSync(join(out, key + '.png'), Buffer.from(full, 'base64'));
    writeFileSync(join(out, key + '.jpg'), Buffer.from(big, 'base64'));
    writeFileSync(join(out, key + '-p.jpg'), Buffer.from(small, 'base64'));
  }
  const wanted = new Set(list.flatMap(([k]) => [k + '.png', k + '.jpg', k + '-p.jpg']));
  for (const f of readdirSync(out)) if (!wanted.has(f)) rmSync(join(out, f)); // versões antigas
  console.log(list.length + ' fundos prontos');
} finally {
  try {
    execFileSync('taskkill', ['/PID', child.pid, '/T', '/F'], { stdio: 'ignore' });
  } catch {
    /* já fechou */
  }
  await wait(500);
  try {
    rmSync(profile, { recursive: true, force: true, maxRetries: 5, retryDelay: 200 });
  } catch {
    /* pasta temporária */
  }
  process.exit();
}
