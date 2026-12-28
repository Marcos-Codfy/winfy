// Conversa com o programa (C#).
export const send = msg => window.chrome.webview.postMessage(JSON.stringify(msg));
export const onMessage = fn => window.chrome.webview.addEventListener('message', e => fn(JSON.parse(e.data)));

// Erros da página vão para o erros.log do programa.
addEventListener('error', e => /ResizeObserver/.test(e.message) || send({ type: 'error', text: `${e.message} (${e.lineno}:${e.colno})` }));
addEventListener('unhandledrejection', e => send({ type: 'error', text: String((e.reason && e.reason.stack) || e.reason) }));
