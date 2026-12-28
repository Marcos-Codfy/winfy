// Teste do protótipo das roletas no Edge sem janela, com mouse e teclado de verdade.
// Uso: node teste.mjs [pasta para as imagens ou -]
import { spawn } from 'node:child_process';
import { mkdtempSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import * as M from './src/model.js';

const shots = process.argv[2] === '-' ? '' : process.argv[2], port = 9471;
const child = spawn('C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', ['--headless=new', '--allow-file-access-from-files', '--window-size=1300,1000', `--remote-debugging-port=${port}`, '--user-data-dir=' + mkdtempSync(join(tmpdir(), 'winfy-')), 'about:blank'], { stdio: 'ignore' });
const wait = ms => new Promise(r => setTimeout(r, ms));
let passed = 0, failed = 0; const check = (name, ok, extra = '') => { ok ? passed++ : failed++; if (!ok) console.log('FALHOU', name, JSON.stringify(extra)); };

// ---- regras, sem tela ----
for (const shape in M.SHAPES) for (let n = 3; n <= 8; n++) {
  const mid = (M.SHAPES[shape].outer + M.SHAPES[shape].inner) / 2;
  for (let i = 0; i < n; i++) for (const d of [mid, 900]) { const a = M.angleOf(i, n, shape) * Math.PI / 180; const got = M.sliceAt(Math.cos(a) * d, Math.sin(a) * d, n, shape); check(`${shape} ${n}: fatia ${i} a ${d}px`, got === i, got); }
  check(`${shape} ${n}: o meio cancela`, M.sliceAt(3, -4, n, shape) === -1);
}
check('leque: para baixo cancela', M.sliceAt(0, 200, 6, 'leque') === -1);
check('nunca oferece o próprio formato', M.FILES.every(f => M.formatsFor(f).every(x => x.id !== M.extOf(f.name)) && M.formatsFor(f).length >= 3));
check('áudio comprimido avisa que não recupera', M.formatsFor({ name: 'a.mp3', kind: 'audio' }).find(f => f.id === 'wav').note.includes('Não recupera'));
check('não apaga arquivo que já existe', M.newName('a.b.mov', 'mp4', ['a.b.mp4', 'a.b (2).mp4']) === 'a.b (3).mp4');

let tab; for (let i = 0; i < 60 && !tab; i++) { await wait(200); tab = await fetch(`http://127.0.0.1:${port}/json`).then(r => r.json()).then(l => l.find(t => t.type === 'page')).catch(() => null); }
const ws = new WebSocket(tab.webSocketDebuggerUrl); await new Promise(r => ws.onopen = r);
let id = 0; const open = new Map(), problems = [];
ws.onmessage = e => { const m = JSON.parse(e.data); if (m.id) { open.get(m.id)(m); open.delete(m.id); } else if (m.method === 'Runtime.exceptionThrown') problems.push(m.params.exceptionDetails.exception?.description); };
const cdp = (method, params = {}) => new Promise(r => { open.set(++id, r); ws.send(JSON.stringify({ id, method, params })); });
const js = async code => { const { result } = await cdp('Runtime.evaluate', { expression: `(async()=>{${code}})()`, awaitPromise: true, returnByValue: true }); if (result.exceptionDetails) throw new Error(result.exceptionDetails.exception?.description || code); return result.result.value; };
const key = async (k, code, vk, modifiers = 0) => { for (const type of ['rawKeyDown', 'keyUp']) await cdp('Input.dispatchKeyEvent', { type, key: k, code, windowsVirtualKeyCode: vk, modifiers }); await wait(60); };
const quote = () => key("'", 'Backquote', 192), tools = () => key(' ', 'Space', 32, 2);
const at = sel => js(`const b=document.querySelector(${JSON.stringify(sel)}).getBoundingClientRect();return [b.left+b.width/2,b.top+b.height/2]`);
const mouse = (type, [x, y], held) => cdp('Input.dispatchMouseEvent', { type, x, y, button: type === 'mouseMoved' && !held ? 'none' : 'left', buttons: held ? 1 : 0, clickCount: 1 });
const click = async p => { if (typeof p === 'string') p = await at(p); await mouse('mouseMoved', p); await mouse('mousePressed', p, true); await mouse('mouseReleased', p); await wait(80); };
const clip = async name => { if (!shots) return; const c = await js(`const b=document.querySelector('#stage').getBoundingClientRect();return{x:b.left+scrollX,y:b.top+scrollY,width:b.width,height:b.height,scale:1}`); writeFileSync(join(shots, name + '.png'), Buffer.from((await cdp('Page.captureScreenshot', { clip: c, captureBeyondViewport: true })).result.data, 'base64')); };
const names = () => js(`return roletas.files.map(f=>f.name)`), file = n => `.file:nth-child(${n}) .plate`;
try {
  await cdp('Page.enable'); await cdp('Runtime.enable'); await cdp('Page.navigate', { url: pathToFileURL(resolve('index.html')).href });
  for (let i = 0; i < 60 && !await js(`return 'ready' in (document.body?.dataset||{})`); i++) await wait(100);
  await wait(200); if (shots) writeFileSync(join(shots, 'pagina.png'), Buffer.from((await cdp('Page.captureScreenshot', { captureBeyondViewport: true })).result.data, 'base64'));

  // segurar sem a tecla não faz nada
  let p = await at(file(1)); await mouse('mouseMoved', p); await mouse('mousePressed', p, true); await mouse('mouseMoved', [p[0] + 80, p[1] + 60], true); await mouse('mouseReleased', [p[0] + 80, p[1] + 60]);
  check('sem a tecla nada converte', !await js(`return roletas.wheel||roletas.held`) && (await names()).length === 5);
  await quote(); check("apóstrofo sozinho não abre nada pelo mouse", !await js(`return roletas.wheel?.drag`)); await key('Escape', 'Escape', 27);

  for (const shape of ['anel', 'leque', 'gotas']) {
    await js(`roletas.set('shape','${shape}')`); const before = await names();
    p = await at(file(1)); await mouse('mouseMoved', p); await mouse('mousePressed', p, true); await quote(); await wait(450);
    check(shape + ': abre segurando o arquivo', await js(`return roletas.wheel?.drag===true&&roletas.wheel.index===-1`), await js(`return roletas.wheel&&roletas.wheel.index`));
    const target = await at('.item[data-i="1"]'); await mouse('mouseMoved', [(p[0] + target[0]) / 2, (p[1] + target[1]) / 2], true); await mouse('mouseMoved', target, true); await wait(320);
    check(shape + ': fatia certa sob o ponteiro', await js(`return roletas.wheel.index`) === 1); await clip(shape + '-converter');
    check(shape + ': o vidro enxerga o fundo', await js(`return [...document.querySelectorAll('.lens')].every(l=>{for(let e=l.parentElement;e&&e.id!=='stage';e=e.parentElement){const c=getComputedStyle(e);if(c.filter!=='none'||c.opacity!=='1'||c.clipPath!=='none')return false}return getComputedStyle(l).backdropFilter.includes('url')})`));
    check(shape + ': cabe na área', await js(`const s=document.querySelector('#stage').getBoundingClientRect();return [...document.querySelectorAll('.item,.hub')].every(e=>{const b=e.getBoundingClientRect();return b.left>=s.left&&b.right<=s.right&&b.top>=s.top&&b.bottom<=s.bottom})`));
    check(shape + ': texto dentro do meio', await js(`return [...document.querySelectorAll('.hub .in,.hub .in *')].every(e=>e.scrollWidth<=e.clientWidth+1||getComputedStyle(e).display==='inline')&&document.querySelector('.hub .in').offsetHeight<=document.querySelector('.hub').offsetHeight-14`));
    await mouse('mouseReleased', target); await wait(500);
    const mid = await names(); check(shape + ': arquivo novo na mesma pasta', mid.length === before.length + 1 && !await js(`return !!roletas.wheel`), mid);
    if (shape === 'anel') await clip('convertendo'); await wait(1700);
    check(shape + ': termina e avisa', await js(`return roletas.files.every(f=>f.progress===undefined)&&document.querySelector('#toast').textContent.includes('pronto')`));
    await click('#toast button'); check(shape + ': desfazer remove', (await names()).length === before.length); await wait(350);

    await mouse('mouseMoved', [760, 480]); await tools(); await wait(500); check(shape + ': Ctrl + Espaço abre as ferramentas', await js(`return document.querySelectorAll('.wheel:not(.leaving) .item').length`) === 8);
    await mouse('mouseMoved', await at('.item[data-i="6"]')); await wait(320); await clip(shape + '-ferramentas');
    check(shape + ': letras não se cobrem', await js(`const r=[...document.querySelectorAll('.wheel:not(.leaving) .item small')].map(e=>e.getBoundingClientRect());return r.every((a,i)=>r.every((b,j)=>i===j||a.right<=b.left||b.right<=a.left||a.bottom<=b.top||b.bottom<=a.top))`));
    await click('.item[data-i="6"]'); check(shape + ': ferramenta liga', await js(`return roletas.active.has('awake')`)); await tools(); await key('7', 'Digit7', 55); check(shape + ': número escolhe e desliga', !await js(`return roletas.active.has('awake')`)); await wait(300);
  }
  // cancelar
  p = await at(file(2)); await mouse('mouseMoved', p); await mouse('mousePressed', p, true); await quote(); await wait(300); const total = (await names()).length;
  await js(`roletas.point(0,0)`); const hub = await at('.hub'); await mouse('mouseMoved', hub, true); await mouse('mouseReleased', hub); check('soltar no meio cancela', (await names()).length === total && !await js(`return !!roletas.wheel`));
  // só teclado
  await js(`document.querySelector('.file:nth-child(3) .grab').focus()`); await quote(); await key('ArrowRight', 'ArrowRight', 39); await key('ArrowRight', 'ArrowRight', 39); await key('Enter', 'Enter', 13); await wait(250);
  check('teclado converte', (await names()).length === total + 1 && (await names()).includes('capa.webp'), await names());
  await click('.stop'); check('cancelar no meio tira o arquivo', (await names()).length === total); 
  await tools(); await key('Escape', 'Escape', 27); check('Esc fecha', !await js(`return !!roletas.wheel`)); await tools(); await tools(); check('atalho de novo fecha', !await js(`return !!roletas.wheel`));
  // contraste em todos os vidros
  for (const look of ['cristal', 'fosco', 'aurora', 'prisma', 'onix', 'leite', 'basico']) { await js(`roletas.set('shape','anel');roletas.set('look','${look}')`); await click('#try-tools'); await wait(430); await js(`roletas.select(2)`); await wait(260); check('abre no vidro ' + look, await js(`return !!document.querySelector('.wheel:not(.leaving) .film').style.background`)); await clip('vidro-' + look); await key('Escape', 'Escape', 27); }
  await cdp('Emulation.setDeviceMetricsOverride', { width: 390, height: 844, deviceScaleFactor: 1, mobile: false }); await wait(200); check('sem rolagem lateral em tela estreita', await js(`return document.documentElement.scrollWidth<=innerWidth`), await js(`return document.documentElement.scrollWidth`));
  check('nenhum erro na página', !problems.length, problems);
} catch (e) { failed++; console.log('PAROU', e.message); }
console.log(passed + ' ok, ' + failed + ' falhas'); ws.close(); child.kill(); process.exit(failed ? 1 : 0);
