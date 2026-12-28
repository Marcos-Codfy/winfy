// MODEL: arquivos, formatos, ferramentas e a conta de qual fatia está sob o ponteiro. Não conhece a tela.
const F = (id, name, note, quality) => ({ id, name, note, quality });
const SAME = 'Sem perda',
  NEAR = 'Quase sem perda',
  LOSS = 'Com perda';
/** Formatos de saída por tipo. "note" aparece no meio da roleta antes de soltar. */
export const KINDS = {
  video: {
    title: 'Vídeo',
    to: [
      F('mp4', 'MP4', 'Abre em qualquer lugar', NEAR),
      F('webm', 'WebM', 'Leve, para sites', NEAR),
      F('mkv', 'MKV', 'Só troca a embalagem', SAME),
      F('mov', 'MOV', 'Para edição', NEAR),
      F('gif', 'GIF', 'Sem som, 256 cores', LOSS),
      F('mp3', 'MP3', 'Só o áudio, 320 kbps', LOSS),
      F('wav', 'WAV', 'Só o áudio, inteiro', SAME),
    ],
  },
  audio: {
    title: 'Áudio',
    to: [
      F('mp3', 'MP3', 'Toca em tudo, 320 kbps', LOSS),
      F('opus', 'Opus', 'Melhor som por tamanho', NEAR),
      F('wav', 'WAV', 'Para edição', SAME),
      F('flac', 'FLAC', 'Inteiro, menor que WAV', SAME),
      F('m4a', 'M4A', 'Para iPhone e carro', NEAR),
      F('ogg', 'OGG', 'Para jogos e Linux', NEAR),
    ],
  },
  image: {
    title: 'Imagem',
    to: [
      F('png', 'PNG', 'Mantém transparência', SAME),
      F('jpg', 'JPG', 'Abre em tudo, 95%', NEAR),
      F('webp', 'WebP', 'Leve, para sites', NEAR),
      F('avif', 'AVIF', 'O menor de todos', NEAR),
      F('ico', 'ICO', 'Ícone do Windows', LOSS),
      F('pdf', 'PDF', 'Uma página', NEAR),
    ],
  },
  pdf: {
    title: 'PDF',
    to: [F('png', 'PNG', 'Uma imagem por página', NEAR), F('jpg', 'JPG', 'Imagens mais leves', LOSS), F('txt', 'TXT', 'Só o texto', LOSS)],
  },
  word: {
    title: 'Word',
    to: [F('pdf', 'PDF', 'Igual ao original', NEAR), F('txt', 'TXT', 'Só o texto', LOSS), F('html', 'HTML', 'Página para navegador', LOSS)],
  },
};
export const extOf = name => name.slice(name.lastIndexOf('.') + 1).toLowerCase();
/** Formatos oferecidos para um arquivo: nunca o que ele já é. De um áudio já comprimido, "sem perda" não recupera nada, e o aviso diz isso. */
export function formatsFor(file) {
  const ext = extOf(file.name),
    packed = file.kind === 'audio' && ['mp3', 'opus', 'ogg', 'm4a'].includes(ext);
  return KINDS[file.kind].to
    .filter(f => f.id !== ext)
    .map(f => (packed && f.quality === SAME ? { ...f, note: 'Não recupera o que o ' + ext.toUpperCase() + ' perdeu' } : f));
}
/** Nome do arquivo novo, na mesma pasta e sem apagar nenhum que já exista. */
export function newName(name, ext, taken) {
  const base = name.slice(0, name.lastIndexOf('.'));
  let out = `${base}.${ext}`;
  for (let i = 2; taken.includes(out); i++) out = `${base} (${i}).${ext}`;
  return out;
}
const KIND_OF = {
  mp4: 'video',
  webm: 'video',
  mkv: 'video',
  mov: 'video',
  gif: 'image',
  mp3: 'audio',
  opus: 'audio',
  wav: 'audio',
  flac: 'audio',
  m4a: 'audio',
  ogg: 'audio',
  png: 'image',
  jpg: 'image',
  webp: 'image',
  avif: 'image',
  ico: 'image',
  pdf: 'pdf',
  txt: 'text',
  html: 'text',
};
export const kindOf = ext => KIND_OF[ext] || 'text';
export const FILES = [
  { name: 'viagem.mov', kind: 'video' },
  { name: 'podcast.mp3', kind: 'audio' },
  { name: 'capa.png', kind: 'image' },
  { name: 'contrato.pdf', kind: 'pdf' },
  { name: 'trabalho.docx', kind: 'word' },
];

