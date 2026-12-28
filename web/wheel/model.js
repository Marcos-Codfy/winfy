// MODEL: o que as roletas mostram na prévia. Os nomes são os mesmos de src/Wheel.
export const TOOLS = [
  ['Copiar texto', 'ocr'],
  ['Conta-gotas', 'dropper'],
  ['Capturar', 'camera'],
  ['Gravar tela', 'record'],
  ['Copiados', 'clipboard'],
  ['Fixar janela', 'pin'],
  ['Não dormir', 'awake'],
  ['Cronômetro', 'timer'],
];
export const FORMATS = ['MP4', 'WebM', 'MKV', 'GIF', 'MP3', 'WAV'].map(f => [f]);
/** Centro de cada gota em relação ao meio da roleta. */
export const placeOf = (i, n) => {
  const a = ((-90 + (i * 360) / n) * Math.PI) / 180;
  return [Math.cos(a) * 138, Math.sin(a) * 138];
};
