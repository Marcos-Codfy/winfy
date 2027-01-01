// Teste da interface no Edge sem janela, com o programa simulado. Nada é aplicado no Windows.
// Uso: node tests/interface.mjs [pasta para as imagens]
import { spawn, execFileSync } from 'node:child_process';
import { existsSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { VARIANTS, keyOf } from '../web/model/wallpapers.js';

const edge = 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',
  shots = process.argv[2],
  port = 9377;
const profile = mkdtempSync(join(tmpdir(), 'winfy-'));
const child = spawn(
  edge,
  [
    '--headless=new',
    '--allow-file-access-from-files',
    '--window-size=1200,760',
    `--remote-debugging-port=${port}`,
    '--user-data-dir=' + profile,
    'about:blank',
  ],
  { stdio: 'ignore' },
);
const wait = ms => new Promise(r => setTimeout(r, ms));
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
const open = new Map(),
  problems = [];
ws.onmessage = e => {
  const m = JSON.parse(e.data);
  if (m.id) {
    open.get(m.id)(m);
    open.delete(m.id);
  } else if (m.method === 'Runtime.exceptionThrown') problems.push(m.params.exceptionDetails.exception?.description);
};
const cdp = (method, params = {}) =>
  new Promise(r => {
    open.set(++id, r);
    ws.send(JSON.stringify({ id, method, params }));
  });
const js = async code => {
  const { result } = await cdp('Runtime.evaluate', { expression: `(async()=>{${code}})()`, awaitPromise: true, returnByValue: true });
  if (result.exceptionDetails) throw new Error(result.exceptionDetails.exception?.description || code);
  return result.result.value;
};
const until = async (code, what = code) => {
  for (let i = 0; i < 150; i++) {
    if (await js(`return !!(${code})`)) return;
    await wait(100);
  }
  throw new Error('Esperou demais: ' + what + ' | estado: ' + (await js('return document.querySelector("#status").innerText')));
};
const key = async (k, code, modifiers = 0) => {
  for (const type of ['rawKeyDown', 'keyUp'])
    await cdp('Input.dispatchKeyEvent', { type, key: k, code: k, windowsVirtualKeyCode: code, modifiers });
  await wait(120);
};
const photo = async name => {
  if (shots) writeFileSync(join(shots, name + '.png'), Buffer.from((await cdp('Page.captureScreenshot')).result.data, 'base64'));
};
let passed = 0,
  failed = 0;
const check = (name, ok, extra = '') => {
  ok ? passed++ : failed++;
  console.log((ok ? 'ok    ' : 'FALHOU ') + name + (ok ? '' : ' ' + JSON.stringify(extra)));
};

const windows = {
  w: 0,
  i: 0,
  a: 0,
  bar: 0,
  title: 0,
  left: 0,
  term: 1,
  right: 0,
  light: 0,
  svg: 1,
  glass: 2,
  apps: 1,
  start: 1,
  islands: 1,
};
const old = JSON.stringify({ current: windows, favorites: [{ ...windows, a: 1, glass: 0 }, { ...windows }], kinds: {} }); // como a versão anterior gravava
const mouse = { style: 'neon', mode: 'onda', color: '#D9653B', angle: 30, speed: 3, size: 32 };
async function load(state, hash = '') {
  await cdp('Page.navigate', { url: 'about:blank' });
  if (load.script) await cdp('Page.removeScriptToEvaluateOnNewDocument', { identifier: load.script });
  load.script = (
    await cdp('Page.addScriptToEvaluateOnNewDocument', {
      source: `
    const listeners=[]; window.sent=[];
    window.reply=(type,config=null)=>listeners.forEach(f=>f({data:JSON.stringify({type,config})}));
    window.chrome=window.chrome||{}; window.chrome.webview={addEventListener:(_,f)=>listeners.push(f),postMessage:t=>{const m=JSON.parse(t);sent.push(m);
      if(m.type==='home')setTimeout(()=>reply('state',${JSON.stringify(state)}));
      if(m.type==='catalog')setTimeout(()=>{const c=document.createElement('canvas');c.width=c.height=64;const g=c.getContext('2d');g.fillStyle='#e33';g.fillRect(8,8,48,48);const png=c.toDataURL().slice(22);
        reply('catalog',{logos:{brave:png},apps:[{id:'app-brave',name:'Brave',icon:png}],types:[{key:'.pdf',app:'brave',extensions:['.pdf']}],desktop:{folders:['Projetos dev','Fotos','<b>Jogos</b>'],files:[{name:'Brave',app:'app-brave'}],pins:[{name:'Brave',app:'app-brave'}]}})})}};
    window.last=t=>sent.filter(m=>m.type===t).at(-1); window.q=s=>document.querySelector(s); window.bartext=()=>q('#status').innerText;`,
    })
  ).result.identifier;
  await cdp('Page.navigate', { url: pathToFileURL(resolve('ui/index.html')).href + hash });
  await until(`window.q && q('main').children.length`, 'abrir');
}
try {
  await cdp('Page.enable');
  await cdp('Runtime.enable');
  await load({
    theme: old,
    cursor: JSON.stringify({ current: mouse, favorites: [mouse] }),
    applied: true,
    cursorApplied: true,
    admin: true,
  });
  check(
    'início mostra as combinações e marca as em uso',
    await js(`return document.querySelectorAll('.combo').length===3&&document.querySelectorAll('.combo.used').length===2`),
  );
  await wait(400);
  await photo('t_inicio');

  await js(`location.hash='barra'`);
  await until(`q('input[name=glass]')`);
  await until(`!q('#frame').classList.contains('drawing')`, 'desenhar fundo');
  check('sem mudanças: em uso e Aplicar desligado', await js(`return bartext().includes('Em uso')&&q('#apply').disabled`));
  await js(`q('input[name=glass]:checked').focus()`);
  await key('ArrowRight', 39);
  check(
    'seta do teclado escolhe e mantém o foco',
    await js(`return document.activeElement.name==='glass'&&document.activeElement.checked&&q('input[name=glass]:checked').value==='3'`),
  );
  check(
    'diz o que mudou',
    await js(`return bartext().includes('1 alteração')&&bartext().includes('Material da barra: sólida')&&!q('#apply').disabled`),
    await js('return bartext()'),
  );
  check(
    'menu marca só a seção alterada',
    await js(`return [...document.querySelectorAll('#menu a.dirty')].map(a=>a.hash).join()==='#barra'`),
  );
  await photo('t_barra');
  await key('z', 90, 2);
  check('Ctrl+Z desfaz', await js(`return bartext().includes('Em uso')&&q('input[name=glass]:checked').value==='2'`));
  await js(`q('input[name=islands][value="0"]').click();q('input[name=left][value="1"]').click()`);
  check('duas alterações', await js(`return bartext().includes('2 alterações')`));
  await js(`q('#discard').click()`);
  check('Descartar volta ao que está em uso', await js(`return bartext().includes('Em uso')&&q('#discard').hidden`));

  await js(`q('input[name=glass][value="4"]').click()`);
  await wait(300);
  await photo('t_vidro_barra');
  check('vidro da bandeja atrás dos aplicativos', await js(`return !!q('.pins .under .glass')&&q('.pins .under .glass').offsetWidth>100`));
  await js(`q('input[name=islands][value="0"]').click()`);
  check(
    'sem ilhas, o vidro vira Transparente com motivo',
    await js(
      `return q('input[name=glass]:checked').value==='2'&&q('input[name=glass][value="4"]').disabled&&!q('.pins .under')&&q('main').innerText.includes('Precisa da barra em ilhas')`,
    ),
  );
  await js(`q('input[name=islands][value="1"]').click()`);
  check('de volta às ilhas, o vidro volta', await js(`return q('input[name=glass]:checked').value==='4'`));
  await js(`location.hash='avisos'`);
  await until(`q('input[name=notices]')`);
  await wait(200);
  await photo('t_aviso0');
  check('aviso do Windows por padrão', await js(`return q('input[name=notices]:checked').value==='0'&&!!q('.plainnotice')`));
  await js(`q('input[name=notices][value="1"]').click()`);
  await wait(300);
  await photo('t_aviso1');
  check(
    'aviso de vidro na prévia',
    await js(`return !!q('.notice .glass')&&!q('.plainnotice')&&bartext().includes('de vidro')`),
    await js('return bartext()'),
  );
  await js(`location.hash='bandeja'`);
  await until(`q('input[name=tray]')`);
  check(
    'bandeja original por padrão, com ajustes desligados',
    await js(
      `return q('input[name=tray]:checked').value==='0'&&q('input[name=trayColor]').matches(':disabled')&&!q('.screen>.glasstray').children.length`,
    ),
  );
  for (let i = 1; i <= 7; i++) {
    await js(`q('input[name=tray][value="${i}"]').click()`);
    await wait(350);
    await photo('t_bandeja' + i);
    check(
      'vidro ' + i + ' na prévia',
      await js(
        `return q('.glasstray .pop').offsetHeight>300&&q('.glasstray .lens').style.backdropFilter.includes('url')&&q('input[name=tray]:checked').value==='${i}'`,
      ),
    );
  }
  await js(`q('input[name=tray][value="6"]').click()`);
  await wait(200);
  check(
    'Leite já vem com cores para fundo claro',
    await js(`return getComputedStyle(q('.glasstray')).getPropertyValue('--ink').trim()==='#120924'`),
  );
  await js(`q('input[name=tray][value="3"]').click();q('input[name=trayDrops][value="1"]').click()`);
  check('gotas separadas', await js(`return document.querySelectorAll('.glasstray .tray .glass').length===4`));
  await photo('t_gotas');
  await js(`q('input[name=trayDrops][value="0"]').click();q('input[name=tray][value="7"]').click()`);
  check(
    'Básico vem todo em branco',
    await js(
      `const g=getComputedStyle(q('.glasstray'));return [1,2,3,4].every(i=>g.getPropertyValue('--c'+i).trim()==='#ffffff')&&q('.glasstray [data-icons]').dataset.icons==='cheio'`,
    ),
  );
  const drawing = [];
  for (const style of [0, 1, 2]) {
    await js(`q('input[name=trayIcons][value="${style}"]').click()`);
    drawing.push(
      await js(
        `const s=(x,k)=>getComputedStyle(q('.glasstray .tray '+x))[k];return [s('.ic-wifi .w1','strokeWidth'),s('.ic-sound .a','fillOpacity'),s('.ic-sound .a','fill'),s('.ic-battery .r','fill')].join()`,
      ),
    );
  }
  check('cada desenho de ícone muda a prévia', new Set(drawing).size === 3, drawing);
  await js(`q('input[name=trayIcons][value="1"]').click()`);
  await js(`q('input[name=trayColor][value="4"]').click()`);
  check('Minhas cores mostra seis seletores', await js(`return document.querySelectorAll('[data-live^=tray]').length===6`));
  await js(`const e=q('[data-live=trayC1]');e.value='#ff0088';e.dispatchEvent(new Event('input',{bubbles:true}))`);
  await wait(120);
  check(
    'cor nova aparece na prévia na hora',
    await js(`return getComputedStyle(q('.glasstray')).getPropertyValue('--c1').trim()!=='#00f5d4'`),
  );
  await js(
    `const e=q('[data-live=trayC1]');e.value='#050505';e.dispatchEvent(new Event('input',{bubbles:true}));e.dispatchEvent(new Event('change',{bubbles:true}))`,
  );
  await wait(120);
  check(
    'cor ilegível é ajustada e avisada',
    await js(`return q('#options').innerText.includes('Ajustado para continuar legível: rede e câmera')`),
  );
  await photo('t_minhas');
  await js(`q('#undo').click()`);
  check(
    'desfazer volta a cor de uma vez',
    await js(`return q('[data-live=trayC1]').value==='#ff0088'||q('[data-live=trayC1]').value==='#00f5d4'`),
  );
  await js(`q('[data-tray-reset]').click()`);
  check('voltar às cores do vidro', await js(`return q('[data-live=trayC1]').value==='#00f5d4'`));
  await js(`location.hash='barra'`);
  await until(`q('input[name=islands]')`);
  await js(`q('input[name=islands][value="0"]').click();location.hash='bandeja'`);
  await until(`q('input[name=tray]')`);
  check(
    'sem ilhas, bandeja desligada com motivo',
    await js(`return q('input[name=tray]').matches(':disabled')&&q('main').innerText.includes('Precisa da barra em ilhas')&&!q('.glassy')`),
  );
  await js(`q('#undo').click()`);
  check('desfazer religa a bandeja', await js(`return !q('input[name=tray]').matches(':disabled')&&!!q('.glassy')`));

  await js(`location.hash='cores'`);
  await until(`q('input[name=light]')`);
  await js(`q('input[name=light][value="1"]').click();location.hash='barra'`);
  await until(`q('input[name=bar]')`);
  check(
    'cor da barra desligada no modo claro, com motivo',
    await js(`return q('input[name=bar]').matches(':disabled')&&q('main').innerText.includes('só colore a barra no modo escuro')`),
  );
  await js(`q('#discard').click();location.hash='icones'`);
  await until(`q('input[name=i]')`);
  await js(`q('input[name=i][value="3"]').click()`);
  check('programas desligados com ícones originais', await js(`return q('input[name=apps]').matches(':disabled')`));
  await js(`q('#discard').click()`);

  await js(`location.hash='pastas'`);
  await until(`q('[data-folder]')`);
  check('nome de pasta com HTML vira texto', await js(`return !q('.folders b')&&q('main').innerText.includes('<b>Jogos</b>')`));
  await js(`const f=q('#find');f.value='foto';f.dispatchEvent(new Event('input',{bubbles:true}))`);
  check('procurar pasta', await js(`return document.querySelectorAll('.folders label:not([hidden])').length===1`));
  await js(`const s=q('[data-folder="1"]');s.value='jogo';s.dispatchEvent(new Event('change',{bubbles:true}))`);
  check(
    'trocar símbolo de pasta conta como alteração',
    await js(`return bartext().includes('1 pasta')&&!q('#apply').disabled`),
    await js('return bartext()'),
  );

  await js(`location.hash='bandeja'`);
  await until(`q('input[name=tray]')`);
  await js(`q('input[name=tray][value="1"]').click()`);
  await js(`location.hash='roletas'`);
  await until(`q('input[name=wheelTools]')`);
  check(
    'roletas: desligadas por padrão, com o resto travado',
    await js(
      `return q('input[name=wheelConvert]:checked').value==='0'&&q('input[name=wheelTools]:checked').value==='0'&&q('input[name=wheelGlass]').matches(':disabled')&&q('input[name=wheelKey]').matches(':disabled')&&!q('.wheels .wheel')`,
    ),
  );
  await js(`q('input[name=wheelTools][value="1"]').click()`);
  check(
    'ferramentas liberam o atalho, não a tecla da conversão',
    await js(
      `return !q('input[name=wheelShortcut]').matches(':disabled')&&q('input[name=wheelKey]').matches(':disabled')&&document.querySelectorAll('.wheels .drop').length===8`,
    ),
  );
  await js(`q('input[name=wheelConvert][value="1"]').click()`);
  await wait(300);
  check(
    'prévia com as duas roletas',
    await js(`return document.querySelectorAll('.wheels .wheel').length===2&&q('#menu a[href="#roletas"]').classList.contains('dirty')`),
  );
  await photo('t_roletas');
  await js(`q('input[name=wheelGlass][value="6"]').click()`);
  await wait(300);
  await photo('t_roletas_leite');
  await js(`q('input[name=wheelGlass][value="7"]').click()`);
  await js(`location.hash='barra'`);
  await until(`q('input[name=glass]')`);
  await js(`q('input[name=glass][value="4"]').click();location.hash='avisos'`);
  await until(`q('input[name=notices]')`);
  await js(`q('input[name=notices][value="1"]').click()`);
  await js(`q('#apply').click()`);
  check('aplicando: tela travada e ações escondidas', await js(`return q('main').inert&&q('#actions').hidden&&!q('#gauge').hidden`));
  await until(`last('theme.apply')`);
  await photo('t_aplicando');
  const sent = await js(
    `const m=last('theme.apply');return {tray:m.tray&&m.tray.split('\\n').length,folders:m.folders,types:Object.keys(m.types),icons:Object.keys(m.icons).length,wall:m.wallpaper,islands:m.islands,alpha:m.taskbarAlpha,bar:m.barLook&&m.barLook.length,wheels:m.wheels,notices:m.notices&&m.notices.length,pal:m.palette.length}`,
  );
  check(
    'pacote completo',
    sent.folders.Fotos === 'jogo' &&
      sent.types.includes('.pdf') &&
      sent.icons > 25 &&
      sent.wall === 'v1-0cv' &&
      sent.islands &&
      sent.alpha === 150 &&
      sent.tray > 40 &&
      sent.bar > 1000 &&
      sent.notices > 1000 &&
      /wheel\.convert=1\nwheel\.tools=1\nwheel\.key='\nwheel\.shortcut=ctrl\nwheel\.editors=1$/.test(sent.wheels) &&
      sent.wheels.includes('icon.ocr=') &&
      sent.pal === 7,
    sent,
  );
  await js(`reply('failed','Sem permissão')`);
  check(
    'falha: avisa, libera a tela e não marca como em uso',
    await js(
      `return bartext().includes('Não deu certo')&&bartext().includes('Sem permissão')&&!q('main').inert&&!q('#apply').disabled&&!JSON.parse(last('theme.save').config).kinds.Fotos`,
    ),
  );
  await js(`sent.length=0;q('#apply').click()`);
  await until(`last('theme.apply')`);
  await js(`window.firstKey=last('theme.apply').iconKey;reply('applied',{failed:0,iconKeys:[firstKey]})`);
  check(
    'aplicado: em uso',
    await js(`return bartext().includes('Aplicado')&&q('#apply').disabled&&JSON.parse(last('theme.save').config).kinds.Fotos==='jogo'`),
  );

  // Só a barra mudou: os desenhos já estão no programa e não são enviados de novo.
  await js(`location.hash='barra'`);
  await until(`q('input[name=left]')`);
  await js(`q('input[name=left][value="1"]').click();sent.length=0;q('#apply').click()`);
  await until(`last('theme.apply')`);
  check(
    'ícones iguais não são reenviados',
    await js(`const m=last('theme.apply');return m.icons===null&&m.iconKey===firstKey&&m.iconKey.length===64&&m.wallpaper==='v1-0cv'`),
  );
  await js(`reply('applied',{failed:0,iconKeys:[firstKey]});location.hash='icones'`);
  await until(`q('input[name=i]')`);
  await js(`q('input[name=i][value="1"]').click();sent.length=0;q('#apply').click()`);
  await until(`last('theme.apply')`);
  check('estilo novo envia os ícones novos', await js(`const m=last('theme.apply');return !!m.icons&&m.iconKey!==firstKey`));
  await js(`reply('applied',{failed:0});q('input[name=i][value="0"]').click();location.hash='barra'`);
  await until(`q('input[name=left]')`);
  await js(`q('input[name=left][value="0"]').click();sent.length=0;q('#apply').click()`);
  await until(`last('theme.apply')`);
  await js(`reply('applied',{failed:0})`);
  await js(`location.hash='cores'`);
  await until(`q('input[name=a]')`);
  await js(`q('input[name=a][value="2"]').click();q('#keep').click()`);
  await wait(150);
  await js(`q('#ask-name').value='Meu <tema>'`);
  await photo('t_salvar');
  await key('Enter', 13);
  await wait(700);
  check(
    'salvar com nome',
    await js(
      `const c=JSON.parse(last('theme.save').config);return c.favorites.at(-1).name==='Meu <tema>'&&c.current.a===0&&q('#keep').disabled`,
    ),
  );
  await js(`location.hash='inicio'`);
  await until(`q('.combo')`);
  check(
    'início avisa o que falta aplicar',
    await js(`return q('.pending').innerText.includes('1 alteração')&&q('main').innerText.includes('Meu <tema>')`),
  );
  await js(`q('[data-remove="theme:0"]').click()`);
  await until(`document.querySelectorAll('[data-combo^=theme]').length===2&&q('#toast-undo')`, 'remover');
  check('remover', await js(`return document.querySelectorAll('[data-combo^=theme]').length===2`));
  await js(`q('#toast-undo').click()`);
  await until(`document.querySelectorAll('[data-combo^=theme]').length===3`, 'desfazer a remoção');
  check(
    'desfazer a remoção devolve no mesmo lugar',
    await js(
      `return document.querySelectorAll('[data-combo^=theme]').length===3&&q('[data-combo="theme:0"]').innerText.includes('Assinatura tangerina')`,
    ),
  );
  await js(`q('[data-rename="theme:0"]').click()`);
  await until(`q('#ask-name')`);
  await js(`q('#ask-name').value='Dia'`);
  await key('Enter', 13);
  await until(`q('[data-combo="theme:0"]')?.innerText.includes('Dia')`, 'renomear');
  check('renomear', await js(`return q('[data-combo="theme:0"]').innerText.includes('Dia')`));
  await js(`sent.length=0;q('[data-use="theme:0"]').click()`);
  await until(`last('theme.apply')`);
  await js(`reply('applied',{failed:0})`);
  check('usar agora aplica direto', await js(`return q('[data-combo="theme:0"]').classList.contains('used')`));

  await js(`sent.length=0;q('[data-restore=theme]').click()`);
  await until(`q('#ask').open`);
  await key('Escape', 27);
  await until(`!q('#ask').open`, 'fechar com Esc');
  check('Esc cancela a volta ao original', await js(`return !last('theme.restore')&&!q('#ask').open`));
  await js(`q('[data-restore=theme]').click()`);
  await until(`q('#ask').open`);
  await photo('t_original');
  check('nada volta antes de confirmar', await js(`return !last('theme.restore')`));
  await js(`q('#ask .primary').click()`);
  await until(`last('theme.restore')`, 'pedir a volta ao original');
  check('voltar ao original só depois de confirmar', await js(`return !!last('theme.restore')`));
  await js(`reply('restored')`);
  check('estado original', await js(`return q('main').innerText.includes('Aparência original')&&!q('[data-restore=theme]')`));

  await js(`location.hash='ponteiro'`);
  await until(`q('#stage')`);
  await js(
    `const a=q('[data-live=angle]');for(const v of [31,33,36,40]){a.value=v;a.dispatchEvent(new Event('input',{bubbles:true}))}a.dispatchEvent(new Event('change',{bubbles:true}))`,
  );
  check('controle deslizante', await js(`return bartext().includes('Inclinação: 40°')`));
  await js(`q('#undo').click()`);
  check(
    'arrastar conta como um passo',
    await js(`return q('[data-live=angle]').value==='30'&&bartext().includes('Em uso')`),
    await js('return bartext()'),
  );
  check('cor desligada no RGB', await js(`return q('input[name=color]').matches(':disabled')`));
  await js(`q('input[name=style][value=lamina]').click();q('#apply').click()`);
  await until(`last('apply')`);
  check('ponteiro: 4 cursores', await js(`return last('apply').cursors.length===4&&last('apply').size===32`));
  await js(`reply('applied',{failed:0})`);
  await js(`q('#look').click()`);
  await wait(500);
  check('modo claro lembrado', await js(`return document.documentElement.dataset.look==='light'&&localStorage.getItem('look')==='claro'`));
  await photo('t_claro');

  check(
    'todas as prévias dos fundos existem',
    VARIANTS.every(c => ['.png', '.jpg', '-p.jpg'].every(x => existsSync(`ui/fundos/${keyOf(c)}${x}`))),
  );
  await load({ theme: '{quebrado', cursor: null, applied: false, cursorApplied: false, admin: true });
  check(
    'configuração ilegível não derruba o app',
    await js(`return document.querySelectorAll('.combo').length===10&&q('#toast').innerText.includes('ilegível')`),
    await js(`return [document.querySelectorAll('.combo').length,bartext()]`),
  );
  for (const width of [700, 900, 1024, 1100, 1280]) {
    await cdp('Emulation.setDeviceMetricsOverride', { width, height: 800, deviceScaleFactor: 1, mobile: false });
    const spilled = [];
    for (const section of ['icones', 'barra', 'bandeja', 'avisos', 'roletas', 'cores']) {
      await js(`location.hash='${section}'`);
      await until(`q('#options .opt')`);
      await wait(150);
      spilled.push(
        ...(await js(`return [...document.querySelectorAll('.opt .face')].filter(f=>{
          const range=document.createRange();range.selectNodeContents(f);const text=range.getBoundingClientRect(),card=f.getBoundingClientRect();
          return text.right>card.right-4||text.bottom>card.bottom;}).map(f=>'${section}: '+f.innerText)`)),
      );
    }
    check(`textos dentro dos cartões com ${width} px`, !spilled.length, spilled);
  }
  check('nenhum erro de página', !problems.length && !(await js(`return sent.some(m=>m.type==='error')`)), problems);
} catch (e) {
  failed++;
  console.log('FALHOU ' + e.message, problems);
}
console.log(`${passed} certos, ${failed} com falha`);
await cdp('Browser.close').catch(() => {}); // O Edge abre vários processos: encerrar só o primeiro deixava os outros na memória.
try {
  execFileSync('taskkill', ['/PID', child.pid, '/T', '/F'], { stdio: 'ignore' });
} catch {
  /* já fechou */
}
await wait(500);
try {
  rmSync(profile, { recursive: true, force: true, maxRetries: 5, retryDelay: 200 });
} catch {
  console.log('sobrou a pasta ' + profile);
}
process.exit(failed ? 1 : 0);
