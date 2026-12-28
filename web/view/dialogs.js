// Aviso com Desfazer e janela de confirmação ou de nome.
import { esc } from './preview.js';

const $ = q => document.querySelector(q);

// ---- aviso com desfazer ----
let timer;
export function toast(text, undo) {
  clearTimeout(timer);
  $('#toast').innerHTML = `<span>${esc(text)}</span>${undo ? '<button id="toast-undo">Desfazer</button>' : ''}`;
  $('#toast').hidden = false;
  if (undo)
    $('#toast-undo').onclick = () => {
      undo();
      $('#toast').hidden = true;
    };
  timer = setTimeout(
    () => {
      $('#toast').hidden = true;
    },
    undo ? 8000 : 4000,
  );
}

// ---- janela de confirmação ou de nome ----
export function ask({ title, text, field, value = '', hint = '', ok }) {
  const d = $('#ask');
  d.innerHTML = `<form method="dialog"><h2>${esc(title)}</h2><p>${esc(text)}</p>${field ? `<label>${field}<input id="ask-name" maxlength="40" autocomplete="off" value="${esc(value)}" placeholder="${esc(hint)}"></label>` : ''}<div class="acts"><button value="no" formnovalidate>Cancelar</button><button value="yes" class="primary">${ok}</button></div></form>`;
  // Enter confirma; Esc cancela.
  d.querySelector('form').onkeydown = e => {
    if (e.key === 'Enter' && e.target.id === 'ask-name') {
      e.preventDefault();
      d.close('yes');
    }
  };
  d.returnValue = '';
  d.showModal();
  (d.querySelector('#ask-name') || d.querySelector('.primary')).focus();
  return new Promise(done => {
    d.onclose = () => done(d.returnValue === 'yes' ? (field ? $('#ask-name').value.trim() || true : true) : null);
  });
}
