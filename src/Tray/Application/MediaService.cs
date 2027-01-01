using System;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Application
{
    /// <summary>
    /// Casos de uso do player. Tem fila própria: um comando de pausar não espera a leitura do brilho, do Wi-Fi ou das chaves.
    /// </summary>
    sealed class MediaService
    {
        const int Hold = 900; // tempo para o programa obedecer antes de a leitura voltar a valer
        readonly IMedia media;
        readonly IMediaKeys keys;
        readonly TrayStore store;
        readonly IRunner run;
        int heldUntil,
            sent;

        public MediaService(IMedia media, IMediaKeys keys, TrayStore store, IRunner runner)
        {
            this.media = media;
            this.keys = keys;
            this.store = store;
            run = runner;
            heldUntil = run.Now;
        }

        public void Refresh()
        {
            run.Work("ler musica", () =>
            {
                int began = run.Now;
                var r = new TrayState();
                media.Read(r);
                run.Screen(() =>
                {
                    bool held = began - heldUntil < 0;
                    store.Show(s =>
                    {
                        if (!held)
                            s.Playing = r.Playing;
                        s.HasMedia = r.HasMedia;
                        s.CanNext = r.CanNext;
                        s.CanPrevious = r.CanPrevious;
                        s.Title = r.Title;
                        s.Artist = r.Artist;
                        s.Cover = r.Cover;
                    });
                });
            });
        }

        public void Send(MediaKey key)
        {
            if (key == MediaKey.PlayPause && store.State.HasMedia)
            {
                heldUntil = run.Now + Hold;
                store.Show(s => s.Playing = !s.Playing); // a tela muda na hora
            }
            // Cada clique é um trabalho: dois cliques em "próxima" pulam duas músicas.
            run.Work("midia " + sent++, () =>
            {
                if (!media.Send(key))
                    keys.Press(key);
            });
            Refresh();
        }
    }
}
