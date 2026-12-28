// Animações que respondem a uma ação. Nenhuma segura a ação, e todas param com "reduzir movimento".
const still = matchMedia('(prefers-reduced-motion: reduce)');
const EASE = 'cubic-bezier(.2,.8,.2,1)',
  SPRING = 'cubic-bezier(.3,1.5,.5,1)';
const run = (el, frames, options) =>
  el && !still.matches ? el.animate(frames, { easing: EASE, ...options }).finished.catch(() => {}) : Promise.resolve();

export const enter = items =>
  [...items].slice(0, 14).forEach((el, i) =>
    run(
      el,
      [
        { opacity: 0, transform: 'translateY(10px)' },
        { opacity: 1, transform: 'none' },
      ],
      { duration: 260, delay: i * 35, fill: 'backwards' },
    ),
  );
export const gulp = el =>
  run(el, [{ transform: 'scale(1)' }, { transform: 'scale(1.12,.86)' }, { transform: 'scale(1)' }], { duration: 320, easing: SPRING });
/** Salvar: a prévia encolhe e voa até o destino, que "engole". */
export async function fly(from, to) {
  if (!from || !to || still.matches) return;
  const a = from.getBoundingClientRect(),
    b = to.getBoundingClientRect(),
    copy = from.cloneNode(true);
  copy.removeAttribute('id');
  Object.assign(copy.style, {
    position: 'fixed',
    left: a.left + 'px',
    top: a.top + 'px',
    width: a.width + 'px',
    height: a.height + 'px',
    margin: 0,
    zIndex: 50,
    pointerEvents: 'none',
  });
  document.body.append(copy);
  const x = b.left + b.width / 2 - a.left - a.width / 2,
    y = b.top + b.height / 2 - a.top - a.height / 2;
  await run(
    copy,
    [
      { transform: 'none', opacity: 1 },
      { transform: `translate(${x}px,${y}px) scale(.06)`, opacity: 0.5 },
    ],
    { duration: 520 },
  );
  copy.remove();
  gulp(to);
}
/** Remover: o cartão amassa antes de sair da lista. */
export const crumple = el =>
  run(
    el,
    [
      { transform: 'none', opacity: 1 },
      { transform: 'scale(.7) rotate(-5deg)', opacity: 0.8, borderRadius: '40px' },
      { transform: 'scale(.1) rotate(25deg) translateY(120px)', opacity: 0 },
    ],
    { duration: 300, easing: 'ease-in' },
  );
/** Aplicado: a tela do monitor recebe um certo. */
export function stamp(monitor) {
  gulp(monitor);
  run(
    monitor.querySelector('.certo'),
    [
      { opacity: 0, transform: 'scale(1.8)' },
      { opacity: 1, transform: 'scale(1)', offset: 0.2 },
      { opacity: 1, offset: 0.8 },
      { opacity: 0 },
    ],
    { duration: 1300 },
  );
}
/** Troca de tema em círculo a partir do botão. */
export function ripple(button, change) {
  if (still.matches || !document.startViewTransition) return change();
  const r = button.getBoundingClientRect(),
    x = r.left + r.width / 2,
    y = r.top + r.height / 2,
    far = Math.hypot(Math.max(x, innerWidth - x), Math.max(y, innerHeight - y));
  document
    .startViewTransition(change)
    .ready.then(() =>
      document.documentElement.animate(
        { clipPath: [`circle(0 at ${x}px ${y}px)`, `circle(${far}px at ${x}px ${y}px)`] },
        { duration: 350, easing: EASE, pseudoElement: '::view-transition-new(root)' },
      ),
    )
    .catch(() => {});
}
