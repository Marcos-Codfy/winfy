using System.Collections.Generic;

namespace Winfy.Tray.Domain
{
    /// <summary>Um programa que se apresentou ao Windows como tocador.</summary>
    struct MediaSource
    {
        public string App;
        public bool Playing,
            Current; // Current: o que o Windows escolheria

        public MediaSource(string app, bool playing, bool current)
        {
            App = app;
            Playing = playing;
            Current = current;
        }
    }

    static class MediaChoice
    {
        /// <summary>
        /// Com vários programas abertos, vale o que está tocando. Se nenhum toca, vale o último mostrado, para o botão de
        /// tocar retomar o que a pessoa acabou de pausar. O Windows sozinho às vezes aponta um vídeo parado em outra janela.
        /// </summary>
        /// <returns>Posição na lista, ou -1 se ela está vazia.</returns>
        public static int Pick(IList<MediaSource> all, string last)
        {
            int best = -1,
                top = -1;
            for (int i = 0; i < all.Count; i++)
            {
                int points = (all[i].Playing ? 4 : 0) + (all[i].App == last ? 2 : 0) + (all[i].Current ? 1 : 0);
                if (points <= top)
                    continue;
                top = points;
                best = i;
            }
            return best;
        }
    }
}
