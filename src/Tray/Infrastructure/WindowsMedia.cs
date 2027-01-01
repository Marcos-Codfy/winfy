using System;
using System.Linq;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;
using Manager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Status = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>A música de qualquer programa que se apresente ao Windows, como navegadores e tocadores.</summary>
    sealed class WindowsMedia : IMedia
    {
        Manager manager;
        string last = "",
            coverOf;
        byte[] cover;

        /// <summary>Programa a mostrar e a comandar. Nulo quando ninguém se apresentou.</summary>
        Session Chosen()
        {
            if (manager == null)
                manager = Async.Get(Manager.RequestAsync());
            var all = manager.GetSessions().ToArray();
            var current = manager.GetCurrentSession();
            string preferred = current == null ? "" : current.SourceAppUserModelId;
            int i = MediaChoice.Pick(
                all.Select(s => new MediaSource(s.SourceAppUserModelId, IsPlaying(s), s.SourceAppUserModelId == preferred)).ToArray(),
                last
            );
            if (i < 0)
            {
                manager = null; // a lista vazia pode ser uma ligação que o Windows encerrou: a próxima leitura pede outra
                return null;
            }
            last = all[i].SourceAppUserModelId;
            return all[i];
        }

        static bool IsPlaying(Session s)
        {
            var info = s.GetPlaybackInfo();
            return info != null && info.PlaybackStatus == Status.Playing;
        }

        // O serviço de mídia do Windows reinicia de vez em quando e a ligação antiga passa a falhar: refaz uma vez.
        T Try<T>(Func<Session, T> use)
        {
            try
            {
                return use(Chosen());
            }
            catch (Exception ex)
            {
                manager = null;
                if (ex is TimeoutException)
                    throw;
                return use(Chosen());
            }
        }

        public void Read(TrayState s)
        {
            Try(now =>
            {
                if (now == null)
                {
                    cover = null;
                    coverOf = null;
                    return false;
                }
                var info = now.GetPlaybackInfo();
                s.Playing = info != null && info.PlaybackStatus == Status.Playing;
                s.CanNext = info != null && info.Controls.IsNextEnabled;
                s.CanPrevious = info != null && info.Controls.IsPreviousEnabled;
                s.HasMedia = true;
                return true;
            });
            if (s.HasMedia)
                Describe(s);
        }

        void Describe(TrayState s)
        {
            try
            {
                var p = Async.Get(Chosen().TryGetMediaPropertiesAsync());
                s.Title = p.Title ?? "";
                s.Artist = p.Artist ?? "";
                string key = last + "|" + s.Title + "|" + s.Artist;
                if (key != coverOf || cover == null)
                {
                    cover = Picture(p.Thumbnail);
                    coverOf = key;
                }
                s.Cover = cover;
            }
            catch (Exception) { } // o programa fechou no meio da leitura: fica sem título até a próxima
        }

        static byte[] Picture(IRandomAccessStreamReference source)
        {
            if (source == null)
                return null;
            using (var stream = Async.Get(source.OpenReadAsync()))
            using (var reader = new DataReader(stream))
            {
                uint size = (uint)Math.Min(stream.Size, 4u << 20);
                var load = reader.LoadAsync(size);
                for (int i = 0; i < 400 && load.Status == Windows.Foundation.AsyncStatus.Started; i++)
                    System.Threading.Thread.Sleep(5);
                var bytes = new byte[load.GetResults()];
                reader.ReadBytes(bytes);
                return bytes;
            }
        }

        public bool Send(MediaKey key)
        {
            try
            {
                return Try(now => now != null && Command(now, key));
            }
            catch (Exception)
            {
                return false; // quem chama usa a tecla do teclado
            }
        }

        // Pausar e tocar são pedidos explícitos: repetir o pedido não desfaz o primeiro, como aconteceria ao alternar.
        static bool Command(Session now, MediaKey key)
        {
            if (key == MediaKey.Next)
                return Async.Get(now.TrySkipNextAsync());
            if (key == MediaKey.Previous)
                return Async.Get(now.TrySkipPreviousAsync());
            return Async.Get(IsPlaying(now) ? now.TryPauseAsync() : now.TryPlayAsync()) || Async.Get(now.TryTogglePlayPauseAsync());
        }
    }
}
