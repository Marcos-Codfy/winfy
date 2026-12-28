// Teste do protótipo da bandeja no Edge sem janela, com cliques reais.
// Uso: node teste.mjs [pasta para as imagens ou -] [uso | cubo | real | pixels]. Sem a parte, roda tudo; as partes podem rodar ao mesmo tempo.
import { spawn } from 'node:child_process';
import { mkdtempSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

const edge = 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', shots = process.argv[2] === '-' ? '' : process.argv[2], part = process.argv[3], port = 9392 + ['uso', 'cubo', 'real', 'pixels'].indexOf(part) + 1;
const runs = name => !part || part === name;
const child = spawn(edge, ['--headless=new', '--allow-file-access-from-files', '--window-size=1300,1500', `--remote-debugging-port=${port}`, '--user-data-dir=' + mkdtempSync(join(tmpdir(), 'winfy-')), 'about:blank'], { stdio: 'ignore' });
const wait = ms => new Promise(r => setTimeout(r, ms));
let tab; for (let i = 0; i < 60 && !tab; i++) { await wait(200); tab = await fetch(`http://127.0.0.1:${port}/json`).then(r => r.json()).then(l => l.find(t => t.type === 'page')).catch(() => null); }
const ws = new WebSocket(tab.webSocketDebuggerUrl); await new Promise(r => ws.onopen = r);
let id = 0; const open = new Map(), problems = [];
ws.onmessage = e => { const m = JSON.parse(e.data); if (m.id) { open.get(m.id)(m); open.delete(m.id); } else if (m.method === 'Runtime.exceptionThrown') problems.push(m.params.exceptionDetails.exception?.description); };
const cdp = (method, params = {}) => new Promise(r => { open.set(++id, r); ws.send(JSON.stringify({ id, method, params })); });
const js = async code => { const { result } = await cdp('Runtime.evaluate', { expression: `(async()=>{${code}})()`, awaitPromise: true, returnByValue: true }); if (result.exceptionDetails) throw new Error(result.exceptionDetails.exception?.description || code); return result.result.value; };
const until = async (code, what = code) => { for (let i = 0; i < 150; i++) { if (await js(`return !!(${code})`)) return; await wait(100); } throw new Error('Esperou demais: ' + what); };
const key = async (k, code, modifiers = 0) => { for (const type of ['rawKeyDown', 'keyUp']) await cdp('Input.dispatchKeyEvent', { type, key: k, code: k, windowsVirtualKeyCode: code, modifiers }); await wait(120); };
const photo = async name => { if (shots) writeFileSync(join(shots, name + '.png'), Buffer.from((await cdp('Page.captureScreenshot')).result.data, 'base64')); };
let passed = 0, failed = 0;
const check = (name, ok, extra = '') => { ok ? passed++ : failed++; console.log((ok ? 'ok    ' : 'FALHOU ') + name + (ok ? '' : ' ' + JSON.stringify(extra))); };


const at = sel => js(`const e=document.querySelector(${JSON.stringify(sel)});e.scrollIntoView({block:'nearest'});const b=e.getBoundingClientRect();return [b.left+b.width/2,b.top+b.height/2]`);
const mouse = (type, [x, y]) => cdp('Input.dispatchMouseEvent', { type, x, y, button: type === 'mouseMoved' ? 'none' : 'left', clickCount: 1 });
const click = async sel => { const p = await at(sel); await mouse('mouseMoved', p); await mouse('mousePressed', p); await mouse('mouseReleased', p); await wait(700); };
const clip = async (name, sel = '#stage') => { if (!shots) return; const c = await js(`const b=document.querySelector('${sel}').getBoundingClientRect();return{x:b.left+scrollX,y:b.top+scrollY,width:b.width,height:b.height,scale:1}`); writeFileSync(join(shots, name + '.png'), Buffer.from((await cdp('Page.captureScreenshot', { clip: c, captureBeyondViewport: true })).result.data, 'base64')); };
try {
  await cdp('Page.enable'); await cdp('Runtime.enable');
  await cdp('Page.navigate', { url: pathToFileURL(resolve('index.html')).href });
  await until('document.documentElement.dataset.ready', 'abrir'); await wait(500);
  if (runs('uso')) {
  await photo('pagina');
  await click('#tray [data-act=panel]'); check('clique abre o painel', await js(`return !!document.querySelector('.pop-panel')`));
  await clip('cristal');
  await click('.pop [data-key=wifi]'); check('desligar Wi-Fi muda painel e ilha', await js(`return document.querySelector('.pop [data-key=wifi]').ariaPressed==='false'&&!!document.querySelector('#tray .ic-wifi.desligado')`));
  await click('.pop [data-key=plane]'); await click('.pop [data-key=wifi]'); check('ligar Wi-Fi desliga o modo avião', await js(`return !preview.pc.plane&&preview.pc.wifi`));
  const [x, y] = await at('[data-level=volume]'); await mouse('mouseMoved', [x, y]); await mouse('mousePressed', [x, y]); await cdp('Input.dispatchMouseEvent', { type: 'mouseMoved', x: x - 80, y, button: 'left', buttons: 1 }); await mouse('mouseReleased', [x - 80, y]); await wait(300);
  check('arrastar muda o volume', await js(`return preview.pc.volume<50&&document.querySelector('.pop [data-level=volume]').closest('.track').getAttribute('style').includes(preview.pc.volume+'%')`), await js('return preview.pc.volume'));
  await click('.pop [data-act=mute]'); check('silenciar mostra o corte na ilha', await js(`return !!document.querySelector('#tray .ic-sound.mudo')`));
  await click('.pop [data-act=play]'); check('tocar vira pausar', await js(`return !!document.querySelector('.pop .ic-pause')`));
  await key('Escape', 27); await wait(400); check('Esc fecha e devolve o foco', await js(`return !document.querySelector('.pop')&&document.activeElement.dataset.act==='panel'`));
  await click('#tray [data-act=calendar]'); await clip('calendario'); await click('#tray [data-act=hidden]'); check('trocar de painel deixa só um', await js(`return document.querySelectorAll('.pop').length===1&&!!document.querySelector('.pop-hidden')`)); await clip('ocultos');
  await click('#tray [data-act=language]'); check('idioma troca', await js(`return document.querySelector('#tray .lang').textContent==='ENG'`));
  await js(`preview.close()`); await click('#tray [data-act=panel]'); await click('.pop [data-act=photo]'); await wait(400); check('capturar fecha o painel e limpa a foto', await js(`return !document.querySelector('.pop')&&!document.querySelector('.photo')`));
  await click('#tray [data-act=panel]');
  for (const look of ['fosco', 'aurora', 'prisma', 'onix', 'leite']) { await js(`preview.pick('${look}');preview.set({back:'${look === 'prisma' ? 'neon' : 'assinatura'}',layout:'${look === 'aurora' ? 'gotas' : 'ilha'}'})`); await wait(400); await clip(look); }
  check('painel inteiro dentro da prévia', await js(`const a=document.querySelector('.pop').getBoundingClientRect(),b=document.querySelector('#stage').getBoundingClientRect();return a.top>b.top&&a.left>b.left`));
  await js(`preview.pick('cristal');preview.set({back:'branco',layout:'ilha'})`); await wait(400); await clip('no-branco');
  await js(`preview.pick('leite');preview.set({back:'claro',size:1})`); await wait(400); await clip('real'); await js(`preview.close()`);
  await wait(900); const idle = await js(`const n=document.getAnimations().filter(a=>a.playState==='running').length;return n`); check('parado, nada fica animando', idle === 0, idle);
  await cdp('Emulation.setDeviceMetricsOverride', { width: 390, height: 844, deviceScaleFactor: 1, mobile: true }); await js(`preview.set({size:1})`); await wait(400); check('cabe no celular', await js(`return document.documentElement.scrollWidth<=390`), await js(`return document.documentElement.scrollWidth`));
  await cdp('Emulation.clearDeviceMetricsOverride');
  await cdp('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-reduced-motion', value: 'reduce' }] }); await js(`preview.show('panel')`); await click('.pop [data-act=photo]'); check('reduzir movimento funciona sem animação', await js(`return !document.querySelector('.pop')&&!document.querySelector('.photo')`));
  }
  // leitura: todos os vidros, cores, fundos e formatos
  for (const place of ['cubo', 'real'].filter(runs)) {
    const bad = await js(`const s=document.createElement('style');s.textContent='*{transition:none!important}';document.head.append(s);const out=[];preview.show('panel');for(const b of document.querySelectorAll('[data-look]')){for(const back of ['assinatura','neon','pixel','claro','branco'])for(const color of ['branco','codfy','ciano','degrade'])for(const layout of ['ilha','gotas'])for(const place of ['${place}']){preview.pick(b.dataset.look);preview.set({back,place,color,layout,alpha:.1});const n=parseFloat(document.querySelector('#reading').textContent.match(/([\\d,]+):1/)[1].replace(',','.'));const f=getComputedStyle(document.querySelector('#tray .film')).backgroundColor;if(n<4.5||!/rgba?\\(\\d/.test(f)||f==='rgba(0, 0, 0, 0)')out.push([f,b.dataset.look,back,color,layout,n])}}return out`);
    check('contraste calculado de 4,5:1 em 280 combinações: '+place, !bad.length, bad.slice(0, 5));
  }
  // o mesmo, medido na imagem que aparece de verdade, sem o texto por cima
  if (runs('pixels')) {
    await js(`const s=document.createElement('style');s.textContent='#stage .in{visibility:hidden!important}*,*::before,*::after{transition:none!important}';document.head.append(s)`);
    const low = [];
    for (const look of ['basico', 'cristal', 'fosco', 'aurora', 'prisma', 'onix', 'leite']) for (const back of ['assinatura', 'neon', 'pixel', 'claro', 'branco']) {
      await js(`preview.pick('${look}');preview.set({back:'${back}',place:'cubo'});await new Promise(r=>setTimeout(r,120))`);
      const c = await js(`const b=document.querySelector('#tray .glass').getBoundingClientRect();return{x:b.left+scrollX+22,y:b.top+scrollY+12,width:b.width-44,height:b.height-24,scale:1}`);
      const png = (await cdp('Page.captureScreenshot', { clip: c, captureBeyondViewport: true })).result.data;
      const n = await js(`const m=new Image();m.src='data:image/png;base64,${png}';await m.decode();const c=document.createElement('canvas');c.width=m.width;c.height=m.height;const g=c.getContext('2d');g.drawImage(m,0,0);const d=g.getImageData(0,0,c.width,c.height).data;
        const f=v=>(v/=255)<=.04045?v/12.92:((v+.055)/1.055)**2.4,L=(r,g,b)=>.2126*f(r)+.7152*f(g)+.0722*f(b),h=getComputedStyle(document.querySelector('#stage')).getPropertyValue('--ink').trim(),i=L(...[1,3,5].map(k=>parseInt(h.slice(k,k+2),16)));let w=21;
        for(let k=0;k<d.length;k+=4){const l=L(d[k],d[k+1],d[k+2]);w=Math.min(w,(Math.max(l,i)+.05)/(Math.min(l,i)+.05))}return w`);
      if (n < 4.5) low.push([look, back, +n.toFixed(2)]);
    }
    check('contraste medido na imagem de 4,5:1 em 30 cenas', !low.length, low);
  }
  check('nenhum erro na página', !problems.length, problems);
} catch (e) { failed++; console.log('FALHOU ' + e.message, problems); }
console.log(`${passed} passaram, ${failed} falharam`); await cdp('Browser.close'); child.kill(); process.exit(failed ? 1 : 0);
