// VIEW: movimentos. Respondem a uma ação, nunca seguram a ação e param com "reduzir movimento".
const calm = matchMedia('(prefers-reduced-motion: reduce)');
const EASE = 'cubic-bezier(.2,.8,.2,1)',
  SPRING = 'cubic-bezier(.3,1.5,.5,1)';
export const move = (el, frames, o) => (el && !calm.matches ? el.animate(frames, { duration: 300, easing: EASE, ...o }) : null);
const done = a => (a ? a.finished.catch(() => {}) : Promise.resolve());
export const gulp = el =>
  move(el, { transform: ['none', 'translateY(3%) scale(1.05,.9)', 'translateY(-2%) scale(.98,1.04)', 'none'] }, { duration: 340 });
export const shake = el =>
  move(el, { transform: ['none', 'translateX(-6%)', 'translateX(6%)', 'translateX(-3%)', 'none'] }, { duration: 300 });

/** Gota de luz que nasce onde soltou o clique. */
export function drop(el, e) {
  if (calm.matches) return;
  const b = el.getBoundingClientRect(),
    i = document.createElement('i');
  i.className = 'drop';
  i.style.left = (e.clientX ? e.clientX - b.left : b.width / 2) + 'px';
  i.style.top = (e.clientY ? e.clientY - b.top : b.height / 2) + 'px';
  el.append(i);
  done(
    move(
      i,
      [
        { transform: 'translate(-50%,-50%) scale(0)', opacity: 0.55 },
        { transform: 'translate(-50%,-50%) scale(1)', opacity: 0 },
      ],
      { duration: 520 },
    ),
  ).then(() => i.remove());
}
/** O painel nasce da ilha e volta para dentro dela, que "engole". */
export function grow(box, from) {
  const a = box.getBoundingClientRect(),
    b = from.getBoundingClientRect();
  box.style.transformOrigin = `${b.left + b.width / 2 - a.left}px ${b.top - a.top}px`;
  move(box, [{ transform: 'scale(.16,.05)' }, { transform: 'none' }], { duration: 430, easing: 'cubic-bezier(.25,1.28,.45,1)' });
  move(box.querySelector('.in'), [{ opacity: 0 }, { opacity: 0, offset: 0.25 }, { opacity: 1 }], { duration: 300 });
  box.querySelectorAll('[data-in]').forEach((e, i) =>
    move(
      e,
      [
        { transform: 'translateY(40%) scale(.7)', opacity: 0 },
        { transform: 'none', opacity: 1 },
      ],
      { duration: 380, delay: 60 + i * 32, easing: SPRING, fill: 'backwards' },
    ),
  );
}
export async function sink(box, island) {
  const a = move(box, [{ transform: 'none' }, { transform: 'scale(.16,.04)' }], { duration: 210, easing: 'cubic-bezier(.5,0,.9,.4)' });
  move(box.querySelector('.in'), [{ opacity: 1 }, { opacity: 0 }], { duration: 110, fill: 'forwards' });
  await done(a);
  gulp(island);
}
// Cada ícone conta o que aconteceu.
const seq = (svg, parts, on) =>
  parts.forEach((p, i) =>
    move(svg.querySelector(p), on ? [{ opacity: 0.1 }, { opacity: 1 }] : [{ opacity: 1 }, { opacity: 0.1 }], {
      duration: 200,
      delay: (on ? i : parts.length - 1 - i) * 95,
      fill: 'backwards',
    }),
  );
const spin = (svg, from, to = 0) =>
  move(svg.querySelector('.move'), [{ transform: `rotate(${from}deg)` }, { transform: `rotate(${to}deg)` }], {
    duration: 480,
    easing: SPRING,
  });
const STORY = {
  wifi: (s, on) => seq(s, ['.dot', '.w1', '.w2', '.w3'], on),
  sound: (s, on) => {
    seq(s, ['.w1', '.w2'], on);
    move(s.querySelector('.horn'), { transform: ['none', 'scale(1.18)', 'none'] }, { duration: 260 });
  },
  bluetooth: s => shake(s),
  moon: (s, on) => spin(s, on ? -50 : 35),
  sun: s => spin(s, -90),
  cog: s => spin(s, -120),
  timer: s => spin(s, -360),
  sync: s => spin(s, -360),
  night: s => spin(s, -180),
  plane: (s, on) =>
    move(
      s,
      on
        ? [
            { transform: 'none' },
            { transform: 'translate(70%,-70%) scale(.6)', opacity: 0, offset: 0.45 },
            { transform: 'translate(-70%,70%) scale(.6)', opacity: 0, offset: 0.46 },
            { transform: 'none', opacity: 1 },
          ]
        : [{ transform: 'rotate(40deg)' }, { transform: 'none' }],
      { duration: on ? 620 : 300 },
    ),
  project: s =>
    move(
      s.querySelector('.move'),
      [
        { transform: 'translateX(-70%) scale(.5)', opacity: 0 },
        { transform: 'none', opacity: 1 },
      ],
      { duration: 460, easing: SPRING },
    ),
  chevron: s => move(s, { transform: ['none', 'translateY(-22%)', 'none'] }, { duration: 320 }),
  next: s => move(s, { transform: ['none', 'translateX(22%)', 'none'] }, { duration: 260 }),
  prev: s => move(s, { transform: ['none', 'translateX(-22%)', 'none'] }, { duration: 260 }),
  leaf: s => move(s, { transform: ['none', 'rotate(-16deg)', 'rotate(11deg)', 'none'] }, { duration: 560 }),
  camera: s => move(s.querySelector('.move'), { transform: ['none', 'scale(.2)', 'none'] }, { duration: 260 }),
  tasks: s => move(s.querySelector('.move'), { transform: ['none', 'scaleY(.15)', 'scaleY(1.35)', 'none'] }, { duration: 460 }),
  battery: s => move(s.querySelector('.juice'), [{ transform: 'scaleX(0)' }, { transform: 'none' }], { duration: 620 }),
};
/** Todo ícone reage; os que não têm história própria dão um pulo. */
export function tell(svg, on = true) {
  if (svg) (STORY[svg.classList[1].slice(3)] || (s => move(s, { transform: ['none', 'scale(1.28)', 'none'] }, { duration: 280 })))(svg, on);
}
/** Texto que troca rolando, como um contador. */
export const roll = el =>
  move(
    el,
    [
      { transform: 'translateY(70%)', opacity: 0 },
      { transform: 'none', opacity: 1 },
    ],
    { duration: 260, easing: SPRING },
  );
/** Capturar: clarão curto e a foto cai na ilha. Um só clarão, fraco, para não incomodar. */
export async function snapshot(stage, island) {
  if (calm.matches) return;
  const s = stage.getBoundingClientRect(),
    t = island.getBoundingClientRect(),
    f = document.createElement('div');
  f.className = 'photo';
  f.style.cssText = `left:${s.left}px;top:${s.top}px;width:${s.width}px;height:${s.height}px`;
  f.style.backgroundImage = stage.style.backgroundImage;
  document.body.append(f);
  const x = t.left + t.width / 2 - s.left - s.width / 2,
    y = t.top + t.height / 2 - s.top - s.height / 2;
  await done(
    move(
      f,
      [
        { transform: 'none', opacity: 1 },
        { transform: 'scale(.5)', opacity: 1, offset: 0.4 },
        { transform: `translate(${x}px,${y}px) scale(.03)`, opacity: 0.8 },
      ],
      { duration: 650 },
    ),
  );
  f.remove();
  gulp(island);
}
