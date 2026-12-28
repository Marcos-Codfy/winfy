// Gera o arquivo de aparência de cada vidro, com a cor padrão e em neutro.
import { writeFileSync } from 'node:fs';
import { LOOKS } from '../../web/tray/model.js';
import { trayFile } from '../../web/tray/native.js';
for (const l of LOOKS)
  for (const color of new Set([l.color, 'branco']))
    writeFileSync(`${process.argv[2]}/${l.id}-${color}.txt`, trayFile({ look: l.id, icons: l.icons, color, layout: 'ilha' }));
// Cores escolhidas pela pessoa, inclusive as que precisam de ajuste para dar leitura.
const OWN = {
  vivas: { tones: ['#00aaff', '#ff3366', '#ffee00', '#aa66ff'], tint: '', ink: '' },
  escuras: { tones: ['#000000', '#101010', '#1a0033', '#330000'], tint: '#000000', ink: '#111111' },
  medias: { tones: ['#808080', '#777777', '#7b2cbf', '#ff6b00'], tint: '#808080', ink: '#808080' },
  claras: { tones: ['#ffffff', '#ffff00', '#00ffff', '#eeeeee'], tint: '#ffffff', ink: '#ffffff' },
  laranja: { tones: ['#ff6b00', '#ff6b00', '#ff6b00', '#ff6b00'], tint: '#ff6b00', ink: '' },
};
for (const [name, own] of Object.entries(OWN))
  for (const look of ['cristal', 'leite'])
    writeFileSync(`${process.argv[2]}/minhas-${name}-${look}.txt`, trayFile({ look, icons: 'cheio', color: 'codfy', own, layout: 'ilha' }));
