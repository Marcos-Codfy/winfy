// Aparência dos tipos de arquivo sem programa próprio: [extensões, símbolo, cor].
import { BRAND } from '../model/wallpapers.js';
const { violet: V, tangerine: T } = BRAND;
export const MARKS = {
  code: ['M18 13 l-10 11 10 11 M30 13 l10 11 -10 11', 0],
  braces: ['M19 11 q-6 0-6 6 v3 q0 4-4 4 4 0 4 4 v3 q0 6 6 6 M29 11 q6 0 6 6 v3 q0 4 4 4 -4 0-4 4 v3 q0 6-6 6', 0],
  gear: [
    'M24 14.500 a9.500 9.500 0 1 0 .01 0 M24 21 a3 3 0 1 0 .01 0 M24 14 v-5 M24 34 v5 M14 24 h-5 M34 24 h5 M17 17 l-3.500-3.500 M31 31 l3.500 3.500 M17 31 l-3.500 3.500 M31 17 l3.500-3.500',
    0,
  ],
  data: ['M10 14 a14 5 0 1 0 28 0 a14 5 0 1 0-28 0 v20 a14 5 0 0 0 28 0 v-20 M10 24 a14 5 0 0 0 28 0', 0],
  prompt: ['M10 13 l11 11 -11 11 M25 36 h14', 0],
  zip: ['M24 7 v4 M24 15 v4 M24 23 v4 M18 31 h12 v9 h-12Z', 0],
  lock: ['M12 22 h24 v17 h-24Z M17 22 v-6 a7 7 0 0 1 14 0 v6', 0],
  image: ['M7 38 l12-15 9 10 5-6 9 11Z M33 11 a3.500 3.500 0 1 0 .01 0', 0],
  font: ['M11 38 L24 9 L37 38 M16 28 h16', 0],
  disc: ['M24 8 a16 16 0 1 0 .01 0 M24 20 a4 4 0 1 0 .01 0', 0],
  box: ['M24 7 l15 8 v18 l-15 8 -15-8 v-18Z M9 15 l15 8 15-8 M24 23 v18', 0],
  text: ['M11 13 h26 M11 21 h26 M11 29 h26 M11 37 h15', 0],
  branch: ['M15 12 v24 M15 29 q18 0 18-13 M15 8 a4 4 0 1 0 .01 0 M15 34 a4 4 0 1 0 .01 0 M33 10 a4 4 0 1 0 .01 0', 0],
  down: ['M24 8 v22 M14 21 l10 10 10-10 M10 39 h28', 0],
};
const TABLE = [
  ['.js .mjs .cjs', 'code', '#E8B90C'],
  ['.jsx .tsx', 'code', '#19A7CE'],
  ['.ts', 'code', '#3178C6'],
  ['.css', 'braces', '#2965F1'],
  ['.scss', 'braces', '#C6538C'],
  ['.vue', 'code', '#35A372'],
  ['.py .ipynb', 'code', '#3B77A8'],
  ['.java .jar', 'code', '#D9622B'],
  ['.kt .kts .gradle', 'code', '#8A4FFF'],
  ['.cs', 'code', '#68217A'],
  ['.c .h .cpp .hpp', 'code', '#00599C'],
  ['.php', 'code', '#6C73B0'],
  ['.rb', 'code', '#CC342D'],
  ['.go', 'code', '#0097BD'],
  ['.rs', 'code', '#B7410E'],
  ['.swift', 'code', '#F05138'],
  ['.dart', 'code', '#0175C2'],
  ['.json .webmanifest', 'braces', '#C98A00'],
  ['.yml .yaml .toml .properties .cfg .conf .metadata .iml', 'gear', '#5A6B7B'],
  ['.env .lock', 'lock', '#5A6B7B'],
  ['.gitignore .gitattributes', 'branch', '#F05032'],
  ['.sql .db .sqlite', 'data', '#008F7D'],
  ['.sh .bat .cmd', 'prompt', '#2E3A46'],
  ['.reg .dll .sys', 'gear', '#4B2A9B'],
  ['.zip .rar .7z .tar .gz', 'zip', T],
  ['.iso .vmdk', 'disc', '#4B2A9B'],
  ['.apk', 'box', '#34A853'],
  ['.msi', 'box', V],
  ['.psd', 'image', '#2D8CEB'],
  ['.ai', 'image', '#D97700'],
  ['.ttf .otf .woff .woff2', 'font', V],
  ['.torrent', 'down', '#008F7D'],
];
const LOOK = Object.fromEntries(TABLE.flatMap(([exts, mark, color]) => exts.split(' ').map(e => [e, { mark: MARKS[mark], color }])));
// Um registro só para muitos formatos: o rótulo é a família.
const FAMILY = [
  [/\.png/, 'IMG'],
  [/\.mp4/, 'MÍDIA'],
  [/\.3fr|\.mdc/, 'RAW'],
  [/\.rar/, 'ZIP'],
  [/\.vsd/, 'VISIO'],
  [/\.html/, 'HTML'],
  [/\.xml/, 'WEB'],
  [/\.txt/, 'TXT'],
  [/\.appx/, 'APP'],
];

const SHORT = {
  gitignore: 'GIT',
  gitattributes: 'GIT',
  properties: 'PROP',
  metadata: 'META',
  webmanifest: 'WEB',
  torrent: 'TORR',
  layout: 'LAY',
  sqlite: 'SQLT',
  gradle: 'GRAD',
  partial: 'PART',
};

/** O que desenhar para um tipo do catálogo. */
export function lookOf(type, logo) {
  const joined = type.extensions.join(' '),
    label =
      (type.extensions.length > 1 && FAMILY.find(f => f[0].test(joined))?.[1]) ||
      SHORT[type.extensions[0].slice(1)] ||
      type.extensions[0].slice(1);
  return logo ? { logo, label } : { mark: MARKS.text, color: V, ...LOOK[type.extensions[0]], label };
}
