using System;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>A mesma música que o Windows mostra no painel dele, de qualquer programa.</summary>
    sealed class WindowsMedia : IMedia
    {
        GlobalSystemMediaTransportControlsSessionManager manager;
        string coverOf;
        byte[] cover;

        GlobalSystemMediaTransportControlsSession Session()
        {
            if (manager == null)
                manager = Async.Get(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
            return manager.GetCurrentSession();
        }

        public void Read(TrayState s)
        {
            var now = Session();
            if (now == null)
            {
                cover = null;
                coverOf = null;
                return;
            }
            s.HasMedia = true;
            var info = now.GetPlaybackInfo();
            s.Playing = info != null && info.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            try
            {
                var p = Async.Get(now.TryGetMediaPropertiesAsync());
                s.Title = p.Title ?? "";
                s.Artist = p.Artist ?? "";
                string key = s.Title + "|" + s.Artist;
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

        public void Send(MediaKey key)
        {
            var now = Session();
            if (now == null)
                return;
            Async.Get(
                key == MediaKey.PlayPause ? now.TryTogglePlayPauseAsync()
                : key == MediaKey.Next ? now.TrySkipNextAsync()
                : now.TrySkipPreviousAsync()
            );
        }
    }
}