export const TOOLS = [
  { id: 'ocr', name: 'Copiar texto', note: 'Marque uma área da tela', done: 'Texto da área copiado' },
  { id: 'dropper', name: 'Conta-gotas', note: 'Pega a cor sob o ponteiro', done: 'Cor #7B2CBF copiada' },
  { id: 'camera', name: 'Capturar', note: 'Foto de uma área', done: 'Captura salva em Imagens' },
  { id: 'record', name: 'Gravar tela', note: 'Vídeo com ou sem som', on: 'Gravando a tela', off: 'Gravação salva em Vídeos' },
  { id: 'clipboard', name: 'Copiados', note: 'O que você copiou antes', done: 'Lista dos últimos itens copiados' },
  { id: 'pin', name: 'Fixar janela', note: 'Fica na frente das outras', on: 'Janela fixada na frente', off: 'Janela solta' },
  { id: 'awake', name: 'Não dormir', note: 'O PC não apaga a tela', on: 'O PC não vai dormir', off: 'O PC volta a dormir sozinho' },
  { id: 'timer', name: 'Cronômetro', note: 'Foco de 25 minutos', on: 'Foco de 25 minutos começou', off: 'Foco encerrado' },
];

// ---- geometria ----
/** outer e inner: raios em pixels. span: abertura do arco, em graus. */
export const SHAPES = {
  anel: { name: 'Anel', note: 'Volta inteira, a mesma distância até todos', outer: 168, inner: 80, span: 360 },
  leque: { name: 'Leque', note: 'Abre só para cima, não cobre os arquivos de baixo', outer: 206, inner: 116, span: 204 },
  gotas: { name: 'Gotas', note: 'Bolhas de vidro soltas, a mais leve na tela', outer: 184, inner: 92, span: 360 },
};
export const angleOf = (i, n, shape) =>
  SHAPES[shape].span === 360 ? -90 + (i * 360) / n : -90 - SHAPES[shape].span / 2 + ((i + 0.5) * SHAPES[shape].span) / n;
const turn = a => ((((a + 180) % 360) + 360) % 360) - 180;
/** Fatia na direção do ponteiro, ou -1 no meio (cancelar). Vale também além da borda: dá para arrastar rápido, sem mirar. */
export function sliceAt(dx, dy, n, shape) {
  const s = SHAPES[shape];
  if (Math.hypot(dx, dy) < s.inner * 0.62) return -1;
  const a = (Math.atan2(dy, dx) * 180) / Math.PI;
  let best = -1,
    gap = s.span / n / 2 + (s.span === 360 ? 1 : 14);
  for (let i = 0; i < n; i++) {
    const d = Math.abs(turn(a - angleOf(i, n, shape)));
    if (d < gap) {
      gap = d;
      best = i;
    }
  }
  return best;
}
/** Centro da roleta: onde está o ponteiro, puxado para dentro quando não cabe. */
export function centerFor(x, y, w, h, shape) {
  const r = SHAPES[shape].outer + 10,
    low = shape === 'leque' ? 84 : r,
    fit = (v, a, b) => (a > b ? (a + b) / 2 : Math.min(b, Math.max(a, v)));
  return { x: fit(x, r, w - r), y: fit(y, r, h - low) };
}
/** Contorno do vidro: rosquinha ou arco de pontas redondas, com origem no canto do quadrado de lado 2 × outer. */
export function outline(shape) {
  const { outer: R, inner: r, span } = SHAPES[shape],
    at = (a, d) => [R + d * Math.cos((a * Math.PI) / 180), R + d * Math.sin((a * Math.PI) / 180)].map(v => v.toFixed(2)).join(' ');
  if (span === 360)
    return `M${at(0, R)}A${R} ${R} 0 1 1 ${at(180, R)}A${R} ${R} 0 1 1 ${at(0, R)}Z M${at(0, r)}A${r} ${r} 0 1 0 ${at(180, r)}A${r} ${r} 0 1 0 ${at(0, r)}Z`;
  const a = -90 - span / 2,
    b = -90 + span / 2,
    c = (R - r) / 2,
    big = span > 180 ? 1 : 0;
  return `M${at(a, R)}A${R} ${R} 0 ${big} 1 ${at(b, R)}A${c} ${c} 0 0 1 ${at(b, r)}A${r} ${r} 0 ${big} 0 ${at(a, r)}A${c} ${c} 0 0 1 ${at(a, R)}Z`;
}
